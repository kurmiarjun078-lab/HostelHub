<%@ Page Title="Notices" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="Notices.aspx.cs" Inherits="HostelHub.Student.Notices" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Label ID="lblError" runat="server" EnableViewState="false"></asp:Label>

    <h1 class="page-title">Notices &amp; Announcements</h1>
    <p class="page-sub">Stay updated with the latest hostel information.</p>

    <div class="pills mb-4">
        <asp:Repeater ID="rptPills" runat="server" OnItemCommand="rptPills_ItemCommand">
            <ItemTemplate>
                <asp:LinkButton ID="btnPill" runat="server" CausesValidation="false"
                    CssClass='<%# PillCss(Convert.ToString(Container.DataItem)) %>'
                    CommandName="Filter" CommandArgument='<%# Container.DataItem %>'><%# Container.DataItem %></asp:LinkButton>
            </ItemTemplate>
        </asp:Repeater>
    </div>

    <div class="row g-3">
        <asp:Repeater ID="rptNotices" runat="server">
            <ItemTemplate>
                <div class="col-lg-4"><div class="notice-card">
                    <div class="top"><span class='tag <%# HostelHub.Helpers.Ui.NoticeTagCss(Convert.ToString(Eval("Category"))) %>'><%#: Eval("Category") %></span><span><i class="bi bi-calendar"></i> <%#: Convert.ToDateTime(Eval("PublishDate")).ToString("MMM dd, yyyy") %></span></div>
                    <h5><%#: Eval("Title") %></h5>
                    <p class="notice-short"><%#: ShortText(Convert.ToString(Eval("Content")), 110) %></p>
                    <p class="notice-full" style="display:none"><%#: Eval("Content") %></p>
                    <a class="btn-grey" href="#" onclick="return toggleNotice(this);" style="display:<%# NeedsToggle(Convert.ToString(Eval("Content")), 110) ? "inline-block" : "none" %>">Read More</a>
                </div></div>
            </ItemTemplate>
        </asp:Repeater>
    </div>

    <asp:Panel ID="pnlNone" runat="server" Visible="false" CssClass="panel">
        <p class="text-muted mb-0">No notices to show right now.</p>
    </asp:Panel>

    <script>
// Read More / Show Less: poora notice dikhao ya chhota karo
function toggleNotice(link) {
    var card = link.parentNode;
    var shortText = card.querySelector('.notice-short');
    var fullText = card.querySelector('.notice-full');
    var open = fullText.style.display !== 'none';
    fullText.style.display = open ? 'none' : 'block';
    shortText.style.display = open ? 'block' : 'none';
    link.textContent = open ? 'Read More' : 'Show Less';
    return false;
}
</script>

</asp:Content>
