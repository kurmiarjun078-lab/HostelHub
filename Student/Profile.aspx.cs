using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public partial class Profile : System.Web.UI.Page
    {
        protected string Initial = "?";
        protected string FullName = "";
        protected string Enrollment = "";
        protected string StatusText = "Active";
        protected string Email = "";
        protected string Phone = "Not added";
        protected string DobText = "Not added";
        protected string Gender = "Not added";
        protected string BlockText = "Not assigned";
        protected string RoomText = "Not assigned";
        protected string BedText = "-";
        protected string Course = "Not added";
        protected string Department = "Not added";
        protected string SemesterText = "Not added";
        protected string GuardianName = "Not added";
        protected string GuardianRelation = "Not added";
        protected string GuardianPhone = "Not added";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && Request.QueryString["saved"] == "1")
                ShowMessage("Profile updated successfully.", true);

            LoadProfile(false);
        }

        // fillForm = true to edit form ke fields bhi bhar do
        private void LoadProfile(bool fillForm)
        {
            DataRow p;
            try
            {
                p = StudentData.GetProfile(AuthHelper.UserId);
            }
            catch (Exception ex)
            {
                ShowMessage("Could not load profile: " + ex.Message, false);
                return;
            }

            if (p == null)
            {
                ShowMessage("Student profile not found. Please contact the hostel office.", false);
                return;
            }

            FullName = Db.Str(p, "FullName");
            Initial = Ui.Initial(FullName);
            Enrollment = Db.Str(p, "EnrollmentNo");
            StatusText = Db.Str(p, "Status");
            Email = Db.Str(p, "Email");

            Phone = Or(Db.Str(p, "Phone"));
            Gender = Or(Db.Str(p, "Gender"));
            Course = Or(Db.Str(p, "Course"));
            Department = Or(Db.Str(p, "Department"));
            GuardianName = Or(Db.Str(p, "GuardianName"));
            GuardianRelation = Or(Db.Str(p, "GuardianRelation"));
            GuardianPhone = Or(Db.Str(p, "GuardianPhone"));

            if (p["DateOfBirth"] != DBNull.Value)
                DobText = Ui.Date(p["DateOfBirth"], "dd MMM yyyy");

            if (p["Semester"] != DBNull.Value)
                SemesterText = Ui.Ordinal(Db.Int(p, "Semester")) + " Semester";

            if (p["RoomId"] != DBNull.Value)
            {
                BlockText = Db.Str(p, "RoomBlock");
                RoomText = Db.Str(p, "RoomNo");
                BedText = p["BedNumber"] == DBNull.Value ? "-" : Db.Str(p, "BedNumber");
            }

            if (fillForm)
            {
                txtPhone.Text = Db.Str(p, "Phone");
                txtDob.Text = p["DateOfBirth"] == DBNull.Value
                    ? "" : Convert.ToDateTime(p["DateOfBirth"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                SelectIfExists(ddlGender, Db.Str(p, "Gender"));
                SelectIfExists(ddlSemester, Db.Str(p, "Semester"));
                txtGuardianName.Text = Db.Str(p, "GuardianName");
                SelectIfExists(ddlRelation, Db.Str(p, "GuardianRelation"));
                txtGuardianPhone.Text = Db.Str(p, "GuardianPhone");
            }
        }

        private static string Or(string value)
        {
            return string.IsNullOrEmpty(value) ? "Not added" : value;
        }

        private static void SelectIfExists(System.Web.UI.WebControls.DropDownList ddl, string value)
        {
            ddl.ClearSelection();
            System.Web.UI.WebControls.ListItem item = ddl.Items.FindByValue(value);
            if (item != null) item.Selected = true;
        }

        protected void btnEdit_Click(object sender, EventArgs e)
        {
            LoadProfile(true);
            pnlEdit.Visible = true;
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            pnlEdit.Visible = false;
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                pnlEdit.Visible = true;
                return;
            }

            object dob = DBNull.Value;
            string dobText = txtDob.Text.Trim();
            if (dobText.Length > 0)
            {
                DateTime parsed;
                if (!DateTime.TryParseExact(dobText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                    || parsed > DateTime.Today || parsed.Year < 1950)
                {
                    ShowMessage("Please enter a valid date of birth.", false);
                    pnlEdit.Visible = true;
                    return;
                }
                dob = parsed;
            }

            object semester = DBNull.Value;
            if (ddlSemester.SelectedValue.Length > 0) semester = Convert.ToInt32(ddlSemester.SelectedValue);

            try
            {
                int studentId = AuthHelper.StudentId;

                using (SqlConnection con = Db.GetConnection())
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        using (SqlCommand cmd = Db.Cmd(con, tx,
                            "UPDATE dbo.Users SET Phone = @Phone WHERE UserId = @U",
                            Db.P("@Phone", txtPhone.Text.Trim().Length == 0 ? null : txtPhone.Text.Trim()),
                            Db.P("@U", AuthHelper.UserId)))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        using (SqlCommand cmd = Db.Cmd(con, tx,
                            @"UPDATE dbo.Students
                              SET DateOfBirth = @Dob, Gender = @Gender, Semester = @Sem,
                                  GuardianName = @GN, GuardianRelation = @GR, GuardianPhone = @GP
                              WHERE StudentId = @S",
                            Db.P("@Dob", dob),
                            Db.P("@Gender", ddlGender.SelectedValue.Length == 0 ? null : ddlGender.SelectedValue),
                            Db.P("@Sem", semester),
                            Db.P("@GN", txtGuardianName.Text.Trim().Length == 0 ? null : txtGuardianName.Text.Trim()),
                            Db.P("@GR", ddlRelation.SelectedValue.Length == 0 ? null : ddlRelation.SelectedValue),
                            Db.P("@GP", txtGuardianPhone.Text.Trim().Length == 0 ? null : txtGuardianPhone.Text.Trim()),
                            Db.P("@S", studentId)))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                }

                // Refresh par dobara save na ho, isliye redirect
                Response.Redirect("~/Student/Profile.aspx?saved=1", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not save profile: " + ex.Message, false);
                pnlEdit.Visible = true;
            }
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.CssClass = success ? "msg success" : "msg error";
            lblMessage.Text = text;
        }
    }
}
