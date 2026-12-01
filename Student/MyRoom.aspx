<%@ Page Title="My Room" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="MyRoom.aspx.cs" Inherits="HostelHub.Student.MyRoom" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <div class="crumb">Dashboard &rsaquo; <b>My Room</b></div>

    <asp:Label ID="lblMessage" runat="server" EnableViewState="false"></asp:Label>

    <asp:Panel ID="pnlNoRoom" runat="server" CssClass="panel mb-3" Visible="false">
        <h5 class="fw-bold">No room assigned yet</h5>
        <p class="page-sub" style="margin:6px 0 0">You have not been allotted a room. Please contact the hostel office, or send a room request below.</p>
        <div style="margin-top:12px">
            <asp:LinkButton ID="lnkRequestNoRoom" runat="server" CssClass="btn-sm-hh dark" CausesValidation="false" OnClick="lnkRequest_Click"><i class="bi bi-arrow-left-right"></i> Request a Room</asp:LinkButton>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlRoom" runat="server" Visible="false">

        <div class="panel mb-3">
            <div class="room-hero">
                <div>
                    <h2>Room <%: RoomLabel %> <span class="cat mess" style="font-size:12px"><%: SeaterText %></span></h2>
                    <div class="page-sub" style="margin:6px 0 0"><i class="bi bi-geo-alt"></i> <%: LocationText %></div>
                </div>
                <div class="occ-box">
                    <div><b><%: OccupiedCount %></b>Occupied</div>
                    <div class="blue"><b><%: AvailableCount %></b>Available</div>
                </div>
            </div>
        </div>

        <div class="row g-3 mb-3">
            <div class="col-lg-8">
                <div class="panel h-100">
                    <div class="panel-head"><h5><i class="bi bi-diagram-3"></i> Room Layout</h5>
                        <asp:LinkButton ID="lnkRequest" runat="server" CausesValidation="false" OnClick="lnkRequest_Click">Request Change</asp:LinkButton>
                    </div>
                    <hr />
                    <div class="bed-grid">
                        <asp:Repeater ID="rptBeds" runat="server">
                            <ItemTemplate>
                                <div class='<%# Eval("Css") %>'>
                                    <%# Convert.ToBoolean(Eval("IsMine")) ? "<span class=\"you-tag\"><i class=\"bi bi-person\"></i> You</span>" : "" %>
                                    <span class="no">Bed <%#: Eval("BedNo") %></span><i class="bi bi-hospital"></i>
                                    <div class="who"><%#: Eval("Who") %></div><span class="st"><%#: Eval("StatusText") %></span>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>
                </div>
            </div>
            <div class="col-lg-4">
                <div class="panel h-100">
                    <div class="panel-head"><h5><i class="bi bi-people"></i> Roommates</h5></div>
                    <hr />
                    <asp:Repeater ID="rptMates" runat="server">
                        <ItemTemplate>
                            <div class="mate"><div class="ph"><%#: Eval("Initials") %></div><div class="flex-grow-1"><div class="nm"><%#: Eval("Name") %></div><div class="sb"><%#: Eval("Detail") %></div></div><i class="bi bi-chat-left-text"></i></div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Panel ID="pnlNoMates" runat="server" Visible="false">
                        <div class="mate-empty"><i class="bi bi-person-plus" style="font-size:22px"></i><div><b>No roommates yet</b><div style="font-size:12px">You are the only one in this room</div></div></div>
                    </asp:Panel>
                    <asp:Panel ID="pnlEmptyBeds" runat="server" Visible="false">
                        <div class="mate-empty"><i class="bi bi-person-plus" style="font-size:22px"></i><div><b><%: EmptyBedsText %></b><div style="font-size:12px">Awaiting assignment</div></div></div>
                    </asp:Panel>
                </div>
            </div>
        </div>

    </asp:Panel>

    <asp:Panel ID="pnlRequest" runat="server" CssClass="panel form-accent mb-3" Visible="false">
        <h5 class="fw-bold">Room Change Request</h5>
        <hr />
        <div class="row g-3">
            <div class="col-md-6 fgrp">
                <label>Preferred Room</label>
                <asp:DropDownList ID="ddlRequestedRoom" runat="server" CssClass="form-control-hh"></asp:DropDownList>
            </div>
            <div class="col-12 fgrp">
                <label>Reason</label>
                <asp:TextBox ID="txtReason" runat="server" TextMode="MultiLine" Rows="3" CssClass="form-control-hh" placeholder="Why do you want to change your room?"></asp:TextBox>
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtReason" ValidationGroup="roomreq"
                    Display="Dynamic" CssClass="field-error" Text="Required" ErrorMessage="Please enter a reason." />
            </div>
        </div>
        <div class="text-end">
            <asp:Button ID="btnCancelRequest" runat="server" Text="Cancel" CssClass="btn-sm-hh" CausesValidation="false" OnClick="btnCancelRequest_Click" />
            <asp:Button ID="btnSubmitRequest" runat="server" Text="Submit Request" CssClass="btn-sm-hh blue" ValidationGroup="roomreq" OnClick="btnSubmitRequest_Click" />
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlRequests" runat="server" CssClass="table-card mb-3" Visible="false">
        <div class="panel-head" style="padding:16px"><h5>My Room Requests</h5></div>
        <table class="hh-table">
            <thead><tr><th>Date</th><th>Requested Room</th><th>Reason</th><th>Status</th></tr></thead>
            <tbody>
                <asp:Repeater ID="rptRequests" runat="server">
                    <ItemTemplate>
                        <tr>
                            <td><%#: Convert.ToDateTime(Eval("CreatedAt")).ToString("dd MMM yyyy") %></td>
                            <td><%#: Eval("RoomText") %></td>
                            <td><%#: Eval("Reason") %></td>
                            <td><span class='status <%# RequestCss(Convert.ToString(Eval("Status"))) %>'><%#: Eval("Status") %></span></td>
                        </tr>
                    </ItemTemplate>
                </asp:Repeater>
            </tbody>
        </table>
    </asp:Panel>

    <div class="row g-3">
        <div class="col-lg-6">
            <div class="panel h-100">
                <div class="panel-head"><h5><i class="bi bi-archive"></i> Room Facilities</h5></div>
                <hr />
                <div class="fac-grid">
                    <div class="fac"><i class="bi bi-wifi"></i>High-Speed Wi-Fi</div>
                    <div class="fac"><i class="bi bi-fan"></i>Ceiling Fan</div>
                    <div class="fac"><i class="bi bi-table"></i>Study Tables</div>
                    <div class="fac"><i class="bi bi-door-closed"></i>Wardrobes</div>
                    <div class="fac"><i class="bi bi-plug"></i>Power Backup</div>
                    <div class="fac off"><i class="bi bi-snow"></i>AC (Not included)</div>
                </div>
            </div>
        </div>
        <div class="col-lg-6">
            <div class="panel h-100">
                <div class="panel-head"><h5><i class="bi bi-hammer"></i> Room Rules</h5><i class="bi bi-download"></i></div>
                <hr />
                <ul class="rules">
                    <li><i class="bi bi-check-circle"></i>Keep the room clean and maintain personal hygiene at all times.</li>
                    <li><i class="bi bi-volume-mute"></i>Maintain silence after 10:00 PM; respect roommates' study and sleep time.</li>
                    <li><i class="bi bi-lightning-charge"></i>High-wattage electrical appliances (heaters, hot plates) are strictly prohibited.</li>
                    <li><i class="bi bi-slash-circle"></i>Consumption of alcohol, smoking, or any illegal substances is strictly banned.</li>
                    <li><i class="bi bi-lock"></i>Always lock the door when leaving. Management is not responsible for lost valuables.</li>
                </ul>
            </div>
        </div>
    </div>

</asp:Content>
