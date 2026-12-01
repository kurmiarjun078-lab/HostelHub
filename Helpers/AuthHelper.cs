using System;
using System.Web;

namespace HostelHub.Helpers
{
    public static class AuthHelper
    {
        public static bool IsLoggedIn
        {
            get { return HttpContext.Current.Session["UserId"] != null; }
        }

        public static string Role
        {
            get { return HttpContext.Current.Session["Role"] as string; }
        }

        public static int UserId
        {
            get
            {
                object v = HttpContext.Current.Session["UserId"];
                return v == null ? 0 : Convert.ToInt32(v);
            }
        }

        // Logged-in student ka StudentId (Students table se), session mein cache hota hai
        public static int StudentId
        {
            get
            {
                object cached = HttpContext.Current.Session["StudentId"];
                if (cached != null) return Convert.ToInt32(cached);

                int id = Db.ScalarInt("SELECT StudentId FROM dbo.Students WHERE UserId = @U",
                                      Db.P("@U", UserId));
                if (id > 0) HttpContext.Current.Session["StudentId"] = id;
                return id;
            }
        }

        // Kisi protected page ke master/Page mein use hota hai
        public static void RequireRole(string role)
        {
            HttpContext ctx = HttpContext.Current;

            if (!IsLoggedIn)
            {
                ctx.Response.Redirect("~/Account/Login.aspx", true);
                return;
            }

            if (Role != role)
            {
                // Galat role: apne hi dashboard par bhej do
                ctx.Response.Redirect(DashboardUrl(Role), true);
            }
        }

        public static string DashboardUrl(string role)
        {
            return role == "Admin" ? "~/Admin/Dashboard.aspx" : "~/Student/Dashboard.aspx";
        }

        // Logout ke baad back button se purana page na dikhe
        public static void NoCache()
        {
            HttpResponse r = HttpContext.Current.Response;
            r.Cache.SetCacheability(HttpCacheability.NoCache);
            r.Cache.SetNoStore();
            r.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-5));
        }
    }
}
