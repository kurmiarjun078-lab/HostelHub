<%@ Page Title="Dashboard" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="HostelHub.Student.Dashboard" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Label ID="lblError" runat="server" EnableViewState="false"></asp:Label>

    <div class="page-head">
        <div>
            <h1 class="page-title"><%: Greeting %>, <%: FirstName %></h1>
            <p class="page-sub">Here is what's happening in HostelHub today.</p>
        </div>
        <div class="page-actions">
            <a class="btn-sm-hh" href="~/Student/MyComplaints.aspx" runat="server"><i class="bi bi-exclamation-circle"></i> Submit Complaint</a>
            <a class="btn-sm-hh" href="~/Student/MessMenu.aspx" runat="server"><i class="bi bi-cup-hot"></i> View Menu</a>
        </div>
    </div>

    <div class="row g-3 mb-3">
        <div class="col-md-3"><div class="stat-card">
            <div class="stat-top"><div><div class="label">My Room</div><div class="value"><%: RoomText %></div></div>
                <div class="stat-icon blue"><i class="bi bi-door-open"></i></div></div>
            <div style="font-size:12px;font-weight:600;color:var(--hh-primary);margin-top:4px"><i class="bi bi-building"></i> <%: BlockText %></div>
        </div></div>
        <div class="col-md-3"><div class="stat-card">
            <div class="stat-top"><div><div class="label">Complaints</div><div class="value"><%: TotalComplaints %> <small>Total</small></div></div>
                <div class="stat-icon red"><i class="bi bi-clipboard-x"></i></div></div>
            <div style="font-size:12px;font-weight:600;color:#B91C1C;margin-top:4px"><i class="bi bi-dash-circle"></i> <%: PendingComplaints %> Pending</div>
        </div></div>
        <div class="col-md-3"><div class="stat-card">
            <div class="stat-top"><div><div class="label">Current Fees</div><div class="value"><%: FeesText %></div></div>
                <div class="stat-icon blue"><i class="bi bi-cash-stack"></i></div></div>
            <div style="font-size:12px;color:var(--hh-muted);margin-top:4px"><i class="bi bi-calendar"></i> <%: DueText %></div>
        </div></div>
        <div class="col-md-3"><div class="stat-card">
            <div class="stat-top"><div><div class="label">Attendance</div><div class="value"><%: AttendanceText %>%</div></div>
                <div class="stat-icon grey"><i class="bi bi-card-checklist"></i></div></div>
            <div class="bar"><div class="bar-fill" style="width:<%: AttendanceWidth %>%"></div></div>
            <div style="font-size:12px;font-weight:600;margin-top:6px"><%: AttendanceUpdated %></div>
        </div></div>
    </div>

    <div class="row g-3 mb-3">
        <div class="col-lg-8">
            <div class="panel h-100">
                <div class="panel-head"><h5>Room Overview</h5><a href="~/Student/MyRoom.aspx" runat="server">View Details</a></div>
                <hr />
                <div class="row g-3 align-items-center">
                    <div class="col-md-6">
                        <div class="info-grid" style="grid-template-columns:1fr 1fr">
                            <div class="info-item"><div class="k">Room Number</div><div class="v"><b><%: RoomText %></b></div></div>
                            <div class="info-item"><div class="k">Block &amp; Floor</div><div class="v"><%: FloorText %></div></div>
                            <div class="info-item" style="grid-column:1 / -1"><div class="k">Roommates</div><div class="v"><%: RoommatesText %></div></div>
                        </div>
                    </div>
                    <div class="col-md-6"><div class="room-photo"><span class="seat"><%: SeaterText %></span></div></div>
                </div>
            </div>
        </div>
        <div class="col-lg-4">
            <div class="panel h-100">
                <div class="panel-head"><h5><i class="bi bi-cup-hot text-primary"></i> Today's Mess</h5></div>
                <hr />
                <div class="<%: MealCss("Breakfast") %>"><small>Breakfast (7:30 AM - 9:30 AM)<%: NowText("Breakfast") %></small><b><%: BreakfastText %></b></div>
                <div class="<%: MealCss("Lunch") %>"><small>Lunch (12:30 PM - 2:30 PM)<%: NowText("Lunch") %></small><b><%: LunchText %></b></div>
                <div class="<%: MealCss("Dinner") %>"><small>Dinner (7:30 PM - 9:30 PM)<%: NowText("Dinner") %></small><b><%: DinnerText %></b></div>
            </div>
        </div>
    </div>

    <div class="row g-3">
        <div class="col-lg-8">
            <div class="table-card h-100">
                <div class="panel-head" style="padding:16px 16px 4px"><h5>Recent Complaints</h5><a href="~/Student/MyComplaints.aspx" runat="server">View All</a></div>
                <table class="hh-table">
                    <thead><tr><th>Complaint ID</th><th>Category</th><th>Date</th><th>Status</th></tr></thead>
                    <tbody>
                        <asp:Repeater ID="rptComplaints" runat="server">
                            <ItemTemplate>
                                <tr>
                                    <td><b>#C-<%#: Eval("ComplaintId") %></b></td>
                                    <td><%#: Eval("Category") %></td>
                                    <td><%#: Convert.ToDateTime(Eval("CreatedAt")).ToString("MMM dd, yyyy") %></td>
                                    <td><span class='status <%# HostelHub.Helpers.Ui.ComplaintStatusCss(Convert.ToString(Eval("Status"))) %>'><%#: Eval("Status") %></span></td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                        <tr id="trNoComplaints" runat="server" visible="false">
                            <td colspan="4" class="text-center text-muted py-4">No complaints submitted yet.</td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>
        <div class="col-lg-4">
            <div class="panel h-100">
                <div class="panel-head"><h5><i class="bi bi-megaphone text-primary"></i> Latest Notices</h5></div>
                <hr />
                <asp:Repeater ID="rptNotices" runat="server">
                    <ItemTemplate>
                        <div class="notice-mini">
                            <div class="top"><span class='tag <%# HostelHub.Helpers.Ui.NoticeTagCss(Convert.ToString(Eval("Category"))) %>'><%#: Eval("Category") %></span><span><%#: HostelHub.Helpers.Ui.TimeAgo(Convert.ToDateTime(Eval("PublishDate"))) %></span></div>
                            <h6><%#: Eval("Title") %></h6><p><%#: ShortText(Convert.ToString(Eval("Content")), 80) %></p>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
                <asp:Label ID="lblNoNotices" runat="server" Visible="false" CssClass="text-muted" Text="No notices right now."></asp:Label>
                <a class="btn-grey" href="~/Student/Notices.aspx" runat="server">View All Notices</a>
            </div>
        </div>
    </div>

</asp:Content>
