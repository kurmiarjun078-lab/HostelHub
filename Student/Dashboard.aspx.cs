using System;
using System.Data;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public partial class Dashboard : System.Web.UI.Page
    {
        // Ye fields aspx ke andar <%: ... %> se dikhte hain
        protected string Greeting = "Hello";
        protected string FirstName = "";
        protected string RoomText = "Not assigned";
        protected string BlockText = "No block";
        protected string FloorText = "-";
        protected string RoommatesText = "-";
        protected string SeaterText = "-";
        protected int TotalComplaints = 0;
        protected int PendingComplaints = 0;
        protected string FeesText = "\u20B90";
        protected string DueText = "No dues";
        protected string AttendanceText = "0";
        protected string AttendanceWidth = "0";
        protected string AttendanceUpdated = "No attendance records yet";
        protected string BreakfastText = "Menu not added yet";
        protected string LunchText = "Menu not added yet";
        protected string DinnerText = "Menu not added yet";

        protected void Page_Load(object sender, EventArgs e)
        {
            int h = DateTime.Now.Hour;
            Greeting = h < 12 ? "Good Morning" : (h < 17 ? "Good Afternoon" : "Good Evening");

            try
            {
                LoadData();
            }
            catch (Exception ex)
            {
                lblError.CssClass = "msg error";
                lblError.Text = "Could not load dashboard data: " + ex.Message;
            }
        }

        private void LoadData()
        {
            DataRow p = StudentData.GetProfile(AuthHelper.UserId);
            if (p == null)
            {
                lblError.CssClass = "msg error";
                lblError.Text = "Student profile not found. Please contact the hostel office.";
                return;
            }

            int studentId = Db.Int(p, "StudentId");
            FirstName = Ui.FirstName(Db.Str(p, "FullName"));

            // ---- Room ----
            if (p["RoomId"] != DBNull.Value)
            {
                string block = Db.Str(p, "RoomBlock");
                RoomText = Ui.RoomLabel(block, Db.Str(p, "RoomNo"));
                BlockText = block;
                FloorText = block + ", " + Ui.Ordinal(Db.Int(p, "RoomFloor")) + " Floor";

                int capacity = Db.Int(p, "RoomCapacity");
                int occupied = StudentData.GetRoomOccupants(Db.Int(p, "RoomId")).Rows.Count;
                RoommatesText = occupied + " Occupied, " + Math.Max(0, capacity - occupied) + " Vacant";
                SeaterText = capacity + "-Seater";
            }

            // ---- Complaints ----
            DataRow c = Db.Row(
                @"SELECT COUNT(*) AS Total,
                         ISNULL(SUM(CASE WHEN Status <> 'Resolved' THEN 1 ELSE 0 END), 0) AS Pending
                  FROM dbo.Complaints WHERE StudentId = @S", Db.P("@S", studentId));
            TotalComplaints = Db.Int(c, "Total");
            PendingComplaints = Db.Int(c, "Pending");

            DataTable recent = Db.Table(
                @"SELECT TOP 3 ComplaintId, Category, CreatedAt, Status
                  FROM dbo.Complaints WHERE StudentId = @S
                  ORDER BY CreatedAt DESC, ComplaintId DESC", Db.P("@S", studentId));
            rptComplaints.DataSource = recent;
            rptComplaints.DataBind();
            trNoComplaints.Visible = recent.Rows.Count == 0;

            // ---- Fees ----
            DataRow f = Db.Row(
                @"SELECT ISNULL(SUM(Amount), 0) AS Due, MIN(DueDate) AS NextDue
                  FROM dbo.Fees WHERE StudentId = @S AND Status <> 'Paid'", Db.P("@S", studentId));
            decimal due = Convert.ToDecimal(f["Due"]);
            FeesText = Ui.Money(due);
            DueText = (due > 0 && f["NextDue"] != DBNull.Value)
                ? "Due: " + Ui.Date(f["NextDue"], "dd MMM yyyy")
                : "No dues";

            // ---- Attendance ----
            DataRow a = Db.Row(
                @"SELECT COUNT(*) AS Total,
                         ISNULL(SUM(CASE WHEN Status = 'Present' THEN 1 ELSE 0 END), 0) AS Present,
                         MAX(AttendanceDate) AS LastDate
                  FROM dbo.Attendance WHERE StudentId = @S", Db.P("@S", studentId));
            int total = Db.Int(a, "Total");
            if (total > 0)
            {
                double pct = Db.Int(a, "Present") * 100.0 / total;
                AttendanceText = Math.Round(pct).ToString("0");
                AttendanceWidth = Ui.Pct(pct);
                AttendanceUpdated = "Last updated: " + Ui.Date(a["LastDate"], "dd MMM yyyy");
            }

            // ---- Today's mess ----
            DataRow m = Db.Row("SELECT Breakfast, Lunch, Dinner FROM dbo.MessMenu WHERE DayName = @D",
                               Db.P("@D", DateTime.Today.DayOfWeek.ToString()));
            if (m != null)
            {
                BreakfastText = Db.Str(m, "Breakfast");
                LunchText = Db.Str(m, "Lunch");
                DinnerText = Db.Str(m, "Dinner");
            }

            // ---- Notices ----
            DataTable notices = StudentData.GetNotices(Db.Str(p, "Block"), "", 3);
            rptNotices.DataSource = notices;
            rptNotices.DataBind();
            lblNoNotices.Visible = notices.Rows.Count == 0;
        }

        protected string MealCss(string meal)
        {
            return meal == Ui.CurrentMeal() ? "meal-item now" : "meal-item";
        }

        protected string NowText(string meal)
        {
            return meal == Ui.CurrentMeal() ? " \u2022 Now Serving" : "";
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
