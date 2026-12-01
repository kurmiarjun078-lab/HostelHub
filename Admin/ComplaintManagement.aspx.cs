using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Admin
{
    public partial class ComplaintManagement : Page
    {
        private const int PageSize = 5;

        private const string Base =
            @" FROM dbo.Complaints c
               INNER JOIN dbo.Students s ON s.StudentId = c.StudentId
               INNER JOIN dbo.Users u ON u.UserId = s.UserId
               LEFT JOIN dbo.Rooms r ON r.RoomId = s.RoomId ";

        private const string Filter =
            @" WHERE (@Search = '' OR CAST(c.ComplaintId AS NVARCHAR(20)) LIKE @Like
                      OR u.FullName LIKE @Like OR r.RoomNumber LIKE @Like OR c.Category LIKE @Like)
                 AND (@Status = '' OR c.Status = @Status) ";

        private const string Columns =
            @"SELECT c.ComplaintId AS Id, u.FullName AS Student, ISNULL(r.Block, '') AS Block,
                     ISNULL(r.RoomNumber, '') AS RoomNumber, c.Category, c.CreatedAt AS [Date], c.Status,
                     c.Subject, ISNULL(c.Description, '') AS Description, ISNULL(c.AdminRemarks, '') AS AdminRemark ";

        private int CurrentPage
        {
            get { return ViewState["ComplaintPage"] == null ? 0 : (int)ViewState["ComplaintPage"]; }
            set { ViewState["ComplaintPage"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindComplaints();
            }
        }

        private static string LikePattern(string search)
        {
            string s = search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
            return "%" + s + "%";
        }

        private System.Data.SqlClient.SqlParameter[] FilterParams()
        {
            string search = (txtSearch.Text ?? "").Trim();
            return new System.Data.SqlClient.SqlParameter[]
            {
                Db.P("@Search", search),
                Db.P("@Like", LikePattern(search)),
                Db.P("@Status", ddlFilterStatus.SelectedValue)
            };
        }

        private string OrderBy()
        {
            return ddlSort.SelectedValue == "Oldest"
                ? " ORDER BY c.CreatedAt, c.ComplaintId "
                : " ORDER BY c.CreatedAt DESC, c.ComplaintId DESC ";
        }

        private void BindComplaints()
        {
            try
            {
                DataRow st = Db.Row(
                    @"SELECT COUNT(*) AS Total,
                             ISNULL(SUM(CASE WHEN Status = 'Pending' THEN 1 ELSE 0 END), 0) AS Pending,
                             ISNULL(SUM(CASE WHEN Status = 'In Progress' THEN 1 ELSE 0 END), 0) AS InProgress,
                             ISNULL(SUM(CASE WHEN Status = 'Resolved' THEN 1 ELSE 0 END), 0) AS Resolved
                      FROM dbo.Complaints");
                lblTotal.Text = Db.Int(st, "Total").ToString();
                lblPending.Text = Db.Int(st, "Pending").ToString();
                lblInProgress.Text = Db.Int(st, "InProgress").ToString();
                lblResolved.Text = Db.Int(st, "Resolved").ToString();

                int filtered = Db.ScalarInt("SELECT COUNT(*) " + Base + Filter, FilterParams());

                int totalPages = Math.Max(1, (int)Math.Ceiling(filtered / (double)PageSize));
                if (CurrentPage >= totalPages) CurrentPage = totalPages - 1;
                if (CurrentPage < 0) CurrentPage = 0;

                System.Data.SqlClient.SqlParameter[] ps = FilterParams();
                System.Data.SqlClient.SqlParameter[] all = new System.Data.SqlClient.SqlParameter[ps.Length + 2];
                ps.CopyTo(all, 0);
                all[ps.Length] = Db.P("@Off", CurrentPage * PageSize);
                all[ps.Length + 1] = Db.P("@Size", PageSize);

                DataTable page = Db.Table(
                    Columns + Base + Filter + OrderBy() + " OFFSET @Off ROWS FETCH NEXT @Size ROWS ONLY", all);

                rptComplaints.DataSource = page;
                rptComplaints.DataBind();
                trNoRecords.Visible = page.Rows.Count == 0;

                int showingFrom = filtered == 0 ? 0 : CurrentPage * PageSize + 1;
                int showingTo = Math.Min((CurrentPage + 1) * PageSize, filtered);

                lblPageInfo.Text = "Showing " + showingFrom + " to " + showingTo + " of " + filtered + " entries";
                btnPrevious.Enabled = CurrentPage > 0;
                btnNext.Enabled = CurrentPage < totalPages - 1;
            }
            catch (Exception ex)
            {
                ShowError("Could not load complaints: " + ex.Message);
            }
        }

        protected string GetStatusCss(string status)
        {
            switch (status)
            {
                case "In Progress":
                    return "status-progress";
                case "Resolved":
                    return "status-resolved";
                default:
                    return "status-pending";
            }
        }

        protected string FirstLetter(string name)
        {
            return Ui.Initial(name);
        }

        protected void btnShowAdd_Click(object sender, EventArgs e)
        {
            ClearForm();
            lblFormTitle.Text = "Log Complaint";
            btnSaveComplaint.Text = "Save Complaint";
            SetFormReadOnly(false);
            pnlComplaintForm.Visible = true;
            lblMessage.Text = "";
        }

        // Naam ya enrollment se StudentId dhoondho. 0 = nahi mila, -1 = ek se zyada
        private int FindStudent(string text)
        {
            DataTable dt = Db.Table(
                @"SELECT TOP 2 s.StudentId, CASE WHEN u.EnrollmentNo = @T THEN 0 ELSE 1 END AS Rnk
                  FROM dbo.Students s INNER JOIN dbo.Users u ON u.UserId = s.UserId
                  WHERE u.EnrollmentNo = @T OR u.FullName = @T
                  ORDER BY CASE WHEN u.EnrollmentNo = @T THEN 0 ELSE 1 END, s.StudentId",
                Db.P("@T", text));

            if (dt.Rows.Count == 0) return 0;
            if (dt.Rows.Count > 1 && Db.Int(dt.Rows[0], "Rnk") != 0) return -1;
            return Db.Int(dt.Rows[0], "StudentId");
        }

        protected void btnSaveComplaint_Click(object sender, EventArgs e)
        {
            string student = txtStudent.Text.Trim();
            string description = txtDescription.Text.Trim();
            string category = ddlCategory.SelectedValue;
            string status = ddlComplaintStatus.SelectedValue;
            string remark = txtAdminRemark.Text.Trim();

            if (student.Length == 0 || description.Length == 0)
            {
                ShowError("Please enter the student name (or enrollment number) and the complaint description.");
                return;
            }

            if (description.Length > 1000 || remark.Length > 500)
            {
                ShowError("Description can be at most 1000 characters and the remark at most 500.");
                return;
            }

            int id;
            int.TryParse(hfComplaintId.Value, out id);

            try
            {
                int studentId = FindStudent(student);
                if (studentId == 0)
                {
                    ShowError("No student found with this name or enrollment number.");
                    return;
                }
                if (studentId == -1)
                {
                    ShowError("More than one student has this name. Please use the enrollment number.");
                    return;
                }

                if (id == 0)
                {
                    string subject = description.Length > 60 ? description.Substring(0, 57) + "..." : description;

                    Db.Execute(
                        @"INSERT INTO dbo.Complaints (StudentId, Category, Subject, Description, Status, AdminRemarks, UpdatedAt, ResolvedAt)
                          VALUES (@S, @C, @Sub, @D, @St, @R, NULL,
                                  CASE WHEN @St = 'Resolved' THEN SYSDATETIME() ELSE NULL END)",
                        Db.P("@S", studentId), Db.P("@C", category), Db.P("@Sub", subject),
                        Db.P("@D", description), Db.P("@St", status),
                        Db.P("@R", remark.Length == 0 ? null : remark));

                    ShowSuccess("Complaint logged successfully.");
                }
                else
                {
                    int rows = Db.Execute(
                        @"UPDATE dbo.Complaints
                          SET StudentId = @S, Category = @C, Description = @D, Status = @St, AdminRemarks = @R,
                              UpdatedAt = SYSDATETIME(),
                              ResolvedAt = CASE WHEN @St = 'Resolved' THEN ISNULL(ResolvedAt, SYSDATETIME()) ELSE NULL END
                          WHERE ComplaintId = @Id",
                        Db.P("@S", studentId), Db.P("@C", category), Db.P("@D", description),
                        Db.P("@St", status), Db.P("@R", remark.Length == 0 ? null : remark), Db.P("@Id", id));

                    if (rows == 0)
                    {
                        ShowError("Complaint record was not found.");
                        BindComplaints();
                        return;
                    }
                    ShowSuccess("Complaint updated successfully.");
                }
            }
            catch (Exception ex)
            {
                ShowError("Could not save complaint: " + ex.Message);
                return;
            }

            HideForm();
            CurrentPage = 0;
            BindComplaints();
        }

        protected void btnCancelForm_Click(object sender, EventArgs e)
        {
            HideForm();
            lblMessage.Text = "";
            BindComplaints();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            CurrentPage = 0;
            BindComplaints();
        }

        protected void btnPrevious_Click(object sender, EventArgs e)
        {
            if (CurrentPage > 0) CurrentPage--;
            BindComplaints();
        }

        protected void btnNext_Click(object sender, EventArgs e)
        {
            CurrentPage++;
            BindComplaints();
        }

        protected void rptComplaints_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id))
                return;

            try
            {
                if (e.CommandName == "DeleteComplaint")
                {
                    Db.Execute("DELETE FROM dbo.Complaints WHERE ComplaintId = @Id", Db.P("@Id", id));
                    ShowSuccess("Complaint deleted successfully.");
                    BindComplaints();
                    return;
                }

                DataRow c = Db.Row(
                    "SELECT u.EnrollmentNo, u.FullName, ISNULL(r.Block, '') AS Block, ISNULL(r.RoomNumber, '') AS RoomNumber, " +
                    "c.Category, c.Status, ISNULL(c.Description, '') AS Description, ISNULL(c.AdminRemarks, '') AS AdminRemark " +
                    Base + " WHERE c.ComplaintId = @Id", Db.P("@Id", id));

                if (c == null)
                {
                    ShowError("Complaint record was not found.");
                    BindComplaints();
                    return;
                }

                if (e.CommandName == "EditComplaint")
                {
                    LoadComplaint(id, c);
                    lblFormTitle.Text = "Update Complaint";
                    btnSaveComplaint.Text = "Update Complaint";
                    SetFormReadOnly(false);
                    pnlComplaintForm.Visible = true;
                    lblMessage.Text = "";
                }
                else if (e.CommandName == "ViewComplaint")
                {
                    LoadComplaint(id, c);
                    lblFormTitle.Text = "Complaint Details";
                    SetFormReadOnly(true);
                    pnlComplaintForm.Visible = true;
                    lblMessage.Text = "";
                }
            }
            catch (Exception ex)
            {
                ShowError("Action failed: " + ex.Message);
            }
        }

        private void LoadComplaint(int id, DataRow c)
        {
            hfComplaintId.Value = id.ToString();

            // Enrollment unique hota hai, isliye wahi dikhao (naam duplicate ho sakta hai)
            string enrollment = Db.Str(c, "EnrollmentNo");
            txtStudent.Text = enrollment.Length > 0 ? enrollment : Db.Str(c, "FullName");
            txtRoom.Text = Ui.RoomLabel(Db.Str(c, "Block"), Db.Str(c, "RoomNumber"));
            txtDescription.Text = Db.Str(c, "Description");
            txtAdminRemark.Text = Db.Str(c, "AdminRemark");

            ddlCategory.ClearSelection();
            ListItem cat = ddlCategory.Items.FindByValue(Db.Str(c, "Category"));
            if (cat == null)
            {
                cat = new ListItem(Db.Str(c, "Category"), Db.Str(c, "Category"));
                ddlCategory.Items.Add(cat);
            }
            cat.Selected = true;

            ddlComplaintStatus.SelectedValue = Db.Str(c, "Status");
        }

        private void ClearForm()
        {
            hfComplaintId.Value = "";
            txtStudent.Text = "";
            txtRoom.Text = "";
            txtDescription.Text = "";
            txtAdminRemark.Text = "";

            ddlCategory.SelectedValue = "Plumbing";
            ddlComplaintStatus.SelectedValue = "Pending";
        }

        private void SetFormReadOnly(bool readOnly)
        {
            txtStudent.ReadOnly = readOnly;
            txtRoom.ReadOnly = true;   // room student record se aata hai
            txtDescription.ReadOnly = readOnly;
            txtAdminRemark.ReadOnly = readOnly;

            ddlCategory.Enabled = !readOnly;
            ddlComplaintStatus.Enabled = !readOnly;
            btnSaveComplaint.Visible = !readOnly;
        }

        private void HideForm()
        {
            pnlComplaintForm.Visible = false;
            SetFormReadOnly(false);
            ClearForm();
        }

        private void ShowError(string message)
        {
            lblMessage.CssClass = "message-label text-danger";
            lblMessage.Text = message;
        }

        private void ShowSuccess(string message)
        {
            lblMessage.CssClass = "message-label text-success";
            lblMessage.Text = message;
        }

        protected void btnExportCsv_Click(object sender, EventArgs e)
        {
            DataTable dt;
            try
            {
                dt = Db.Table(Columns + Base + Filter + OrderBy(), FilterParams());
            }
            catch (Exception ex)
            {
                ShowError("Could not export: " + ex.Message);
                return;
            }

            StringBuilder csv = new StringBuilder();
            csv.AppendLine("ID,Student,Room,Category,Date,Status,Description,Admin Remark");

            foreach (DataRow c in dt.Rows)
            {
                csv.Append(CsvField(Db.Str(c, "Id"))).Append(",");
                csv.Append(CsvField(Db.Str(c, "Student"))).Append(",");
                csv.Append(CsvField(Ui.RoomLabel(Db.Str(c, "Block"), Db.Str(c, "RoomNumber")))).Append(",");
                csv.Append(CsvField(Db.Str(c, "Category"))).Append(",");
                csv.Append(CsvField(Ui.Date(c["Date"], "yyyy-MM-dd"))).Append(",");
                csv.Append(CsvField(Db.Str(c, "Status"))).Append(",");
                csv.Append(CsvField(Db.Str(c, "Description"))).Append(",");
                csv.AppendLine(CsvField(Db.Str(c, "AdminRemark")));
            }

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.ContentEncoding = Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment;filename=Complaints.csv");

            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.Write(csv.ToString());
            Response.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private string CsvField(string value)
        {
            if (value == null)
                value = "";

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
