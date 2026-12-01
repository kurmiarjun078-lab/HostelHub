<%@ Page Title="Profile" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="Profile.aspx.cs" Inherits="HostelHub.Student.Profile" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Label ID="lblMessage" runat="server" EnableViewState="false"></asp:Label>

    <div class="panel mb-3">
        <div class="profile-head">
            <div class="profile-id">
                <div class="avatar-lg"><%: Initial %></div>
                <div>
                    <h3><%: FullName %></h3>
                    <span class="chip"><%: Enrollment %></span><span class="chip blue"><i class="bi bi-check-circle"></i> <%: StatusText %></span>
                </div>
            </div>
            <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn-sm-hh" CausesValidation="false" OnClick="btnEdit_Click"><i class="bi bi-pencil"></i> Edit Profile</asp:LinkButton>
        </div>
    </div>

    <asp:Panel ID="pnlEdit" runat="server" CssClass="panel form-accent mb-3" Visible="false">
        <h5 class="fw-bold">Edit Profile</h5>
        <hr />

        <asp:ValidationSummary ID="vsProfile" runat="server" ValidationGroup="profile" CssClass="val-summary"
            HeaderText="Please fix the following:" DisplayMode="BulletList" />

        <div class="row g-3">
            <div class="col-md-4 fgrp">
                <label>Phone Number</label>
                <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control-hh" MaxLength="10"></asp:TextBox>
                <asp:RegularExpressionValidator runat="server" ControlToValidate="txtPhone" ValidationGroup="profile"
                    Display="Dynamic" CssClass="field-error" ValidationExpression="^[6-9]\d{9}$"
                    Text="Invalid" ErrorMessage="Phone must be a 10-digit mobile number starting with 6, 7, 8 or 9." />
            </div>
            <div class="col-md-4 fgrp">
                <label>Date of Birth</label>
                <asp:TextBox ID="txtDob" runat="server" TextMode="Date" CssClass="form-control-hh"></asp:TextBox>
            </div>
            <div class="col-md-4 fgrp">
                <label>Gender</label>
                <asp:DropDownList ID="ddlGender" runat="server" CssClass="form-control-hh">
                    <asp:ListItem Text="Select" Value=""></asp:ListItem>
                    <asp:ListItem>Male</asp:ListItem>
                    <asp:ListItem>Female</asp:ListItem>
                    <asp:ListItem>Other</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="col-md-4 fgrp">
                <label>Semester</label>
                <asp:DropDownList ID="ddlSemester" runat="server" CssClass="form-control-hh">
                    <asp:ListItem Text="Select" Value=""></asp:ListItem>
                    <asp:ListItem>1</asp:ListItem>
                    <asp:ListItem>2</asp:ListItem>
                    <asp:ListItem>3</asp:ListItem>
                    <asp:ListItem>4</asp:ListItem>
                    <asp:ListItem>5</asp:ListItem>
                    <asp:ListItem>6</asp:ListItem>
                    <asp:ListItem>7</asp:ListItem>
                    <asp:ListItem>8</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="col-md-4 fgrp">
                <label>Guardian Name</label>
                <asp:TextBox ID="txtGuardianName" runat="server" CssClass="form-control-hh" MaxLength="100"></asp:TextBox>
            </div>
            <div class="col-md-4 fgrp">
                <label>Relationship</label>
                <asp:DropDownList ID="ddlRelation" runat="server" CssClass="form-control-hh">
                    <asp:ListItem Text="Select" Value=""></asp:ListItem>
                    <asp:ListItem>Father</asp:ListItem>
                    <asp:ListItem>Mother</asp:ListItem>
                    <asp:ListItem>Brother</asp:ListItem>
                    <asp:ListItem>Sister</asp:ListItem>
                    <asp:ListItem>Guardian</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="col-md-4 fgrp">
                <label>Guardian Phone</label>
                <asp:TextBox ID="txtGuardianPhone" runat="server" CssClass="form-control-hh" MaxLength="15"></asp:TextBox>
                <asp:RegularExpressionValidator runat="server" ControlToValidate="txtGuardianPhone" ValidationGroup="profile"
                    Display="Dynamic" CssClass="field-error" ValidationExpression="^[0-9+\- ]{7,15}$"
                    Text="Invalid" ErrorMessage="Guardian phone must have 7 to 15 digits." />
            </div>
        </div>
        <div class="text-end">
            <asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn-sm-hh" CausesValidation="false" OnClick="btnCancel_Click" />
            <asp:Button ID="btnSave" runat="server" Text="Save Changes" CssClass="btn-sm-hh blue" ValidationGroup="profile" OnClick="btnSave_Click" />
        </div>
    </asp:Panel>

    <div class="row g-3 mb-3">
        <div class="col-lg-8">
            <div class="panel h-100">
                <div class="sec-title"><i class="bi bi-person"></i> Personal Information</div>
                <div class="info-grid">
                    <div class="info-item"><div class="k">Email Address</div><div class="v"><%: Email %></div></div>
                    <div class="info-item"><div class="k">Phone Number</div><div class="v"><%: Phone %></div></div>
                    <div class="info-item"><div class="k">Date of Birth</div><div class="v"><%: DobText %></div></div>
                    <div class="info-item"><div class="k">Gender</div><div class="v"><%: Gender %></div></div>
                </div>
            </div>
        </div>
        <div class="col-lg-4">
            <div class="panel h-100">
                <div class="sec-title"><i class="bi bi-building text-primary"></i> Hostel Information</div>
                <div class="hostel-box">
                    <div class="row-i"><span class="k">Block</span><span class="v"><%: BlockText %></span></div>
                    <div class="row-i"><span class="k">Room</span><span class="v"><%: RoomText %></span></div>
                    <div class="row-i"><span class="k">Bed</span><span class="v"><%: BedText %></span></div>
                </div>
            </div>
        </div>
    </div>

    <div class="row g-3">
        <div class="col-lg-4">
            <div class="panel h-100">
                <div class="sec-title"><i class="bi bi-mortarboard"></i> Academic Information</div>
                <div class="info-item mb-3"><div class="k">Course</div><div class="v"><%: Course %></div></div>
                <div class="info-item mb-3"><div class="k">Department</div><div class="v"><%: Department %></div></div>
                <div class="info-item"><div class="k">Semester</div><div class="v"><%: SemesterText %></div></div>
            </div>
        </div>
        <div class="col-lg-8">
            <div class="panel h-100">
                <div class="sec-title red"><i class="bi bi-asterisk"></i> Emergency Contact</div>
                <div class="emerg-box">
                    <div class="info-grid three">
                        <div class="info-item"><div class="k">Guardian Name</div><div class="v"><%: GuardianName %></div></div>
                        <div class="info-item"><div class="k">Relationship</div><div class="v"><%: GuardianRelation %></div></div>
                        <div class="info-item"><div class="k">Phone Number</div><div class="v"><%: GuardianPhone %></div></div>
                    </div>
                </div>
            </div>
        </div>
    </div>

</asp:Content>
