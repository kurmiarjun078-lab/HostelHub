<%@ Page Title="Mess Feedback" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="MessFeedback.aspx.cs" Inherits="HostelHub.Student.MessFeedback" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <h1 class="page-title">Mess Feedback</h1>
    <p class="page-sub">Help us improve the dining experience by sharing your daily ratings.</p>

    <asp:Label ID="lblMessage" runat="server" EnableViewState="false"></asp:Label>

    <div class="row g-3">
        <div class="col-lg-5">
            <div class="panel">
                <h5 class="fw-bold"><i class="bi bi-star text-primary"></i> Rate Today's Meals</h5>
                <hr />

                <asp:HiddenField ID="hfTaste" runat="server" Value="1" />
                <asp:HiddenField ID="hfQuality" runat="server" Value="1" />
                <asp:HiddenField ID="hfHygiene" runat="server" Value="1" />

                <div class="rate-lbl">Taste</div>
                <div class="rate" data-field="<%= hfTaste.ClientID %>"><i class="bi bi-star-fill on"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><span class="rv">1/5</span></div>

                <div class="rate-lbl">Quality</div>
                <div class="rate" data-field="<%= hfQuality.ClientID %>"><i class="bi bi-star-fill on"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><span class="rv">1/5</span></div>

                <div class="rate-lbl">Hygiene</div>
                <div class="rate" data-field="<%= hfHygiene.ClientID %>"><i class="bi bi-star-fill on"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><i class="bi bi-star-fill"></i><span class="rv">1/5</span></div>

                <div class="fgrp">
                    <div class="rate-lbl mb-2">Additional Comments</div>
                    <asp:TextBox ID="txtComment" runat="server" TextMode="MultiLine" Rows="3" MaxLength="500" CssClass="form-control-hh" placeholder="Share specific details (optional)..."></asp:TextBox>
                </div>
                <asp:Button ID="btnSubmit" runat="server" Text="Submit Feedback" CssClass="btn-hh-dark btn-block" OnClick="btnSubmit_Click" />
            </div>
        </div>

        <div class="col-lg-7">
            <div class="table-card h-100">
                <div class="panel-head" style="padding:16px"><h5><i class="bi bi-clock-history"></i> Feedback History</h5><span style="font-size:13px;font-weight:600;color:var(--hh-muted)"><%: HistoryLabel %></span></div>
                <table class="hh-table">
                    <thead><tr><th>Date</th><th>Taste</th><th>Quality</th><th>Hygiene</th><th>Comments</th></tr></thead>
                    <tbody>
                        <asp:Repeater ID="rptHistory" runat="server">
                            <ItemTemplate>
                                <tr>
                                    <td><%#: Convert.ToDateTime(Eval("CreatedAt")).ToString("MMM dd, yyyy") %></td>
                                    <td><%#: Eval("Taste") %>/5</td>
                                    <td><%#: Eval("Quality") %>/5</td>
                                    <td><%#: Eval("Hygiene") %>/5</td>
                                    <td><%#: Eval("Comment") %></td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                        <tr id="trNone" runat="server" visible="false">
                            <td colspan="5" class="text-center text-muted py-4">No feedback submitted yet.</td>
                        </tr>
                    </tbody>
                </table>
                <div class="table-foot" style="justify-content:center">
                    <asp:LinkButton ID="lnkToggleHistory" runat="server" CssClass="link-btn" CausesValidation="false" OnClick="lnkToggleHistory_Click">View Full History &rarr;</asp:LinkButton>
                </div>
            </div>
        </div>
    </div>

    <script>
// Star rating: click karne par us tak ke stars bhar jaate hain aur value hidden field mein jaati hai
document.querySelectorAll('.rate').forEach(function (group) {
    var stars = group.querySelectorAll('i');
    var label = group.querySelector('.rv');
    var field = document.getElementById(group.getAttribute('data-field'));
    stars.forEach(function (star, index) {
        star.addEventListener('click', function () {
            stars.forEach(function (s, i) { s.classList.toggle('on', i <= index); });
            label.textContent = (index + 1) + '/5';
            if (field) { field.value = index + 1; }
        });
    });
});
</script>

</asp:Content>
