<%@ Page Title="Complaints" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="MyComplaints.aspx.cs" Inherits="HostelHub.Student.MyComplaints" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <h1 class="page-title">My Complaints</h1>
            <p class="page-sub">Track and manage your hostel maintenance requests.</p>
        </div>
        <div class="page-actions"><a class="btn-sm-hh dark" href="#newComplaint"><i class="bi bi-plus-lg"></i> New Complaint</a></div>
    </div>

    <asp:Label ID="lblMessage" runat="server" EnableViewState="false"></asp:Label>

    <div class="row g-3 mb-3">
        <div class="col-md-4"><div class="stat-card"><div class="stat-top">
            <div><div class="label">Total</div><div class="value"><%: TotalCount %></div></div>
            <div class="stat-icon grey"><i class="bi bi-folder"></i></div></div></div></div>
        <div class="col-md-4"><div class="stat-card"><div class="stat-top">
            <div><div class="label" style="color:#B45309">Pending</div><div class="value"><%: PendingCount %></div></div>
            <div class="stat-icon amber"><i class="bi bi-hourglass-split"></i></div></div></div></div>
        <div class="col-md-4"><div class="stat-card"><div class="stat-top">
            <div><div class="label" style="color:#15803D">Resolved</div><div class="value"><%: ResolvedCount %></div></div>
            <div class="stat-icon green"><i class="bi bi-check-circle"></i></div></div></div></div>
    </div>

    <div class="panel form-accent mb-3" id="newComplaint">
        <h5 class="fw-bold">Submit New Complaint</h5>
        <hr />
        <asp:ValidationSummary ID="vsComplaint" runat="server" ValidationGroup="complaint" CssClass="val-summary"
            HeaderText="Please fix the following:" DisplayMode="BulletList" />
        <div class="row g-3">
            <div class="col-md-6 fgrp">
                <label>Category</label>
                <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-control-hh">
                    <asp:ListItem>Electrical</asp:ListItem>
                    <asp:ListItem>Plumbing</asp:ListItem>
                    <asp:ListItem>Carpentry</asp:ListItem>
                    <asp:ListItem>Cleaning</asp:ListItem>
                    <asp:ListItem>Internet</asp:ListItem>
                    <asp:ListItem>Other</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="col-md-6 fgrp">
                <label>Date</label>
                <input type="text" class="form-control-hh" readonly="readonly" value="<%: DateTime.Now.ToString("dd MMM yyyy") %>" />
            </div>
            <div class="col-12 fgrp">
                <label>Subject</label>
                <asp:TextBox ID="txtSubject" runat="server" CssClass="form-control-hh" MaxLength="150" placeholder="Brief summary of the issue"></asp:TextBox>
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtSubject" ValidationGroup="complaint"
                    Display="Dynamic" CssClass="field-error" Text="Required" ErrorMessage="Subject is required." />
            </div>
            <div class="col-12 fgrp">
                <label>Description</label>
                <asp:TextBox ID="txtDescription" runat="server" TextMode="MultiLine" Rows="4" CssClass="form-control-hh" placeholder="Provide details about the problem, exact location, etc."></asp:TextBox>
                <asp:CustomValidator ID="cvDescription" runat="server" ControlToValidate="txtDescription" ValidationGroup="complaint"
                    Display="Dynamic" CssClass="field-error" EnableClientScript="false"
                    OnServerValidate="cvDescription_ServerValidate"
                    Text="Too long" ErrorMessage="Description can be at most 1000 characters." />
            </div>
        </div>
        <div class="text-end">
            <asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn-sm-hh" CausesValidation="false" OnClick="btnCancel_Click" />
            <asp:Button ID="btnSubmit" runat="server" Text="Submit Request" CssClass="btn-sm-hh blue" ValidationGroup="complaint" OnClick="btnSubmit_Click" />
        </div>
    </div>

    <div class="table-card">
        <div class="panel-head" style="padding:16px">
            <h5>Recent Complaints</h5>
            <asp:DropDownList ID="ddlFilter" runat="server" CssClass="form-control-hh" Style="width:160px" AutoPostBack="true" CausesValidation="false" OnSelectedIndexChanged="ddlFilter_SelectedIndexChanged">
                <asp:ListItem Value="">All Statuses</asp:ListItem>
                <asp:ListItem Value="Pending">Pending</asp:ListItem>
                <asp:ListItem Value="In Progress">In Progress</asp:ListItem>
                <asp:ListItem Value="Resolved">Resolved</asp:ListItem>
            </asp:DropDownList>
        </div>
        <table class="hh-table">
            <thead><tr><th>ID</th><th>Issue</th><th>Category</th><th>Date</th><th>Status</th></tr></thead>
            <tbody>
                <asp:Repeater ID="rptComplaints" runat="server">
                    <ItemTemplate>
                        <tr>
                            <td><code>#C-<%#: Eval("ComplaintId") %></code></td>
                            <td>
                                <%#: Eval("Subject") %>
                                <%# RemarkHtml(Convert.ToString(Eval("AdminRemarks"))) %>
                            </td>
                            <td><%#: Eval("Category") %></td>
                            <td><%#: Convert.ToDateTime(Eval("CreatedAt")).ToString("MMM dd, yyyy") %></td>
                            <td><span class='status <%# HostelHub.Helpers.Ui.ComplaintStatusCss(Convert.ToString(Eval("Status"))) %>'><%#: Eval("Status") %></span></td>
                        </tr>
                    </ItemTemplate>
                </asp:Repeater>
                <tr id="trNone" runat="server" visible="false">
                    <td colspan="5" class="text-center text-muted py-4">No complaints found.</td>
                </tr>
            </tbody>
        </table>
    </div>

</asp:Content>
