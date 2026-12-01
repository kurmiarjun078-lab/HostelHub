using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public class BedInfo
    {
        public int BedNo { get; set; }
        public string Who { get; set; }
        public string StatusText { get; set; }
        public bool IsMine { get; set; }
        public string Css { get; set; }
    }

    public class MateInfo
    {
        public string Initials { get; set; }
        public string Name { get; set; }
        public string Detail { get; set; }
    }

    public partial class MyRoom : System.Web.UI.Page
    {
        protected string RoomLabel = "";
        protected string SeaterText = "";
        protected string LocationText = "";
        protected int OccupiedCount = 0;
        protected int AvailableCount = 0;
        protected string EmptyBedsText = "";

        private int _roomId = 0;
        private int _studentId = 0;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && Request.QueryString["requested"] == "1")
                ShowMessage("Your room change request has been submitted.", true);

            try
            {
                LoadRoom();
                LoadRequests();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not load room details: " + ex.Message, false);
            }
        }

        private void LoadRoom()
        {
            DataRow p = StudentData.GetProfile(AuthHelper.UserId);
            if (p == null)
            {
                ShowMessage("Student profile not found. Please contact the hostel office.", false);
                return;
            }

            _studentId = Db.Int(p, "StudentId");

            if (p["RoomId"] == DBNull.Value)
            {
                pnlNoRoom.Visible = true;
                pnlRoom.Visible = false;
                return;
            }

            _roomId = Db.Int(p, "RoomId");
            string block = Db.Str(p, "RoomBlock");
            int capacity = Db.Int(p, "RoomCapacity");
            string wing = Db.Str(p, "RoomWing");

            RoomLabel = Ui.RoomLabel(block, Db.Str(p, "RoomNo"));
            SeaterText = capacity + "-Seater";
            LocationText = block + " \u2022 " + Ui.Ordinal(Db.Int(p, "RoomFloor")) + " Floor"
                           + (wing.Length > 0 ? " \u2022 " + wing : "");

            DataTable occupants = StudentData.GetRoomOccupants(_roomId);

            // Bed -> kaun (bed number nahi mila to agle khaali bed par dikhao)
            string[] names = new string[capacity + 1];
            bool[] mine = new bool[capacity + 1];
            List<DataRow> unplaced = new List<DataRow>();

            foreach (DataRow r in occupants.Rows)
            {
                int bed = r["BedNumber"] == DBNull.Value ? 0 : Convert.ToInt32(r["BedNumber"]);
                if (bed >= 1 && bed <= capacity && names[bed] == null)
                {
                    names[bed] = Db.Str(r, "FullName");
                    mine[bed] = Db.Int(r, "StudentId") == _studentId;
                }
                else
                {
                    unplaced.Add(r);
                }
            }

            foreach (DataRow r in unplaced)
            {
                for (int i = 1; i <= capacity; i++)
                {
                    if (names[i] == null)
                    {
                        names[i] = Db.Str(r, "FullName");
                        mine[i] = Db.Int(r, "StudentId") == _studentId;
                        break;
                    }
                }
            }

            List<BedInfo> beds = new List<BedInfo>();
            int occupied = 0;
            for (int i = 1; i <= capacity; i++)
            {
                BedInfo b = new BedInfo();
                b.BedNo = i;
                b.IsMine = mine[i];
                if (names[i] != null)
                {
                    occupied++;
                    b.Who = names[i];
                    b.StatusText = "Occupied";
                    b.Css = mine[i] ? "bed you" : "bed";
                }
                else
                {
                    b.Who = "Available";
                    b.StatusText = "Empty";
                    b.Css = "bed empty";
                }
                beds.Add(b);
            }

            OccupiedCount = occupied;
            AvailableCount = Math.Max(0, capacity - occupied);
            rptBeds.DataSource = beds;
            rptBeds.DataBind();

            // Roommates (khud ko chhodkar)
            List<MateInfo> mates = new List<MateInfo>();
            foreach (DataRow r in occupants.Rows)
            {
                if (Db.Int(r, "StudentId") == _studentId) continue;

                MateInfo m = new MateInfo();
                m.Name = Db.Str(r, "FullName");
                m.Initials = Ui.Initials(m.Name);
                string course = Db.Str(r, "Course");
                string sem = r["Semester"] == DBNull.Value ? "" : "Sem " + Db.Str(r, "Semester");
                m.Detail = (course + (course.Length > 0 && sem.Length > 0 ? " \u2022 " : "") + sem).Trim();
                mates.Add(m);
            }
            rptMates.DataSource = mates;
            rptMates.DataBind();
            pnlNoMates.Visible = mates.Count == 0;

            pnlEmptyBeds.Visible = AvailableCount > 0;
            EmptyBedsText = AvailableCount == 1 ? "1 bed is empty" : AvailableCount + " beds are empty";

            pnlRoom.Visible = true;
            pnlNoRoom.Visible = false;
        }

        private void LoadRequests()
        {
            if (_studentId == 0) return;

            DataTable dt = Db.Table(
                @"SELECT q.RequestId, q.Reason, q.Status, q.CreatedAt,
                         CASE WHEN r.RoomId IS NULL THEN 'Any available room'
                              ELSE r.Block + ' - ' + r.RoomNumber END AS RoomText
                  FROM dbo.RoomChangeRequests q
                  LEFT JOIN dbo.Rooms r ON r.RoomId = q.RequestedRoomId
                  WHERE q.StudentId = @S
                  ORDER BY q.CreatedAt DESC, q.RequestId DESC", Db.P("@S", _studentId));

            rptRequests.DataSource = dt;
            rptRequests.DataBind();
            pnlRequests.Visible = dt.Rows.Count > 0;
        }

        protected string RequestCss(string status)
        {
            if (status == "Approved") return "resolved";
            if (status == "Rejected") return "pending";
            return "progress";
        }

        protected void lnkRequest_Click(object sender, EventArgs e)
        {
            // Khaali bed wale rooms ki list
            DataTable rooms = Db.Table(
                @"SELECT r.RoomId, r.Block, r.RoomNumber, r.Capacity - COUNT(s.StudentId) AS FreeBeds
                  FROM dbo.Rooms r
                  LEFT JOIN dbo.Students s ON s.RoomId = r.RoomId
                  WHERE r.UnderMaintenance = 0 AND r.RoomId <> @Cur
                  GROUP BY r.RoomId, r.Block, r.RoomNumber, r.Capacity
                  HAVING r.Capacity - COUNT(s.StudentId) > 0
                  ORDER BY r.Block, r.RoomNumber", Db.P("@Cur", _roomId));

            ddlRequestedRoom.Items.Clear();
            ddlRequestedRoom.Items.Add(new ListItem("Any available room", "0"));
            foreach (DataRow r in rooms.Rows)
            {
                string text = Db.Str(r, "Block") + " - " + Db.Str(r, "RoomNumber") + " (" + Db.Str(r, "FreeBeds") + " free)";
                ddlRequestedRoom.Items.Add(new ListItem(text, Db.Str(r, "RoomId")));
            }

            txtReason.Text = "";
            pnlRequest.Visible = true;
        }

        protected void btnCancelRequest_Click(object sender, EventArgs e)
        {
            pnlRequest.Visible = false;
        }

        protected void btnSubmitRequest_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                pnlRequest.Visible = true;
                return;
            }

            string reason = txtReason.Text.Trim();
            if (reason.Length > 500)
            {
                ShowMessage("Reason can be at most 500 characters.", false);
                pnlRequest.Visible = true;
                return;
            }

            try
            {
                int pending = Db.ScalarInt(
                    "SELECT COUNT(*) FROM dbo.RoomChangeRequests WHERE StudentId = @S AND Status = 'Pending'",
                    Db.P("@S", _studentId));
                if (pending > 0)
                {
                    ShowMessage("You already have a pending room change request.", false);
                    pnlRequest.Visible = false;
                    return;
                }

                int requestedRoom = 0;
                int.TryParse(ddlRequestedRoom.SelectedValue, out requestedRoom);

                Db.Execute(
                    @"INSERT INTO dbo.RoomChangeRequests (StudentId, RequestedRoomId, Reason)
                      VALUES (@S, @R, @Reason)",
                    Db.P("@S", _studentId),
                    Db.P("@R", requestedRoom == 0 ? null : (object)requestedRoom),
                    Db.P("@Reason", reason));

                Response.Redirect("~/Student/MyRoom.aspx?requested=1", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not submit request: " + ex.Message, false);
                pnlRequest.Visible = true;
            }
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.CssClass = success ? "msg success" : "msg error";
            lblMessage.Text = text;
        }
    }
}
