using System;
using System.Data;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public partial class Notices : System.Web.UI.Page
    {
        private static readonly string[] Filters =
            new string[] { "All", "Important", "Maintenance", "Events", "Mess", "General" };

        private string CurrentFilter
        {
            get { return ViewState["Filter"] == null ? "All" : (string)ViewState["Filter"]; }
            set { ViewState["Filter"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Bind();
        }

        private void Bind()
        {
            rptPills.DataSource = Filters;
            rptPills.DataBind();

            try
            {
                DataRow p = StudentData.GetProfile(AuthHelper.UserId);
                string block = p == null ? "" : Db.Str(p, "Block");
                string category = CurrentFilter == "All" ? "" : CurrentFilter;

                DataTable dt = StudentData.GetNotices(block, category, 60);
                rptNotices.DataSource = dt;
                rptNotices.DataBind();
                pnlNone.Visible = dt.Rows.Count == 0;
            }
            catch (Exception ex)
            {
                lblError.CssClass = "msg error";
                lblError.Text = "Could not load notices: " + ex.Message;
            }
        }

        protected void rptPills_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "Filter")
            {
                CurrentFilter = Convert.ToString(e.CommandArgument);
                Bind();
            }
        }

        protected string PillCss(string name)
        {
            return name == CurrentFilter ? "pill on" : "pill";
        }

        protected bool NeedsToggle(string text, int max)
        {
            return text != null && text.Trim().Length > max;
        }

        protected string ShortText(string text, int max)
        {
            if (text == null) return "";
            text = text.Trim();
            if (text.Length <= max) return text;
            return text.Substring(0, max).TrimEnd() + "...";
        }
    }
}
