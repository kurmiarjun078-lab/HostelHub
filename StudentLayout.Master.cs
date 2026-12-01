using System;
using HostelHub.Helpers;

namespace HostelHub
{
    public partial class StudentLayout : System.Web.UI.MasterPage
    {
        // Master ka Init page ke Load se pehle chalta hai: login nahi to page khulega hi nahi
        protected override void OnInit(EventArgs e)
        {
            AuthHelper.RequireRole("Student");
            AuthHelper.NoCache();
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
        }
    }
}
