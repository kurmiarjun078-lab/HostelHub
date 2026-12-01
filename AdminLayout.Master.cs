using System;
using HostelHub.Helpers;

namespace HostelHub
{
    public partial class AdminLayout : System.Web.UI.MasterPage
    {
        // Sirf Admin role wale hi ye pages dekh sakte hain
        protected override void OnInit(EventArgs e)
        {
            AuthHelper.RequireRole("Admin");
            AuthHelper.NoCache();
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
        }
    }
}
