using System;
using System.Data;
using System.Data.SqlClient;

namespace HostelHub.Helpers
{
    // Student pages ke common queries
    public static class StudentData
    {
        // Logged-in student ki poori profile (user + student + room), ya null
        public static DataRow GetProfile(int userId)
        {
            return Db.Row(
                @"SELECT s.StudentId, s.UserId, u.FullName, u.Email, u.EnrollmentNo, u.Phone,
                         s.Course, s.Department, s.Block, s.RoomNumber, s.Status, s.DateOfBirth, s.Gender,
                         s.Semester, s.GuardianName, s.GuardianRelation, s.GuardianPhone, s.BedNumber, s.RoomId,
                         r.Block AS RoomBlock, r.RoomNumber AS RoomNo, r.[Floor] AS RoomFloor,
                         r.Wing AS RoomWing, r.Capacity AS RoomCapacity
                  FROM dbo.Students s
                  INNER JOIN dbo.Users u ON u.UserId = s.UserId
                  LEFT JOIN dbo.Rooms r ON r.RoomId = s.RoomId
                  WHERE s.UserId = @U",
                Db.P("@U", userId));
        }

        // Ek room ke saare students (bed number ke order mein)
        public static DataTable GetRoomOccupants(int roomId)
        {
            return Db.Table(
                @"SELECT s.StudentId, u.FullName, s.Course, s.Semester, s.BedNumber
                  FROM dbo.Students s
                  INNER JOIN dbo.Users u ON u.UserId = s.UserId
                  WHERE s.RoomId = @R
                  ORDER BY s.BedNumber, u.FullName",
                Db.P("@R", roomId));
        }

        // Student ko dikhne wale notices (published + audience match)
        public static DataTable GetNotices(string block, string category, int top)
        {
            return Db.Table(
                @"SELECT TOP (@Top) NoticeId, Title, Category, Content, PublishDate
                  FROM dbo.Notices
                  WHERE (Status = 'Published' OR Status = 'Scheduled')
                    AND PublishDate <= SYSDATETIME()
                    AND (ExpiryDate IS NULL OR ExpiryDate >= SYSDATETIME())
                    AND (TargetAudience IN ('All Students', 'All Students, Staff') OR TargetAudience = @Block)
                    AND (@Category = '' OR Category = @Category)
                  ORDER BY PublishDate DESC, NoticeId DESC",
                Db.P("@Top", top), Db.P("@Block", block ?? ""), Db.P("@Category", category ?? ""));
        }

        // Room dhoondho (Block + Room number se); nahi mila to 0
        public static int FindRoomId(SqlConnection con, SqlTransaction tx, string block, string roomNumber)
        {
            using (SqlCommand cmd = Db.Cmd(con, tx,
                "SELECT RoomId FROM dbo.Rooms WHERE Block = @B AND RoomNumber = @R",
                Db.P("@B", block), Db.P("@R", roomNumber)))
            {
                object v = cmd.ExecuteScalar();
                return (v == null || v == DBNull.Value) ? 0 : Convert.ToInt32(v);
            }
        }

        // Room mein pehla khaali bed number; room full ho ya maintenance mein ho to 0
        public static int NextFreeBed(SqlConnection con, SqlTransaction tx, int roomId, int excludeStudentId)
        {
            int capacity = 0;
            bool maintenance = false;

            using (SqlCommand cmd = Db.Cmd(con, tx,
                "SELECT Capacity, UnderMaintenance FROM dbo.Rooms WHERE RoomId = @R", Db.P("@R", roomId)))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) return 0;
                capacity = Convert.ToInt32(r["Capacity"]);
                maintenance = Convert.ToBoolean(r["UnderMaintenance"]);
            }

            if (maintenance) return 0;

            bool[] used = new bool[capacity + 2];
            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"SELECT BedNumber FROM dbo.Students
                  WHERE RoomId = @R AND BedNumber IS NOT NULL AND StudentId <> @S",
                Db.P("@R", roomId), Db.P("@S", excludeStudentId)))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    int bed = Convert.ToInt32(r["BedNumber"]);
                    if (bed >= 1 && bed <= capacity) used[bed] = true;
                }
            }

            for (int i = 1; i <= capacity; i++)
            {
                if (!used[i]) return i;
            }
            return 0;
        }

        // Student ko room + bed assign karo (Block/RoomNumber text columns bhi sync rehte hain).
        // Return: null = success, warna error message.
        public static string AssignRoom(SqlConnection con, SqlTransaction tx, int studentId, string block, string roomNumber)
        {
            int roomId = FindRoomId(con, tx, block, roomNumber);
            if (roomId == 0)
                return "Room " + block + " / " + roomNumber + " does not exist.";

            int bed = NextFreeBed(con, tx, roomId, studentId);
            if (bed == 0)
                return "Room " + roomNumber + " (" + block + ") is full or under maintenance.";

            using (SqlCommand cmd = Db.Cmd(con, tx,
                @"UPDATE dbo.Students
                  SET RoomId = @Room, BedNumber = @Bed, Block = @Block, RoomNumber = @RoomNo
                  WHERE StudentId = @S",
                Db.P("@Room", roomId), Db.P("@Bed", bed), Db.P("@Block", block),
                Db.P("@RoomNo", roomNumber), Db.P("@S", studentId)))
            {
                cmd.ExecuteNonQuery();
            }
            return null;
        }

        public static void ClearRoom(SqlConnection con, SqlTransaction tx, int studentId)
        {
            using (SqlCommand cmd = Db.Cmd(con, tx,
                "UPDATE dbo.Students SET RoomId = NULL, BedNumber = NULL, Block = NULL, RoomNumber = NULL WHERE StudentId = @S",
                Db.P("@S", studentId)))
            {
                cmd.ExecuteNonQuery();
            }
        }
    }
}
