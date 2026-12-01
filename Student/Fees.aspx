<%@ Page Title="My Fees" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="Fees.aspx.cs" Inherits="HostelHub.Student.Fees" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="page-head"><div><h1 class="page-title">My Fees</h1><p class="page-sub">View your hostel fee records and payment status.</p></div></div>
    <asp:Label ID="lblMessage" runat="server" EnableViewState="false"></asp:Label>
    <div class="row g-3 mb-3">
        <div class="col-md-4"><div class="stat-card"><div class="stat-top"><div><div class="label">Total Fees</div><div class="value"><asp:Label ID="lblTotal" runat="server" Text="₹0" /></div></div><div class="stat-icon grey"><i class="bi bi-receipt"></i></div></div></div></div>
        <div class="col-md-4"><div class="stat-card"><div class="stat-top"><div><div class="label" style="color:#B45309">Amount Due</div><div class="value"><asp:Label ID="lblDue" runat="server" Text="₹0" /></div></div><div class="stat-icon amber"><i class="bi bi-hourglass-split"></i></div></div></div></div>
        <div class="col-md-4"><div class="stat-card"><div class="stat-top"><div><div class="label" style="color:#15803D">Amount Paid</div><div class="value"><asp:Label ID="lblPaid" runat="server" Text="₹0" /></div></div><div class="stat-icon green"><i class="bi bi-check-circle"></i></div></div></div></div>
    </div>
    <div class="table-card"><div class="panel-head" style="padding:16px"><h5>Fee History</h5></div>
        <div class="table-responsive"><table class="hh-table"><thead><tr><th>Description</th><th>Amount</th><th>Due Date</th><th>Paid On</th><th>Status</th></tr></thead><tbody>
            <asp:Repeater ID="rptFees" runat="server"><ItemTemplate><tr><td><%#: Eval("Description") %></td><td>₹<%#: Convert.ToDecimal(Eval("Amount")).ToString("N2") %></td><td><%# Eval("DueDate", "{0:dd MMM yyyy}") %></td><td><%# Eval("PaidOn", "{0:dd MMM yyyy}") %></td><td><span class='status <%# StatusCss(Convert.ToString(Eval("Status"))) %>'><%#: Eval("Status") %></span></td></tr></ItemTemplate></asp:Repeater>
            <tr id="trNone" runat="server" visible="false"><td colspan="5" class="text-center text-muted py-4">No fee records found.</td></tr>
        </tbody></table></div>
    </div>
</asp:Content>
