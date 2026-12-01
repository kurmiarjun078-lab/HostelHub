using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Web.UI;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Admin
{
    public partial class StudentManagement : Page
    {
        private const int PageSize = 5;
        private const string DefaultPassword = "Student@123";

        private int CurrentPage
        {
            get { return ViewState["CurrentPage"] == null ? 0 : (int)ViewState["CurrentPage"]; }
            set { ViewState["CurrentPage"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindStudents();
            }
        }

        private static string LikePattern(string search)
        {
            string s = search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
            return "%" + s + "%";
        }

        private void BindStudents()
        {
            try
            {
                string search = (txtSearch.Text ?? "").Trim();
                string status = ddlFilterStatus.SelectedValue;

                DataRow counts = Db.Row(
                    @"SELECT COUNT(*) AS Total,
                             ISNULL(SUM(CASE WHEN Status = 'Active' THEN 1 ELSE 0 END), 0) AS Active,
                             ISNULL(SUM(CASE WHEN Status <> 'Active' THEN 1 ELSE 0 END), 0) AS Inactive
                      FROM dbo.Students");
                lblTotal.Text = Db.Int(counts, "Total").ToString();
                lblActive.Text = Db.Int(counts, "Active").ToString();
                lblInactive.Text = Db.Int(counts, "Inactive").ToString();

                string where = @" FROM dbo.Students s
                                  INNER JOIN dbo.Users u ON u.UserId = s.UserId
                                  WHERE (@Search = '' OR u.FullName LIKE @Like OR u.EnrollmentNo LIKE @Like)
                                    AND (@Status = '' OR s.Status = @Status) ";

                int filtered = Db.ScalarInt("SELECT COUNT(*) " + where,
                    Db.P("@Search", search), Db.P("@Like", LikePattern(search)), Db.P("@Status", status));

                int totalPages = Math.Max(1, (int)Math.Ceiling(filtered / (double)PageSize));
                if (CurrentPage >= totalPages) CurrentPage = totalPages - 1;
                if (CurrentPage < 0) CurrentPage = 0;

                DataTable page = Db.Table(
                    @"SELECT s.StudentId AS Id, u.FullName AS Name, u.EnrollmentNo AS Enrollment,
                             s.Department, s.Block, s.RoomNumber, s.Status " + where +
                    @" ORDER BY s.StudentId
                       OFFSET @Off ROWS FETCH NEXT @Size ROWS ONLY",
                    Db.P("@Search", search), Db.P("@Like", LikePattern(search)), Db.P("@Status", status),
                    Db.P("@Off", CurrentPage * PageSize), Db.P("@Size", PageSize));

                rptStudents.DataSource = page;
                rptStudents.DataBind();
                trNoRecords.Visible = page.Rows.Count == 0;

                lblPageInfo.Text = "Page " + (CurrentPage + 1) + " of " + totalPages;
                btnPrevious.Enabled = CurrentPage > 0;
                btnNext.Enabled = CurrentPage < totalPages - 1;
            }
            catch (Exception ex)
            {
                ShowMessage("Could not load students: " + ex.Message, false);
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            CurrentPage = 0;
            BindStudents();
        }

        protected void btnShowAdd_Click(object sender, EventArgs e)
        {
            ClearForm();
            lblFormTitle.Text = "Add Student";
            btnSaveStudent.Text = "Save Student";
            btnSaveStudent.Visible = true;
            SetFormReadOnly(false);
            pnlStudentForm.Visible = true;
            lblMessage.Text = "";
        }

        protected void btnSaveStudent_Click(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            string enrollment = txtEnrollment.Text.Trim();
            string email = txtEmail.Text.Trim().ToLower();
            string phone = txtPhone.Text.Trim();
            string department = txtDepartment.Text.Trim();
            string block = ddlBlock.SelectedValue;
            string room = txtRoom.Text.Trim();
            string status = ddlStudentStatus.SelectedValue == "Inactive" ? "Inactive" : "Active";

            string error = null;
            if (name.Length == 0 || enrollment.Length == 0 || email.Length == 0 || department.Length == 0)
                error = "Please fill in name, enrollment number, email and department.";
            else if (!Regex.IsMatch(name, @"^[A-Za-z .'-]{2,100}$"))
                error = "Name can contain only letters, spaces, . ' and -";
            else if (!Regex.IsMatch(enrollment, @"^[A-Za-z0-9-]{6,20}$"))
                error = "Enrollment number must be 6 to 20 letters or digits.";
            else if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                error = "Please enter a valid email address.";
            else if (phone.Length > 0 && !Regex.IsMatch(phone, @"^[6-9]\d{9}$"))
                error = "Phone must be a 10-digit mobile number starting with 6, 7, 8 or 9.";
            else if ((block.Length == 0) != (room.Length == 0))
                error = "Select both Block and Room Number, or leave both empty.";

            if (error != null)
            {
                ShowMessage(error, false);
                pnlStudentForm.Visible = true;
                return;
            }

            int id;
            int.TryParse(hfStudentId.Value, out id);

            try
            {
                using (SqlConnection con = Db.GetConnection())
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        int userId = 0;
                        int currentRoomId = 0;
                        string currentBlock = "";
                        string currentRoom = "";

                        if (id != 0)
                        {
                            using (SqlCommand cmd = Db.Cmd(con, tx,
                                @"SELECT s.UserId, ISNULL(s.RoomId, 0) AS RoomId, ISNULL(r.Block, '') AS Block, ISNULL(r.RoomNumber, '') AS RoomNumber
                                  FROM dbo.Students s LEFT JOIN dbo.Rooms r ON r.RoomId = s.RoomId
                                  WHERE s.StudentId = @Id", Db.P("@Id", id)))
                            using (SqlDataReader rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read())
                                {
                                    ShowMessage("Student record was not found.", false);
                                    return;
                                }
                                userId = Convert.ToInt32(rd["UserId"]);
                                currentRoomId = Convert.ToInt32(rd["RoomId"]);
                                currentBlock = Convert.ToString(rd["Block"]);
                                currentRoom = Convert.ToString(rd["RoomNumber"]);
                            }
                        }

                        // Duplicate email / enrollment
                        int dup;
                        using (SqlCommand cmd = Db.Cmd(con, tx,
                            "SELECT COUNT(*) FROM dbo.Users WHERE (Email = @E OR EnrollmentNo = @En) AND UserId <> @U",
                            Db.P("@E", email), Db.P("@En", enrollment), Db.P("@U", userId)))
                        {
                            dup = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        if (dup > 0)
                        {
                            ShowMessage("This email or enrollment number already exists.", false);
                            pnlStudentForm.Visible = true;
                            return;
                        }

                        int studentId = id;
                        if (id == 0)
                        {
                            string salt = PasswordHelper.GenerateSalt();
                            string hash = PasswordHelper.Hash(DefaultPassword, salt);

                            using (SqlCommand cmd = Db.Cmd(con, tx,
                                @"INSERT INTO dbo.Users (FullName, Email, EnrollmentNo, Phone, PasswordHash, PasswordSalt, Role, IsActive)
                                  VALUES (@N, @E, @En, @P, @H, @S, 'Student', @A);
                                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                                Db.P("@N", name), Db.P("@E", email), Db.P("@En", enrollment),
                                Db.P("@P", phone.Length == 0 ? null : phone), Db.P("@H", hash), Db.P("@S", salt),
                                Db.P("@A", status == "Active")))
                            {
                                userId = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            using (SqlCommand cmd = Db.Cmd(con, tx,
                                @"INSERT INTO dbo.Students (UserId, Department, Status) VALUES (@U, @D, @St);
                                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                                Db.P("@U", userId), Db.P("@D", department), Db.P("@St", status)))
                            {
                                studentId = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                        }
                        else
                        {
                            using (SqlCommand cmd = Db.Cmd(con, tx,
                                @"UPDATE dbo.Users SET FullName = @N, Email = @E, EnrollmentNo = @En, Phone = @P, IsActive = @A
                                  WHERE UserId = @U",
                                Db.P("@N", name), Db.P("@E", email), Db.P("@En", enrollment),
                                Db.P("@P", phone.Length == 0 ? null : phone), Db.P("@A", status == "Active"),
                                Db.P("@U", userId)))
                            {
                                cmd.ExecuteNonQuery();
                            }

                            using (SqlCommand cmd = Db.Cmd(con, tx,
                                "UPDATE dbo.Students SET Department = @D, Status = @St WHERE StudentId = @Id",
                                Db.P("@D", department), Db.P("@St", status), Db.P("@Id", id)))
                            {
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Room: change tabhi jab kuch badla ho
                        bool roomChanged = !(string.Equals(block, currentBlock, StringComparison.OrdinalIgnoreCase)
                                             && string.Equals(room, currentRoom, StringComparison.OrdinalIgnoreCase));
                        if (roomChanged)
                        {
                            if (block.Length == 0)
                            {
                                StudentData.ClearRoom(con, tx, studentId);
                            }
                            else
                            {
                                string roomError = StudentData.AssignRoom(con, tx, studentId, block, room);
                                if (roomError != null)
                                {
                                    ShowMessage(roomError, false);
                                    pnlStudentForm.Visible = true;
                                    return;   // transaction rollback
                                }
                            }
                        }

                        tx.Commit();
                    }
                }

                ShowMessage(id == 0
                    ? "Student added successfully. Default password: " + DefaultPassword
                    : "Student updated successfully.", true);

                HideStudentForm();
                CurrentPage = 0;
                BindStudents();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not save student: " + ex.Message, false);
                pnlStudentForm.Visible = true;
            }
        }

        protected void btnCancelForm_Click(object sender, EventArgs e)
        {
            HideStudentForm();
            lblMessage.Text = "";
            BindStudents();
        }

        protected void rptStudents_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id))
                return;

            try
            {
                if (e.CommandName == "DeleteStudent")
                {
                    DeleteStudent(id);
                    ShowMessage("Student deleted successfully.", true);
                    BindStudents();
                    return;
                }

                DataRow st = Db.Row(
                    @"SELECT s.StudentId, u.FullName, u.EnrollmentNo, u.Email, u.Phone, s.Department, s.Status,
                             ISNULL(r.Block, '') AS Block, ISNULL(r.RoomNumber, '') AS RoomNumber
                      FROM dbo.Students s
                      INNER JOIN dbo.Users u ON u.UserId = s.UserId
                      LEFT JOIN dbo.Rooms r ON r.RoomId = s.RoomId
                      WHERE s.StudentId = @Id", Db.P("@Id", id));

                if (st == null)
                {
                    ShowMessage("Student record was not found.", false);
                    BindStudents();
                    return;
                }

                if (e.CommandName == "EditStudent")
                {
                    LoadStudentIntoForm(st);
                    lblFormTitle.Text = "Edit Student";
                    btnSaveStudent.Text = "Update Student";
                    btnSaveStudent.Visible = true;
                    SetFormReadOnly(false);
                    pnlStudentForm.Visible = true;
                    lblMessage.Text = "";
                }
                else if (e.CommandName == "ViewStudent")
                {
                    LoadStudentIntoForm(st);
                    lblFormTitle.Text = "Student Details";
                    btnSaveStudent.Visible = false;
                    SetFormReadOnly(true);
                    pnlStudentForm.Visible = true;
                    lblMessage.Text = "";
                }
            }
            catch (Exception ex)
            {
                ShowMessage("Action failed: " + ex.Message, false);
            }
        }

        // Student ke saath uska saara related data bhi hatao
        private void DeleteStudent(int studentId)
        {
            using (SqlConnection con = Db.GetConnection())
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction())
                {
                    int userId;
                    using (SqlCommand cmd = Db.Cmd(con, tx, "SELECT UserId FROM dbo.Students WHERE StudentId = @Id", Db.P("@Id", studentId)))
                    {
                        object v = cmd.ExecuteScalar();
                        if (v == null) return;
                        userId = Convert.ToInt32(v);
                    }

                    string[] children = new string[] { "Complaints", "MessFeedback", "Fees", "Attendance", "RoomChangeRequests" };
                    foreach (string table in children)
                    {
                        using (SqlCommand cmd = Db.Cmd(con, tx, "DELETE FROM dbo." + table + " WHERE StudentId = @Id", Db.P("@Id", studentId)))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }

                    using (SqlCommand cmd = Db.Cmd(con, tx, "DELETE FROM dbo.Students WHERE StudentId = @Id", Db.P("@Id", studentId)))
                    {
                        cmd.ExecuteNonQuery();
                    }
                    using (SqlCommand cmd = Db.Cmd(con, tx, "DELETE FROM dbo.Users WHERE UserId = @U", Db.P("@U", userId)))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
            }
        }

        private void LoadStudentIntoForm(DataRow st)
        {
            hfStudentId.Value = Db.Str(st, "StudentId");
            txtName.Text = Db.Str(st, "FullName");
            txtEnrollment.Text = Db.Str(st, "EnrollmentNo");
            txtEmail.Text = Db.Str(st, "Email");
            txtPhone.Text = Db.Str(st, "Phone");
            txtDepartment.Text = Db.Str(st, "Department");
            txtRoom.Text = Db.Str(st, "RoomNumber");

            ddlBlock.ClearSelection();
            ListItem item = ddlBlock.Items.FindByValue(Db.Str(st, "Block"));
            (item ?? ddlBlock.Items[0]).Selected = true;

            ddlStudentStatus.SelectedValue = Db.Str(st, "Status") == "Inactive" ? "Inactive" : "Active";
        }

        private void ClearForm()
        {
            hfStudentId.Value = "";
            txtName.Text = "";
            txtEnrollment.Text = "";
            txtEmail.Text = "";
            txtPhone.Text = "";
            txtDepartment.Text = "";
            txtRoom.Text = "";
            ddlBlock.SelectedIndex = 0;
            ddlStudentStatus.SelectedValue = "Active";
        }

        private void SetFormReadOnly(bool readOnly)
        {
            txtName.ReadOnly = readOnly;
            txtEnrollment.ReadOnly = readOnly;
            txtEmail.ReadOnly = readOnly;
            txtPhone.ReadOnly = readOnly;
            txtDepartment.ReadOnly = readOnly;
            txtRoom.ReadOnly = readOnly;
            ddlBlock.Enabled = !readOnly;
            ddlStudentStatus.Enabled = !readOnly;
        }

        private void HideStudentForm()
        {
            pnlStudentForm.Visible = false;
            btnSaveStudent.Visible = true;
            SetFormReadOnly(false);
            ClearForm();
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.CssClass = success ? "message text-success" : "message text-danger";
            lblMessage.Text = text;
        }

        protected void btnPrevious_Click(object sender, EventArgs e)
        {
            if (CurrentPage > 0) CurrentPage--;
            BindStudents();
        }

        protected void btnNext_Click(object sender, EventArgs e)
        {
            CurrentPage++;
            BindStudents();
        }
    }
}
