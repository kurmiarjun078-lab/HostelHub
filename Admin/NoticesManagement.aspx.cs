using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Admin
{
    public partial class NoticesManagement : Page
    {
        private const int PageSize = 5;

        private const string Columns =
            @"SELECT NoticeId AS Id, Title, Category, PublishDate, TargetAudience AS Audience, Status, Content AS Description ";

        private const string Source = @" FROM dbo.Notices ";

        private const string Filter =
            @" WHERE (@Search = '' OR Title LIKE @Like OR Content LIKE @Like OR Category LIKE @Like
                      OR TargetAudience LIKE @Like OR Status LIKE @Like)
                 AND (@Category = '' OR Category = @Category)
                 AND (@Status = '' OR Status = @Status) ";

        private const string OrderBy = " ORDER BY PublishDate DESC, NoticeId DESC ";

        private int CurrentPage
        {
            get { return ViewState["NoticePage"] == null ? 0 : (int)ViewState["NoticePage"]; }
            set { ViewState["NoticePage"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindNotices();
            }
        }

        private static string LikePattern(string search)
        {
            string s = search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
            return "%" + s + "%";
        }

        private SqlParameter[] FilterParams()
        {
            string search = (txtSearch.Text ?? "").Trim();
            return new SqlParameter[]
            {
                Db.P("@Search", search),
                Db.P("@Like", LikePattern(search)),
                Db.P("@Category", ddlFilterCategory.SelectedValue),
                Db.P("@Status", ddlFilterStatus.SelectedValue)
            };
        }

        private void BindNotices()
        {
            try
            {
                DataRow st = Db.Row(
                    @"SELECT COUNT(*) AS Total,
                             ISNULL(SUM(CASE WHEN Status = 'Published' THEN 1 ELSE 0 END), 0) AS Published,
                             ISNULL(SUM(CASE WHEN Status = 'Scheduled' THEN 1 ELSE 0 END), 0) AS Scheduled
                      FROM dbo.Notices");
                lblTotalNotices.Text = Db.Int(st, "Total").ToString();
                lblPublished.Text = Db.Int(st, "Published").ToString();
                lblScheduled.Text = Db.Int(st, "Scheduled").ToString();

                int filtered = Db.ScalarInt("SELECT COUNT(*) " + Source + Filter, FilterParams());

                int totalPages = Math.Max(1, (int)Math.Ceiling(filtered / (double)PageSize));
                if (CurrentPage >= totalPages) CurrentPage = totalPages - 1;
                if (CurrentPage < 0) CurrentPage = 0;

                SqlParameter[] ps = FilterParams();
                SqlParameter[] all = new SqlParameter[ps.Length + 2];
                ps.CopyTo(all, 0);
                all[ps.Length] = Db.P("@Off", CurrentPage * PageSize);
                all[ps.Length + 1] = Db.P("@Size", PageSize);

                DataTable page = Db.Table(
                    Columns + Source + Filter + OrderBy + " OFFSET @Off ROWS FETCH NEXT @Size ROWS ONLY", all);

                rptNotices.DataSource = page;
                rptNotices.DataBind();
                trNoNotices.Visible = page.Rows.Count == 0;

                int from = filtered == 0 ? 0 : CurrentPage * PageSize + 1;
                int to = Math.Min((CurrentPage + 1) * PageSize, filtered);

                lblPageInfo.Text = "Showing " + from + " to " + to + " of " + filtered + " notices";
                lblPageNumber.Text = (CurrentPage + 1) + " / " + totalPages;
                btnPrevious.Enabled = CurrentPage > 0;
                btnNext.Enabled = CurrentPage < totalPages - 1;
            }
            catch (Exception ex)
            {
                ShowMessage("Could not load notices: " + ex.Message, false);
            }
        }

        protected string GetCategoryCss(string category)
        {
            switch (category)
            {
                case "General": return "cat-general";
                case "Mess": return "cat-mess";
                case "Maintenance": return "cat-maintenance";
                case "Events": return "cat-events";
                default: return "cat-other";
            }
        }

        protected string GetStatusCss(string status)
        {
            switch (status)
            {
                case "Published": return "status-published";
                case "Scheduled": return "status-scheduled";
                default: return "status-expired";
            }
        }

        protected void btnCreateNotice_Click(object sender, EventArgs e)
        {
            ClearForm();
            lblFormTitle.Text = "Create New Notice";
            btnSaveNotice.Text = "Create Notice";
            pnlNoticeForm.Visible = true;
            lblMessage.Text = "";
        }

        protected void btnSaveNotice_Click(object sender, EventArgs e)
        {
            string title = txtTitle.Text.Trim();
            string description = txtDescription.Text.Trim();
            string category = ddlCategory.SelectedValue;
            string audience = ddlAudience.SelectedValue;
            string status = ddlStatus.SelectedValue;
            string dateText = txtPublishDate.Text.Trim();

            if (title.Length == 0 || description.Length == 0 || dateText.Length == 0)
            {
                ShowMessage("Please enter the title, description, and publish date.", false);
                pnlNoticeForm.Visible = true;
                return;
            }

            if (title.Length > 150)
            {
                ShowMessage("Title can be at most 150 characters.", false);
                pnlNoticeForm.Visible = true;
                return;
            }

            DateTime publishDate;
            if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out publishDate))
            {
                ShowMessage("Please select a valid publish date.", false);
                pnlNoticeForm.Visible = true;
                return;
            }

            if (!new[] { "General", "Mess", "Maintenance", "Events", "Important", "Other" }.Contains(category) ||
                !new[] { "Published", "Scheduled", "Expired" }.Contains(status))
            {
                ShowMessage("Please select a valid category and status.", false);
                pnlNoticeForm.Visible = true;
                return;
            }

            int id;
            int.TryParse(hfNoticeId.Value, out id);

            try
            {
                if (id == 0)
                {
                    Db.Execute(
                        @"INSERT INTO dbo.Notices (Title, Category, Content, TargetAudience, Status, PublishDate, CreatedBy)
                          VALUES (@T, @C, @D, @A, @S, @P, @By)",
                        Db.P("@T", title), Db.P("@C", category), Db.P("@D", description), Db.P("@A", audience),
                        Db.P("@S", status), Db.P("@P", publishDate), Db.P("@By", AuthHelper.UserId));

                    ShowMessage("Notice created successfully.", true);
                }
                else
                {
                    int rows = Db.Execute(
                        @"UPDATE dbo.Notices
                          SET Title = @T, Category = @C, Content = @D, TargetAudience = @A, Status = @S, PublishDate = @P
                          WHERE NoticeId = @Id",
                        Db.P("@T", title), Db.P("@C", category), Db.P("@D", description), Db.P("@A", audience),
                        Db.P("@S", status), Db.P("@P", publishDate), Db.P("@Id", id));

                    if (rows == 0)
                    {
                        ShowMessage("Notice not found.", false);
                        BindNotices();
                        return;
                    }

                    ShowMessage("Notice updated successfully.", true);
                }
            }
            catch (Exception ex)
            {
                ShowMessage("Could not save notice: " + ex.Message, false);
                pnlNoticeForm.Visible = true;
                return;
            }

            HideForm();
            CurrentPage = 0;
            BindNotices();
        }

        protected void rptNotices_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id))
                return;

            try
            {
                if (e.CommandName == "DeleteNotice")
                {
                    Db.Execute("DELETE FROM dbo.Notices WHERE NoticeId = @Id", Db.P("@Id", id));
                    ShowMessage("Notice deleted successfully.", true);
                    BindNotices();
                    return;
                }

                DataRow notice = Db.Row(Columns + Source + " WHERE NoticeId = @Id", Db.P("@Id", id));
                if (notice == null)
                {
                    ShowMessage("Notice not found.", false);
                    BindNotices();
                    return;
                }

                if (e.CommandName == "EditNotice")
                {
                    LoadForm(notice);
                    lblFormTitle.Text = "Edit Notice";
                    btnSaveNotice.Text = "Update Notice";
                    pnlNoticeForm.Visible = true;
                    lblMessage.Text = "";
                }
                else if (e.CommandName == "ViewNotice")
                {
                    LoadForm(notice);
                    lblFormTitle.Text = "Notice Details";
                    btnSaveNotice.Text = "Update Notice";
                    pnlNoticeForm.Visible = true;

                    // View mode: fields band, save button hidden
                    txtTitle.ReadOnly = true;
                    txtDescription.ReadOnly = true;
                    txtPublishDate.ReadOnly = true;
                    ddlCategory.Enabled = false;
                    ddlAudience.Enabled = false;
                    ddlStatus.Enabled = false;
                    btnSaveNotice.Visible = false;
                    lblMessage.Text = "";
                }
            }
            catch (Exception ex)
            {
                ShowMessage("Action failed: " + ex.Message, false);
            }
        }

        private static void SelectOrAdd(DropDownList ddl, string value)
        {
            ddl.ClearSelection();
            ListItem item = ddl.Items.FindByValue(value);
            if (item == null)
            {
                item = new ListItem(value, value);
                ddl.Items.Add(item);
            }
            item.Selected = true;
        }

        private void LoadForm(DataRow notice)
        {
            hfNoticeId.Value = Db.Str(notice, "Id");
            txtTitle.Text = Db.Str(notice, "Title");
            txtDescription.Text = Db.Str(notice, "Description");
            txtPublishDate.Text = Convert.ToDateTime(notice["PublishDate"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            SelectOrAdd(ddlCategory, Db.Str(notice, "Category"));
            SelectOrAdd(ddlAudience, Db.Str(notice, "Audience"));
            SelectOrAdd(ddlStatus, Db.Str(notice, "Status"));
            SetEditMode();
        }

        private void SetEditMode()
        {
            txtTitle.ReadOnly = false;
            txtDescription.ReadOnly = false;
            txtPublishDate.ReadOnly = false;
            ddlCategory.Enabled = true;
            ddlAudience.Enabled = true;
            ddlStatus.Enabled = true;
            btnSaveNotice.Visible = true;
        }

        private void ClearForm()
        {
            hfNoticeId.Value = "";
            txtTitle.Text = "";
            txtDescription.Text = "";
            txtPublishDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            ddlCategory.SelectedValue = "General";
            ddlAudience.SelectedValue = "All Students";
            ddlStatus.SelectedValue = "Published";
            SetEditMode();
        }

        private void HideForm()
        {
            pnlNoticeForm.Visible = false;
            ClearForm();
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            HideForm();
            lblMessage.Text = "";
            BindNotices();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            CurrentPage = 0;
            BindNotices();
        }

        protected void btnFilter_Click(object sender, EventArgs e)
        {
            CurrentPage = 0;
            BindNotices();
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            ddlFilterCategory.SelectedIndex = 0;
            ddlFilterStatus.SelectedIndex = 0;
            CurrentPage = 0;
            lblMessage.Text = "";
            BindNotices();
        }

        protected void btnPrevious_Click(object sender, EventArgs e)
        {
            if (CurrentPage > 0) CurrentPage--;
            BindNotices();
        }

        protected void btnNext_Click(object sender, EventArgs e)
        {
            CurrentPage++;
            BindNotices();
        }

        protected void btnExportCsv_Click(object sender, EventArgs e)
        {
            DataTable dt;
            try
            {
                dt = Db.Table(Columns + Source + Filter + OrderBy, FilterParams());
            }
            catch (Exception ex)
            {
                ShowMessage("Could not export: " + ex.Message, false);
                return;
            }

            StringBuilder csv = new StringBuilder();
            csv.AppendLine("ID,Title,Category,Publish Date,Target Audience,Status,Description");

            foreach (DataRow n in dt.Rows)
            {
                csv.Append(CsvField(Db.Str(n, "Id"))).Append(",");
                csv.Append(CsvField(Db.Str(n, "Title"))).Append(",");
                csv.Append(CsvField(Db.Str(n, "Category"))).Append(",");
                csv.Append(CsvField(Ui.Date(n["PublishDate"], "yyyy-MM-dd"))).Append(",");
                csv.Append(CsvField(Db.Str(n, "Audience"))).Append(",");
                csv.Append(CsvField(Db.Str(n, "Status"))).Append(",");
                csv.AppendLine(CsvField(Db.Str(n, "Description")));
            }

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.ContentEncoding = Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment;filename=HostelNotices.csv");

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

        private void ShowMessage(string message, bool success)
        {
            lblMessage.CssClass = success ? "notice-message text-success" : "notice-message text-danger";
            lblMessage.Text = message;
        }
    }
}
