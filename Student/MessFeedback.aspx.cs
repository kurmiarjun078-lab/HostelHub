using System;
using System.Data;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public partial class MessFeedback : System.Web.UI.Page
    {
        protected string HistoryLabel = "Last 30 Days";

        private bool ShowAll
        {
            get { return ViewState["ShowAll"] != null && (bool)ViewState["ShowAll"]; }
            set { ViewState["ShowAll"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && Request.QueryString["ok"] == "1")
                ShowMessage("Thank you! Your feedback has been saved.", true);

            LoadHistory();
        }

        private void LoadHistory()
        {
            try
            {
                string sql = @"SELECT CreatedAt, Taste, Quality, Hygiene, Comment
                               FROM dbo.MessFeedback
                               WHERE StudentId = @S "
                           + (ShowAll ? "" : "AND CreatedAt >= DATEADD(DAY, -30, SYSDATETIME()) ")
                           + "ORDER BY CreatedAt DESC, FeedbackId DESC";

                DataTable dt = Db.Table(sql, Db.P("@S", AuthHelper.StudentId));
                rptHistory.DataSource = dt;
                rptHistory.DataBind();
                trNone.Visible = dt.Rows.Count == 0;
            }
            catch (Exception ex)
            {
                ShowMessage("Could not load feedback history: " + ex.Message, false);
            }

            HistoryLabel = ShowAll ? "All Time" : "Last 30 Days";
            lnkToggleHistory.Text = ShowAll ? "Show Last 30 Days &larr;" : "View Full History &rarr;";
        }

        protected void lnkToggleHistory_Click(object sender, EventArgs e)
        {
            ShowAll = !ShowAll;
            LoadHistory();
        }

        private static int ParseRating(string text)
        {
            int v;
            if (!int.TryParse(text, out v)) return 0;
            return (v >= 1 && v <= 5) ? v : 0;
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            int taste = ParseRating(hfTaste.Value);
            int quality = ParseRating(hfQuality.Value);
            int hygiene = ParseRating(hfHygiene.Value);

            if (taste == 0 || quality == 0 || hygiene == 0)
            {
                ShowMessage("Please give a rating from 1 to 5 stars for Taste, Quality and Hygiene.", false);
                return;
            }

            string comment = txtComment.Text.Trim();
            if (comment.Length > 500)
            {
                ShowMessage("Comment can be at most 500 characters.", false);
                return;
            }

            int studentId = AuthHelper.StudentId;
            if (studentId == 0)
            {
                ShowMessage("Student profile not found. Please contact the hostel office.", false);
                return;
            }

            try
            {
                // Din mein ek hi feedback: aaj ka ho to update, warna naya
                int existing = Db.ScalarInt(
                    @"SELECT TOP 1 FeedbackId FROM dbo.MessFeedback
                      WHERE StudentId = @S AND CAST(CreatedAt AS DATE) = CAST(SYSDATETIME() AS DATE)
                      ORDER BY FeedbackId DESC", Db.P("@S", studentId));

                if (existing > 0)
                {
                    Db.Execute(
                        @"UPDATE dbo.MessFeedback
                          SET Taste = @T, Quality = @Q, Hygiene = @H, Comment = @C, CreatedAt = SYSDATETIME()
                          WHERE FeedbackId = @Id",
                        Db.P("@T", taste), Db.P("@Q", quality), Db.P("@H", hygiene),
                        Db.P("@C", comment.Length == 0 ? null : comment), Db.P("@Id", existing));
                }
                else
                {
                    Db.Execute(
                        @"INSERT INTO dbo.MessFeedback (StudentId, Taste, Quality, Hygiene, Comment)
                          VALUES (@S, @T, @Q, @H, @C)",
                        Db.P("@S", studentId), Db.P("@T", taste), Db.P("@Q", quality), Db.P("@H", hygiene),
                        Db.P("@C", comment.Length == 0 ? null : comment));
                }

                Response.Redirect("~/Student/MessFeedback.aspx?ok=1", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not save feedback: " + ex.Message, false);
            }
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.CssClass = success ? "msg success" : "msg error";
            lblMessage.Text = text;
        }
    }
}
