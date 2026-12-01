using System;
using System.Data;
using HostelHub.Helpers;

namespace HostelHub.Admin
{
    public partial class Dashboard : System.Web.UI.Page
    {
        protected string Greeting = "Hello";
        protected int TotalStudents = 0;
        protected int OccupiedRooms = 0;
        protected int TotalRooms = 0;
        protected int PendingComplaints = 0;
        protected int AvailableBeds = 0;
        protected string OccupancyPct = "0";
        protected string AvailablePct = "100";

        protected void Page_Load(object sender, EventArgs e)
        {
            int h = DateTime.Now.Hour;
            Greeting = h < 12 ? "Good Morning" : (h < 17 ? "Good Afternoon" : "Good Evening");

            try
            {
                TotalStudents = Db.ScalarInt("SELECT COUNT(*) FROM dbo.Students");
                TotalRooms = Db.ScalarInt("SELECT COUNT(*) FROM dbo.Rooms");
                OccupiedRooms = Db.ScalarInt("SELECT COUNT(DISTINCT RoomId) FROM dbo.Students WHERE RoomId IS NOT NULL");
                PendingComplaints = Db.ScalarInt("SELECT COUNT(*) FROM dbo.Complaints WHERE Status = 'Pending'");

                int capacity = Db.ScalarInt("SELECT ISNULL(SUM(Capacity), 0) FROM dbo.Rooms");
                int occupiedBeds = Db.ScalarInt("SELECT COUNT(*) FROM dbo.Students WHERE RoomId IS NOT NULL");
                AvailableBeds = Math.Max(0, capacity - occupiedBeds);

                double pct = capacity == 0 ? 0 : occupiedBeds * 100.0 / capacity;
                OccupancyPct = Ui.Pct(pct);
                AvailablePct = Ui.Pct(100.0 - pct);

                DataTable recent = Db.Table(
                    @"SELECT TOP 4 c.Subject, c.Category, c.Status, u.FullName AS StudentName, r.Block, r.RoomNumber
                      FROM dbo.Complaints c
                      INNER JOIN dbo.Students s ON s.StudentId = c.StudentId
                      INNER JOIN dbo.Users u ON u.UserId = s.UserId
                      LEFT JOIN dbo.Rooms r ON r.RoomId = s.RoomId
                      ORDER BY c.CreatedAt DESC, c.ComplaintId DESC");
                rptRecent.DataSource = recent;
                rptRecent.DataBind();
                trNone.Visible = recent.Rows.Count == 0;
            }
            catch (Exception ex)
            {
                lblError.CssClass = "msg error";
                lblError.Text = "Could not load dashboard data: " + ex.Message;
            }
        }
    }
}
