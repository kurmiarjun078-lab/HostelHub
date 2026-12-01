<%@ Page Title="Forgot Password" MasterPageFile="~/PublicLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="ForgotPassword.aspx.cs" Inherits="HostelHub.Account.ForgotPassword" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="auth-wrap">
        <div class="auth-card">
            <h2 style="text-align:center">HostelHub</h2>
            <p class="sub" style="text-align:center">Recover your account access</p>

            <asp:ValidationSummary ID="vsSummary" runat="server" CssClass="val-summary"
                HeaderText="Please fix the following:" DisplayMode="BulletList" />

            <div class="form-group-hh">
                <label class="form-label-hh">Email address or Enrollment ID</label>
                <asp:TextBox ID="txtIdentity" runat="server" CssClass="form-control-hh"></asp:TextBox>
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtIdentity" Display="Dynamic"
                    CssClass="field-error" Text="Required" ErrorMessage="Email address or Enrollment ID is required." ValidationGroup="RequestCode" />
            </div>

            <asp:Button ID="btnSendCode" runat="server" Text="Send Reset Code" CssClass="btn-hh-dark btn-block"
                OnClick="btnSendCode_Click" ValidationGroup="RequestCode" />

            <asp:Panel ID="pnlReset" runat="server" Visible="false">
                <div class="form-group-hh" style="margin-top:20px">
                    <label class="form-label-hh">Reset code</label>
                    <asp:TextBox ID="txtCode" runat="server" CssClass="form-control-hh" MaxLength="6"></asp:TextBox>
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCode" Display="Dynamic"
                        CssClass="field-error" Text="Required" ErrorMessage="Reset code is required." ValidationGroup="ResetPassword" />
                </div>

                <div class="form-group-hh">
                    <label class="form-label-hh">New password</label>
                    <asp:TextBox ID="txtNewPassword" runat="server" TextMode="Password" CssClass="form-control-hh"></asp:TextBox>
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtNewPassword" Display="Dynamic"
                        CssClass="field-error" Text="Required" ErrorMessage="New password is required." ValidationGroup="ResetPassword" />
                </div>

                <div class="form-group-hh">
                    <label class="form-label-hh">Confirm new password</label>
                    <asp:TextBox ID="txtConfirmPassword" runat="server" TextMode="Password" CssClass="form-control-hh"></asp:TextBox>
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtConfirmPassword" Display="Dynamic"
                        CssClass="field-error" Text="Required" ErrorMessage="Confirm password is required." ValidationGroup="ResetPassword" />
                    <asp:CompareValidator runat="server" ControlToValidate="txtConfirmPassword" ControlToCompare="txtNewPassword"
                        Operator="Equal" Type="String" Display="Dynamic" CssClass="field-error"
                        Text="Does not match" ErrorMessage="Passwords do not match." ValidationGroup="ResetPassword" />
                </div>

                <asp:Button ID="btnReset" runat="server" Text="Reset Password" CssClass="btn-hh-dark btn-block"
                    OnClick="btnReset_Click" ValidationGroup="ResetPassword" />
            </asp:Panel>

            <asp:Label ID="lblMessage" runat="server" EnableViewState="false"></asp:Label>

            <p class="auth-foot"><a href="~/Account/Login.aspx" runat="server">← Back to Login</a></p>
        </div>
    </div>
</asp:Content>
