using System;
using HostelHub.Helpers;

namespace HostelHub
{
    // Site ka root ("/") page: login hai to dashboard, nahi to public home page
    public partial class RootDefault : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (AuthHelper.IsLoggedIn)
                Response.Redirect(AuthHelper.DashboardUrl(AuthHelper.Role), false);
            else
                Response.Redirect("~/Public/Default.aspx", false);

            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
