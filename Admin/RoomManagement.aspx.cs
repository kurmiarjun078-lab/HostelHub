using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Admin
{
    public partial class RoomManagement : Page
    {
        private const int PageSize = 5;

        // Room + kitne beds occupied (students se count) + status
        private const string RoomsQuery =
            @"SELECT r.RoomId AS Id, r.RoomNumber, r.Block, r.[Floor] AS [Floor], r.Capacity,
                     COUNT(s.StudentId) AS Occupied,
                     CASE WHEN COUNT(s.StudentId) = 0 THEN 'Empty'
                          WHEN COUNT(s.StudentId) >= r.Capacity THEN 'Full'
                          ELSE 'Available' END AS Status
              FROM dbo.Rooms r
              LEFT JOIN dbo.Students s ON s.RoomId = r.RoomId
              GROUP BY r.RoomId, r.RoomNumber, r.Block, r.[Floor], r.Capacity";

        private int CurrentPage
        {
            get { return ViewState["RoomPage"] == null ? 0 : (int)ViewState["RoomPage"]; }
            set { ViewState["RoomPage"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindRooms();
                BindRequests();
            }
        }

        private static string LikePattern(string search)
        {
            string s = search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
            return "%" + s + "%";
        }

        private void BindRooms()
        {
            try
            {
                DataRow st = Db.Row(
                    @"SELECT (SELECT COUNT(*) FROM dbo.Rooms) AS TotalRooms,
                             (SELECT COUNT(*) FROM dbo.Students WHERE RoomId IS NOT NULL) AS OccupiedBeds,
                             (SELECT ISNULL(SUM(Capacity), 0) FROM dbo.Rooms) AS TotalBeds");
                int occupiedBeds = Db.Int(st, "OccupiedBeds");
                lblTotalRooms.Text = Db.Int(st, "TotalRooms").ToString();
                lblOccupiedBeds.Text = occupiedBeds.ToString();
                lblAvailableBeds.Text = Math.Max(0, Db.Int(st, "TotalBeds") - occupiedBeds).ToString();

                string search = (txtSearch.Text ?? "").Trim();
                string block = ddlBlockFilter.SelectedValue;
                string status = ddlStatusFilter.SelectedValue;

                string filter = @" WHERE (@Search = '' OR x.RoomNumber LIKE @Like OR x.Block LIKE @Like)
                                     AND (@Block = '' OR x.Block = @Block)
                                     AND (@Status = '' OR x.Status = @Status) ";

                int filtered = Db.ScalarInt("SELECT COUNT(*) FROM (" + RoomsQuery + ") x" + filter,
                    Db.P("@Search", search), Db.P("@Like", LikePattern(search)),
                    Db.P("@Block", block), Db.P("@Status", status));

                int totalPages = Math.Max(1, (int)Math.Ceiling(filtered / (double)PageSize));
                if (CurrentPage >= totalPages) CurrentPage = totalPages - 1;
                if (CurrentPage < 0) CurrentPage = 0;

                DataTable page = Db.Table(
                    "SELECT x.* FROM (" + RoomsQuery + ") x" + filter +
                    @" ORDER BY x.Block, x.RoomNumber
                       OFFSET @Off ROWS FETCH NEXT @Size ROWS ONLY",
                    Db.P("@Search", search), Db.P("@Like", LikePattern(search)),
                    Db.P("@Block", block), Db.P("@Status", status),
                    Db.P("@Off", CurrentPage * PageSize), Db.P("@Size", PageSize));

                rptRooms.DataSource = page;
                rptRooms.DataBind();
                trNoRooms.Visible = page.Rows.Count == 0;

                lblPageInfo.Text = "Page " + (CurrentPage + 1) + " of " + totalPages;
                btnPrevious.Enabled = CurrentPage > 0;
                btnNext.Enabled = CurrentPage < totalPages - 1;
            }
            catch (Exception ex)
            {
                ShowError("Could not load rooms: " + ex.Message);
            }
        }

        private void BindRequests()
        {
            try
            {
                DataTable dt = Db.Table(
                    @"SELECT q.RequestId, q.StudentId, u.FullName, q.Reason, q.CreatedAt,
                             ISNULL(cur.Block, '') AS CurBlock, ISNULL(cur.RoomNumber, '') AS CurRoom,
                             ISNULL(req.Block, '') AS ReqBlock, ISNULL(req.RoomNumber, '') AS ReqRoom
                      FROM dbo.RoomChangeRequests q
                      INNER JOIN dbo.Students s ON s.StudentId = q.StudentId
                      INNER JOIN dbo.Users u ON u.UserId = s.UserId
                      LEFT JOIN dbo.Rooms cur ON cur.RoomId = s.RoomId
                      LEFT JOIN dbo.Rooms req ON req.RoomId = q.RequestedRoomId
                      WHERE q.Status = 'Pending'
                      ORDER BY q.CreatedAt, q.RequestId");
                rptRequests.DataSource = dt;
                rptRequests.DataBind();
                pnlRequests.Visible = dt.Rows.Count > 0;
            }
            catch (Exception ex)
            {
                ShowError("Could not load room requests: " + ex.Message);
            }
        }

        protected string GetStatusCss(string status)
        {
            switch (status)
            {
                case "Full":
                    return "status-full";
                case "Empty":
                    return "status-empty";
                case "Partial":
                    return "status-partial";
                default:
                    return "status-available";
            }
        }

        protected void btnAddRoom_Click(object sender, EventArgs e)
        {
            ClearForm();
            lblFormTitle.Text = "Add Room";
            btnSaveRoom.Text = "Save Room";
            SetFormReadOnly(false);
            pnlRoomForm.Visible = true;
            lblMessage.CssClass = "text-success";
            lblMessage.Text = "";
        }

        protected void btnSaveRoom_Click(object sender, EventArgs e)
        {
            string roomNumber = txtRoomNumber.Text.Trim();
            string block = ddlBlock.SelectedValue;

            int floor;
            int capacity;
            int id;

            if (string.IsNullOrWhiteSpace(roomNumber) || roomNumber.Length > 20)
            {
                ShowError("Please enter a room number (up to 20 characters).");
                return;
            }

            if (!int.TryParse(txtFloor.Text, out floor) || floor < 0)
            {
                ShowError("Please enter a valid floor number.");
                return;
            }

            if (!int.TryParse(txtCapacity.Text, out capacity) || capacity < 1 || capacity > 10)
            {
                ShowError("Capacity must be between 1 and 10 beds.");
                return;
            }

            int.TryParse(hfRoomId.Value, out id);

            try
            {
                int duplicate = Db.ScalarInt(
                    "SELECT COUNT(*) FROM dbo.Rooms WHERE Block = @B AND RoomNumber = @R AND RoomId <> @Id",
                    Db.P("@B", block), Db.P("@R", roomNumber), Db.P("@Id", id));
                if (duplicate > 0)
                {
                    ShowError("This room already exists in " + block + ".");
                    return;
                }

                if (id == 0)
                {
                    Db.Execute(
                        "INSERT INTO dbo.Rooms (Block, RoomNumber, [Floor], Capacity) VALUES (@B, @R, @F, @C)",
                        Db.P("@B", block), Db.P("@R", roomNumber), Db.P("@F", floor), Db.P("@C", capacity));
                    ShowSuccess("Room added successfully.");
                }
                else
                {
                    int occupied = Db.ScalarInt("SELECT COUNT(*) FROM dbo.Students WHERE RoomId = @Id", Db.P("@Id", id));
                    if (capacity < occupied)
                    {
                        ShowError("Capacity cannot be less than the " + occupied + " students already in this room.");
                        return;
                    }

                    int rows = Db.Execute(
                        "UPDATE dbo.Rooms SET Block = @B, RoomNumber = @R, [Floor] = @F, Capacity = @C WHERE RoomId = @Id",
                        Db.P("@B", block), Db.P("@R", roomNumber), Db.P("@F", floor),
                        Db.P("@C", capacity), Db.P("@Id", id));
                    if (rows == 0)
                    {
                        ShowError("Room record was not found.");
                        BindRooms();
                        return;
                    }

                    // Students ke Block/RoomNumber text columns bhi sync rakho
                    Db.Execute("UPDATE dbo.Students SET Block = @B, RoomNumber = @R WHERE RoomId = @Id",
                        Db.P("@B", block), Db.P("@R", roomNumber), Db.P("@Id", id));

                    ShowSuccess("Room updated successfully.");
                }
            }
            catch (Exception ex)
            {
                ShowError("Could not save room: " + ex.Message);
                return;
            }

            HideForm();
            CurrentPage = 0;
            BindRooms();
        }

        protected void btnCancelRoom_Click(object sender, EventArgs e)
        {
            HideForm();
            lblMessage.Text = "";
            BindRooms();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            CurrentPage = 0;
            BindRooms();
        }

        protected void btnPrevious_Click(object sender, EventArgs e)
        {
            if (CurrentPage > 0) CurrentPage--;
            BindRooms();
        }

        protected void btnNext_Click(object sender, EventArgs e)
        {
            CurrentPage++;
            BindRooms();
        }

        protected void rptRooms_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id))
                return;

            try
            {
                if (e.CommandName == "DeleteRoom")
                {
                    int occupied = Db.ScalarInt("SELECT COUNT(*) FROM dbo.Students WHERE RoomId = @Id", Db.P("@Id", id));
                    if (occupied > 0)
                    {
                        ShowError("This room has " + occupied + " student(s). Move them to another room first.");
                        pnlRoomForm.Visible = false;
                        return;
                    }

                    Db.Execute("DELETE FROM dbo.RoomChangeRequests WHERE RequestedRoomId = @Id", Db.P("@Id", id));
                    Db.Execute("DELETE FROM dbo.Rooms WHERE RoomId = @Id", Db.P("@Id", id));

                    ShowSuccess("Room deleted successfully.");
                    BindRooms();
                    BindRequests();
                    return;
                }

                DataRow room = Db.Row(
                    "SELECT * FROM (" + RoomsQuery + ") x WHERE x.Id = @Id", Db.P("@Id", id));
                if (room == null)
                {
                    ShowError("Room record was not found.");
                    BindRooms();
                    return;
                }

                if (e.CommandName == "EditRoom")
                {
                    LoadRoomIntoForm(room);
                    lblFormTitle.Text = "Edit Room";
                    btnSaveRoom.Text = "Update Room";
                    SetFormReadOnly(false);
                    pnlRoomForm.Visible = true;
                    lblMessage.Text = "";
                }
                else if (e.CommandName == "ViewRoom")
                {
                    LoadRoomIntoForm(room);
                    lblFormTitle.Text = "Room Details";
                    SetFormReadOnly(true);
                    pnlRoomForm.Visible = true;
                    lblMessage.Text = "";
                }
            }
            catch (Exception ex)
            {
                ShowError("Action failed: " + ex.Message);
            }
        }

        protected void rptRequests_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int requestId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out requestId))
                return;

            try
            {
                if (e.CommandName == "RejectRequest")
                {
                    Db.Execute(
                        "UPDATE dbo.RoomChangeRequests SET Status = 'Rejected', ReviewedAt = SYSDATETIME() WHERE RequestId = @Id AND Status = 'Pending'",
                        Db.P("@Id", requestId));
                    ShowSuccess("Request rejected.");
                }
                else if (e.CommandName == "ApproveRequest")
                {
                    string error = ApproveRequest(requestId);
                    if (error != null)
                    {
                        ShowError(error);
                        BindRequests();
                        return;
                    }
                    ShowSuccess("Request approved and the student has been moved.");
                }

                BindRooms();
                BindRequests();
            }
            catch (Exception ex)
            {
                ShowError("Action failed: " + ex.Message);
            }
        }

        // Return: null = success, warna error message
        private string ApproveRequest(int requestId)
        {
            using (SqlConnection con = Db.GetConnection())
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction())
                {
                    int studentId;
                    object requestedRoom;
                    int currentRoom;

                    using (SqlCommand cmd = Db.Cmd(con, tx,
                        @"SELECT q.StudentId, q.RequestedRoomId, ISNULL(s.RoomId, 0) AS CurRoom
                          FROM dbo.RoomChangeRequests q
                          INNER JOIN dbo.Students s ON s.StudentId = q.StudentId
                          WHERE q.RequestId = @Id AND q.Status = 'Pending'", Db.P("@Id", requestId)))
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return "This request is no longer pending.";
                        studentId = Convert.ToInt32(rd["StudentId"]);
                        requestedRoom = rd["RequestedRoomId"];
                        currentRoom = Convert.ToInt32(rd["CurRoom"]);
                    }

                    string block = null;
                    string roomNo = null;

                    string sql = requestedRoom == DBNull.Value
                        ? @"SELECT TOP 1 r.Block, r.RoomNumber
                            FROM dbo.Rooms r LEFT JOIN dbo.Students s ON s.RoomId = r.RoomId
                            WHERE r.UnderMaintenance = 0 AND r.RoomId <> @Cur
                            GROUP BY r.RoomId, r.Block, r.RoomNumber, r.Capacity
                            HAVING COUNT(s.StudentId) < r.Capacity
                            ORDER BY r.Block, r.RoomNumber"
                        : "SELECT Block, RoomNumber FROM dbo.Rooms WHERE RoomId = @Req";

                    using (SqlCommand cmd = Db.Cmd(con, tx, sql,
                        Db.P("@Cur", currentRoom),
                        Db.P("@Req", requestedRoom == DBNull.Value ? 0 : Convert.ToInt32(requestedRoom))))
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            block = Convert.ToString(rd["Block"]);
                            roomNo = Convert.ToString(rd["RoomNumber"]);
                        }
                    }

                    if (block == null) return "No suitable room with a free bed was found.";

                    string error = StudentData.AssignRoom(con, tx, studentId, block, roomNo);
                    if (error != null) return error;

                    using (SqlCommand cmd = Db.Cmd(con, tx,
                        "UPDATE dbo.RoomChangeRequests SET Status = 'Approved', ReviewedAt = SYSDATETIME() WHERE RequestId = @Id",
                        Db.P("@Id", requestId)))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return null;
                }
            }
        }

        private void LoadRoomIntoForm(DataRow room)
        {
            hfRoomId.Value = Db.Str(room, "Id");
            txtRoomNumber.Text = Db.Str(room, "RoomNumber");

            string block = Db.Str(room, "Block");
            ddlBlock.ClearSelection();
            ListItem item = ddlBlock.Items.FindByValue(block);
            if (item == null)
            {
                item = new ListItem(block, block);
                ddlBlock.Items.Add(item);
            }
            item.Selected = true;

            txtFloor.Text = Db.Str(room, "Floor");
            txtCapacity.Text = Db.Str(room, "Capacity");
            txtOccupied.Text = Db.Str(room, "Occupied");
        }

        private void ClearForm()
        {
            hfRoomId.Value = "";
            txtRoomNumber.Text = "";
            ddlBlock.SelectedIndex = 0;
            txtFloor.Text = "1";
            txtCapacity.Text = "4";
            txtOccupied.Text = "0";
        }

        private void SetFormReadOnly(bool readOnly)
        {
            txtRoomNumber.ReadOnly = readOnly;
            ddlBlock.Enabled = !readOnly;
            txtFloor.ReadOnly = readOnly;
            txtCapacity.ReadOnly = readOnly;
            txtOccupied.ReadOnly = true;   // students se automatic count hota hai
            btnSaveRoom.Visible = !readOnly;
        }

        private void HideForm()
        {
            pnlRoomForm.Visible = false;
            SetFormReadOnly(false);
            ClearForm();
        }

        private void ShowError(string message)
        {
            lblMessage.CssClass = "text-danger";
            lblMessage.Text = message;
        }

        private void ShowSuccess(string message)
        {
            lblMessage.CssClass = "text-success";
            lblMessage.Text = message;
        }
    }
}
