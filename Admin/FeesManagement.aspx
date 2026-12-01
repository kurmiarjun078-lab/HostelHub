<%@ Page Title="Fees Management" MasterPageFile="~/AdminLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="FeesManagement.aspx.cs" Inherits="HostelHub.Admin.FeesManagement" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <style>
        .fees-page { padding:20px; color:#344054; }
        .fees-head { display:flex; justify-content:space-between; align-items:center; gap:15px; margin-bottom:22px; }
        .fees-title { font-size:26px; font-weight:700; margin-bottom:6px; }
        .fees-sub { color:#667085; }
        .fees-stats { display:grid; grid-template-columns:repeat(3,minmax(0,1fr)); gap:15px; margin-bottom:20px; }
        .fees-stat { background:#fff; border:1px solid #eaecf0; border-radius:12px; padding:18px; }
        .fees-stat .label { color:#667085; font-size:13px; }
        .fees-stat .value { font-size:25px; font-weight:700; margin-top:5px; }
        .fees-card { background:#fff; border:1px solid #e4e7ec; border-radius:12px; padding:20px; margin-bottom:20px; }
        .fees-form-grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:15px; }
        .fees-form-grid label { display:block; font-weight:600; margin-bottom:6px; }
        .fees-actions { display:flex; gap:10px; margin-top:18px; flex-wrap:wrap; }
        .fees-table-wrap { overflow-x:auto; }
        .fees-table { width:100%; min-width:850px; border-collapse:collapse; }
        .fees-table th { background:#f8fafc; color:#475467; text-align:left; font-size:12px; padding:13px 12px; border-bottom:1px solid #e4e7ec; }
        .fees-table td { padding:13px 12px; border-bottom:1px solid #edf0f4; vertical-align:middle; }
        .fee-status { display:inline-block; padding:5px 9px; border-radius:20px; font-size:12px; }
        .fee-pending { background:#fffaeb; color:#b54708; }
        .fee-paid { background:#ecfdf3; color:#027a48; }
        .fee-overdue { background:#fef3f2; color:#b42318; }
        .fee-actions { display:flex; gap:5px; flex-wrap:wrap; }
        .fee-actions .btn { font-size:12px; padding:5px 8px; }
        @media(max-width:700px) { .fees-stats,.fees-form-grid { grid-template-columns:1fr; } .fees-page { padding:10px; } .fees-head { align-items:flex-start; flex-direction:column; } }
    </style>

    <div class="fees-page">
        <div class="fees-head">
            <div><h1 class="fees-title">Fees Management</h1><p class="fees-sub">Create fee records and track student payments.</p></div>
            <asp:Button ID="btnNewFee" runat="server" Text="+ Add Fee" CssClass="btn btn-primary" OnClick="btnNewFee_Click" />
        </div>
        <asp:Label ID="lblMessage" runat="server" EnableViewState="false" />

        <div class="fees-stats">
            <div class="fees-stat"><div class="label">Total Fees</div><div class="value"><asp:Label ID="lblTotal" runat="server" Text="0" /></div></div>
            <div class="fees-stat"><div class="label">Pending Amount</div><div class="value"><asp:Label ID="lblPendingAmount" runat="server" Text="₹0" /></div></div>
            <div class="fees-stat"><div class="label">Paid Amount</div><div class="value"><asp:Label ID="lblPaidAmount" runat="server" Text="₹0" /></div></div>
        </div>

        <asp:Panel ID="pnlFeeForm" runat="server" CssClass="fees-card" Visible="false">
            <h4><asp:Label ID="lblFormTitle" runat="server" Text="Add Fee" /></h4>
            <asp:HiddenField ID="hfFeeId" runat="server" />
            <div class="fees-form-grid">
                <div><label>Student</label><asp:DropDownList ID="ddlStudent" runat="server" CssClass="form-control-hh" /></div>
                <div><label>Description</label><asp:TextBox ID="txtDescription" runat="server" CssClass="form-control-hh" MaxLength="100" placeholder="e.g. Hostel fee - July" /></div>
                <div><label>Amount</label><asp:TextBox ID="txtAmount" runat="server" CssClass="form-control-hh" MaxLength="10" placeholder="0.00" /></div>
                <div><label>Due date</label><asp:TextBox ID="txtDueDate" runat="server" TextMode="Date" CssClass="form-control-hh" /></div>
                <div><label>Status</label><asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control-hh"><asp:ListItem>Pending</asp:ListItem><asp:ListItem>Paid</asp:ListItem><asp:ListItem>Overdue</asp:ListItem></asp:DropDownList></div>
            </div>
            <div class="fees-actions"><asp:Button ID="btnSaveFee" runat="server" Text="Save Fee" CssClass="btn btn-primary" OnClick="btnSaveFee_Click" /><asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn btn-light" CausesValidation="false" OnClick="btnCancel_Click" /></div>
        </asp:Panel>

        <div class="fees-card"><div class="fees-table-wrap"><table class="fees-table"><thead><tr><th>Student</th><th>Description</th><th>Amount</th><th>Due Date</th><th>Status</th><th>Actions</th></tr></thead><tbody>
            <asp:Repeater ID="rptFees" runat="server" OnItemCommand="rptFees_ItemCommand"><ItemTemplate><tr>
                <td><strong><%#: Eval("FullName") %></strong><small style="display:block;color:#667085"><%#: Eval("EnrollmentNo") %></small></td>
                <td><%#: Eval("Description") %></td><td>₹<%#: Convert.ToDecimal(Eval("Amount")).ToString("N2") %></td>
                <td><%# Eval("DueDate", "{0:dd MMM yyyy}") %></td>
                <td><span class='fee-status fee-<%#: Convert.ToString(Eval("Status")).ToLowerInvariant() %>'><%#: Eval("Status") %></span></td>
                <td><div class="fee-actions"><asp:LinkButton runat="server" CommandName="EditFee" CommandArgument='<%# Eval("FeeId") %>' CssClass="btn btn-outline-primary">Edit</asp:LinkButton><asp:LinkButton runat="server" CommandName="MarkPaid" CommandArgument='<%# Eval("FeeId") %>' CssClass="btn btn-outline-success" Visible='<%# Convert.ToString(Eval("Status")) != "Paid" %>'>Mark Paid</asp:LinkButton><asp:LinkButton runat="server" CommandName="DeleteFee" CommandArgument='<%# Eval("FeeId") %>' CssClass="btn btn-outline-danger" OnClientClick="return confirm('Delete this fee record?');">Delete</asp:LinkButton></div></td>
            </tr></ItemTemplate></asp:Repeater>
            <tr id="trNone" runat="server" visible="false"><td colspan="6" class="text-center text-muted py-4">No fee records found.</td></tr>
        </tbody></table></div></div>
    </div>
</asp:Content>
