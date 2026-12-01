using System;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public partial class MyComplaints : System.Web.UI.Page
    {
        protected int TotalCount = 0;
        protected int PendingCount = 0;
        protected int ResolvedCount = 0;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && Request.QueryString["ok"] == "1")
                ShowMessage("Your complaint has been submitted successfully.", true);

            try
            {
                LoadComplaints();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not load complaints: " + ex.Message, false);
            }
        }

        private void LoadComplaints()
        {
            int studentId = AuthHelper.StudentId;

            DataRow c = Db.Row(
                @"SELECT COUNT(*) AS Total,
                         ISNULL(SUM(CASE WHEN Status <> 'Resolved' THEN 1 ELSE 0 END), 0) AS Pending,
                         ISNULL(SUM(CASE WHEN Status = 'Resolved' THEN 1 ELSE 0 END), 0) AS Resolved
                  FROM dbo.Complaints WHERE StudentId = @S", Db.P("@S", studentId));
            TotalCount = Db.Int(c, "Total");
            PendingCount = Db.Int(c, "Pending");
            ResolvedCount = Db.Int(c, "Resolved");

            DataTable dt = Db.Table(
                @"SELECT ComplaintId, Category, Subject, Status, AdminRemarks, CreatedAt
                  FROM dbo.Complaints
                  WHERE StudentId = @S AND (@Status = '' OR Status = @Status)
                  ORDER BY CreatedAt DESC, ComplaintId DESC",
                Db.P("@S", studentId), Db.P("@Status", ddlFilter.SelectedValue));

            rptComplaints.DataSource = dt;
            rptComplaints.DataBind();
            trNone.Visible = dt.Rows.Count == 0;
        }

        // Admin ne remark diya ho to subject ke neeche chhote text mein dikhao
        protected string RemarkHtml(string remark)
        {
            if (string.IsNullOrWhiteSpace(remark)) return "";
            return "<div class=\"text-muted\" style=\"font-size:12px\">Admin: " + HttpUtility.HtmlEncode(remark) + "</div>";
        }

        protected void cvDescription_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = (args.Value ?? "").Length <= 1000;
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int studentId = AuthHelper.StudentId;
            if (studentId == 0)
            {
                ShowMessage("Student profile not found. Please contact the hostel office.", false);
                return;
            }

            try
            {
                Db.Execute(
                    @"INSERT INTO dbo.Complaints (StudentId, Category, Subject, Description, Status)
                      VALUES (@S, @C, @Sub, @Desc, 'Pending')",
                    Db.P("@S", studentId),
                    Db.P("@C", ddlCategory.SelectedValue),
                    Db.P("@Sub", txtSubject.Text.Trim()),
                    Db.P("@Desc", txtDescription.Text.Trim().Length == 0 ? null : txtDescription.Text.Trim()));

                // Refresh par dobara submit na ho, isliye redirect
                Response.Redirect("~/Student/MyComplaints.aspx?ok=1", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not submit complaint: " + ex.Message, false);
            }
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            txtSubject.Text = "";
            txtDescription.Text = "";
            ddlCategory.SelectedIndex = 0;
        }

        protected void ddlFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Page_Load mein list pehle hi naye filter ke saath load ho chuki hai
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.CssClass = success ? "msg success" : "msg error";
            lblMessage.Text = text;
        }
    }
}
