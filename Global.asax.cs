using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;
using System.Web.SessionState;

namespace HostelHub
{
    public class Global : HttpApplication
    {
        void Application_Start(object sender, EventArgs e)
        {
            // Code that runs on application startup
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            // Database + tables + starter data (admin login) khud ban jayenge
            HostelHub.Helpers.DbInitializer.EnsureReady();
        }

        // Agar SQL Server pehli baar band tha, to agli requests par dobara try hoga
        void Application_BeginRequest(object sender, EventArgs e)
        {
            HostelHub.Helpers.DbInitializer.EnsureReady();
        }
    }
}