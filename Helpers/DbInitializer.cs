using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;

namespace HostelHub.Helpers
{
    // App pehli baar chalte hi: database banata hai, tables banata hai (schema.sql),
    // aur starter data (admin login + demo data) daal deta hai.
    // Isliye manually SQL run karne ki zaroorat nahi padti.
    public static class DbInitializer
    {
        public const string AdminEmail = "admin@hostelhub.edu";
        public const string AdminPassword = "Admin@123";
        public const string DemoStudentPassword = "Student@123";

        private static readonly object Sync = new object();
        private static bool _ready;
        private static DateTime _lastTry = DateTime.MinValue;

        public static string LastError = "";

        public static bool IsReady
        {
            get { return _ready; }
        }

        // Har request par sasta check; ready ho gaya to turant return
        public static void EnsureReady()
        {
            if (_ready) return;

            lock (Sync)
            {
                if (_ready) return;
                if ((DateTime.UtcNow - _lastTry).TotalSeconds < 20) return;
                _lastTry = DateTime.UtcNow;

                try
                {
                    CreateDatabaseIfMissing();
                    RunSchema();
                    SeedData();
                    _ready = true;
                    LastError = "";
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                }
            }
        }

        // ---------- 1. Database ----------
        private static void CreateDatabaseIfMissing()
        {
            string cs = ConfigurationManager.ConnectionStrings["HostelHubDb"].ConnectionString;
            SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(cs);

            string dbName = b.InitialCatalog;
            if (string.IsNullOrEmpty(dbName)) dbName = "HostelHub";

            b.InitialCatalog = "master";
            b.ConnectTimeout = 30;

            using (SqlConnection con = new SqlConnection(b.ConnectionString))
            {
                con.Open();
                using (SqlCommand cmd = new SqlCommand(
                    @"IF DB_ID(@Name) IS NULL
                      BEGIN
                          DECLARE @sql NVARCHAR(400) = N'CREATE DATABASE [' + REPLACE(@Name, ']', ']]') + N']';
                          EXEC(@sql);
                      END", con))
                {
                    cmd.Parameters.AddWithValue("@Name", dbName);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ---------- 2. Tables (schema.sql) ----------
        private static string ReadSchemaScript()
        {
            Assembly asm = typeof(DbInitializer).Assembly;
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (name.EndsWith("schema.sql", StringComparison.OrdinalIgnoreCase))
                {
                    using (StreamReader sr = new StreamReader(asm.GetManifestResourceStream(name), Encoding.UTF8))
                        return sr.ReadToEnd();
                }
            }

            string path = HostingEnvironment.MapPath("~/Database/schema.sql");
            if (path != null && File.Exists(path))
                return File.ReadAllText(path, Encoding.UTF8);

            throw new InvalidOperationException("Database/schema.sql nahi mili.");
        }

        private static void RunSchema()
        {
            string script = ReadSchemaScript();
            string[] batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            using (SqlConnection con = Db.GetConnection())
            {
                con.Open();

                foreach (string raw in batches)
                {
                    string batch = raw.Trim();
                    if (batch.Length == 0) continue;

                    // Database banana / USE: ye kaam upar CreateDatabaseIfMissing kar chuka hai
                    if (batch.IndexOf("CREATE DATABASE", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (Regex.IsMatch(batch, @"^USE\s+\[?\w+\]?\s*;?$", RegexOptions.IgnoreCase)) continue;

                    using (SqlCommand cmd = new SqlCommand(batch, con))
                    {
                        cmd.CommandTimeout = 120;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        // ---------- 3. Starter data ----------
        private static void SeedData()
        {
            using (SqlConnection con = Db.GetConnection())
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction())
                {
                    int adminId = ScalarInt(con, tx, "SELECT TOP 1 UserId FROM dbo.Users WHERE Role = 'Admin' ORDER BY UserId");
                    if (adminId == 0)
                    {
                        adminId = InsertUser(con, tx, "Admin User", AdminEmail, null, "9000000000", AdminPassword, "Admin");
                    }

                    if (ScalarInt(con, tx, "SELECT COUNT(*) FROM dbo.Students") == 0)
                    {
                        SeedDemoStudents(con, tx);
                    }

                    if (ScalarInt(con, tx, "SELECT COUNT(*) FROM dbo.Notices") == 0)
                    {
                        SeedNotices(con, tx, adminId);
                    }

                    tx.Commit();
                }
            }
        }

        private static void SeedDemoStudents(SqlConnection con, SqlTransaction tx)
        {
            int rahulUser = InsertUser(con, tx, "Rahul Sharma", "rahul.sharma@university.edu", "ENR-2023-001", "9876543210", DemoStudentPassword, "Student");
            int rahul = InsertStudent(con, tx, rahulUser, "B.Tech", "Computer Engineering", "Block A", "204", 1, 5, "Male",
                                      new DateTime(2002, 8, 15), "Ramesh Sharma", "Father", "9876500000");

            int amitUser = InsertUser(con, tx, "Amit Kumar", "amit.kumar@university.edu", "ENR-2023-002", "9876543211", DemoStudentPassword, "Student");
            int amit = InsertStudent(con, tx, amitUser, "BBA", "Information Technology", "Block A", "204", 2, 3, "Male",
                                     new DateTime(2003, 2, 10), "Sunil Kumar", "Father", "9876500001");

            int jayUser = InsertUser(con, tx, "Jay Patel", "jay.patel@university.edu", "ENR-2023-003", "9876543212", DemoStudentPassword, "Student");
            int jay = InsertStudent(con, tx, jayUser, "B.Tech", "Electrical Engineering", "Block A", "204", 3, 5, "Male",
                                    new DateTime(2002, 11, 3), "Kiran Patel", "Mother", "9876500002");

            // Complaints (Rahul)
            InsertComplaint(con, tx, rahul, "Plumbing", "Leaking tap in washroom", "Water is leaking from the washroom tap since two days.", "Pending", 2, null);
            InsertComplaint(con, tx, rahul, "Electrical", "Fan regulator not working", "The fan regulator in the room is not working properly.", "Resolved", 8, "Regulator replaced by electrician.");
            InsertComplaint(con, tx, rahul, "Cleaning", "Corridor not cleaned", "Corridor outside the room was not cleaned today.", "Resolved", 15, "Housekeeping informed. Done.");
            InsertComplaint(con, tx, amit, "Internet", "Wi-Fi router dead in corridor", "No Wi-Fi signal in the corridor since morning.", "In Progress", 5, "Technician has been assigned.");

            // Mess feedback
            InsertFeedback(con, tx, rahul, 4, 4, 4, "Very good breakfast today.", 0);
            InsertFeedback(con, tx, rahul, 3, 3, 4, "Lunch was okay.", 1);
            InsertFeedback(con, tx, rahul, 5, 4, 4, "Excellent dinner.", 2);
            InsertFeedback(con, tx, amit, 4, 5, 4, "Tasty food and served on time.", 0);

            // Fees
            InsertFee(con, tx, rahul, "Hostel Fee - Semester 5", 8500m, 15, null, "Pending");
            InsertFee(con, tx, rahul, "Mess Fee - Semester 4", 6000m, -120, -118, "Paid");

            // Attendance: pichhle 20 din (Sunday chhodkar)
            int[] ids = new int[] { rahul, amit, jay };
            for (int d = 1; d <= 20; d++)
            {
                DateTime day = DateTime.Today.AddDays(-d);
                if (day.DayOfWeek == DayOfWeek.Sunday) continue;
                foreach (int sid in ids)
                {
                    // Thoda sa Absent bhi rakho (har 11 din mein ek)
                    string status = (d % 11 == 0) ? "Absent" : "Present";
                    using (SqlCommand cmd = Db.Cmd(con, tx,
                        "INSERT INTO dbo.Attendance (StudentId, AttendanceDate, Status) VALUES (@S, @D, @St)",
                        Db.P("@S", sid), Db.P("@D", day), Db.P("@St", status)))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private static void SeedNotices(SqlConnection con, SqlTransaction tx, int adminId)
        {
            InsertNotice(con, tx, adminId, "Mandatory Fire Drill", "Important",
                "A mandatory fire evacuation drill will be conducted for Blocks A and B. All residents must participate and assemble at the main quad when the alarm sounds.", 1);
            InsertNotice(con, tx, adminId, "Water Supply Maintenance", "Maintenance",
                "Water supply in Block A and B will be interrupted tomorrow from 10 AM to 2 PM due to scheduled maintenance of the overhead tanks. Please store water in advance.", 0);
            InsertNotice(con, tx, adminId, "Annual Hostel Sports Meet", "Events",
                "Registrations are now open for the Annual Hostel Sports Meet. Events include Cricket, Football, Table Tennis and Chess. Register with your block warden.", 3);
            InsertNotice(con, tx, adminId, "Mess Menu Update", "Mess",
                "Based on recent feedback from the student committee, the mess menu for dinner has been revised starting this week. Please check the Mess Menu page.", 5);
            InsertNotice(con, tx, adminId, "Semester Fee Submission Deadline", "Important",
                "The last date for submitting the hostel fees for the upcoming semester is the 30th of this month. Late payments will attract a fine.", 2);
        }

        // ---------- chhote insert helpers ----------
        private static int ScalarInt(SqlConnection con, SqlTransaction tx, string sql)
        {
            using (SqlCommand cmd = Db.Cmd(con, tx, sql))
            {
                object v = cmd.ExecuteScalar();
                return (v == null || v == DBNull.Value) ? 0 : Convert.ToInt32(v);
            }
        }

        private static int InsertUser(SqlConnection con, SqlTransaction tx, string name, string email,
                                      string enrollment, string phone, string password, string role)
        {
            string salt = PasswordHelper.GenerateSalt();
            string hash = PasswordHelper.Hash(password, salt);

            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"INSERT INTO dbo.Users (FullName, Email, EnrollmentNo, Phone, PasswordHash, PasswordSalt, Role)
                  VALUES (@Name, @Email, @Enr, @Phone, @Hash, @Salt, @Role);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Db.P("@Name", name), Db.P("@Email", email), Db.P("@Enr", enrollment), Db.P("@Phone", phone),
                Db.P("@Hash", hash), Db.P("@Salt", salt), Db.P("@Role", role)))
            {
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static int InsertStudent(SqlConnection con, SqlTransaction tx, int userId, string course,
                                         string department, string block, string room, int bed, int semester,
                                         string gender, DateTime dob, string guardian, string relation, string guardianPhone)
        {
            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"INSERT INTO dbo.Students
                      (UserId, Course, Department, Block, RoomNumber, RoomId, BedNumber, Semester, Gender, DateOfBirth,
                       GuardianName, GuardianRelation, GuardianPhone)
                  VALUES
                      (@U, @Course, @Dept, @Block, @Room,
                       (SELECT RoomId FROM dbo.Rooms WHERE Block = @Block AND RoomNumber = @Room),
                       @Bed, @Sem, @Gender, @Dob, @GN, @GR, @GP);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Db.P("@U", userId), Db.P("@Course", course), Db.P("@Dept", department),
                Db.P("@Block", block), Db.P("@Room", room), Db.P("@Bed", bed), Db.P("@Sem", semester),
                Db.P("@Gender", gender), Db.P("@Dob", dob), Db.P("@GN", guardian),
                Db.P("@GR", relation), Db.P("@GP", guardianPhone)))
            {
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static void InsertComplaint(SqlConnection con, SqlTransaction tx, int studentId, string category,
                                            string subject, string description, string status, int daysAgo, string remarks)
        {
            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"INSERT INTO dbo.Complaints (StudentId, Category, Subject, Description, Status, AdminRemarks, CreatedAt, UpdatedAt, ResolvedAt)
                  VALUES (@S, @C, @Sub, @Desc, @St, @Rem,
                          DATEADD(DAY, -@Days, SYSDATETIME()),
                          CASE WHEN @St = 'Pending' THEN NULL ELSE SYSDATETIME() END,
                          CASE WHEN @St = 'Resolved' THEN SYSDATETIME() ELSE NULL END)",
                Db.P("@S", studentId), Db.P("@C", category), Db.P("@Sub", subject), Db.P("@Desc", description),
                Db.P("@St", status), Db.P("@Rem", remarks), Db.P("@Days", daysAgo)))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static void InsertFeedback(SqlConnection con, SqlTransaction tx, int studentId, int taste,
                                           int quality, int hygiene, string comment, int daysAgo)
        {
            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"INSERT INTO dbo.MessFeedback (StudentId, Taste, Quality, Hygiene, Comment, CreatedAt)
                  VALUES (@S, @T, @Q, @H, @C, DATEADD(DAY, -@Days, SYSDATETIME()))",
                Db.P("@S", studentId), Db.P("@T", taste), Db.P("@Q", quality), Db.P("@H", hygiene),
                Db.P("@C", comment), Db.P("@Days", daysAgo)))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static void InsertFee(SqlConnection con, SqlTransaction tx, int studentId, string description,
                                      decimal amount, int dueInDays, int? paidInDays, string status)
        {
            object paidOn = paidInDays.HasValue ? (object)DateTime.Today.AddDays(paidInDays.Value) : null;

            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"INSERT INTO dbo.Fees (StudentId, Description, Amount, DueDate, PaidOn, Status)
                  VALUES (@S, @D, @A, @Due, @Paid, @St)",
                Db.P("@S", studentId), Db.P("@D", description), Db.P("@A", amount),
                Db.P("@Due", DateTime.Today.AddDays(dueInDays)), Db.P("@Paid", paidOn), Db.P("@St", status)))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static void InsertNotice(SqlConnection con, SqlTransaction tx, int adminId, string title,
                                         string category, string content, int daysAgo)
        {
            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"INSERT INTO dbo.Notices (Title, Category, Content, TargetAudience, Status, PublishDate, CreatedBy)
                  VALUES (@T, @C, @Content, 'All Students', 'Published', DATEADD(DAY, -@Days, SYSDATETIME()), @By)",
                Db.P("@T", title), Db.P("@C", category), Db.P("@Content", content),
                Db.P("@Days", daysAgo), Db.P("@By", adminId)))
            {
                cmd.ExecuteNonQuery();
            }
        }
    }
}
