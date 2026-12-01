<%@ Page Title="Mess Menu" MasterPageFile="~/StudentLayout.master" Language="C#" AutoEventWireup="true" CodeBehind="MessMenu.aspx.cs" Inherits="HostelHub.Student.MessMenu" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Label ID="lblError" runat="server" EnableViewState="false"></asp:Label>

    <div class="page-head">
        <div>
            <h1 class="page-title">Mess Menu</h1>
            <p class="page-sub">Check today's meals and the weekly schedule.</p>
        </div>
        <div class="page-actions"><span class="btn-sm-hh"><i class="bi bi-calendar3"></i> <%: TodayName %></span></div>
    </div>

    <div class="row g-3 mb-3">
        <div class="col-lg-8">
            <h5 class="fw-bold mb-3"><i class="bi bi-calendar-event text-primary"></i> Today's Menu</h5>
            <div class="row g-3">
                <div class="col-md-4"><div class="<%: MealCss("Breakfast") %>">
                    <div class="hd"><div class="ico"><i class="bi bi-brightness-high"></i></div><div><b>Breakfast</b><small>07:30 AM - 09:30 AM</small></div></div>
                    <ul><%= ItemsHtml(BreakfastText) %></ul>
                </div></div>
                <div class="col-md-4"><div class="<%: MealCss("Lunch") %>">
                    <div class="hd"><div class="ico"><i class="bi bi-egg-fried"></i></div><div><b>Lunch</b><small>12:30 PM - 02:30 PM</small></div></div>
                    <ul><%= ItemsHtml(LunchText) %></ul>
                </div></div>
                <div class="col-md-4"><div class="<%: MealCss("Dinner") %>">
                    <div class="hd"><div class="ico"><i class="bi bi-moon-stars"></i></div><div><b>Dinner</b><small>07:30 PM - 09:30 PM</small></div></div>
                    <ul><%= ItemsHtml(DinnerText) %></ul>
                </div></div>
            </div>
        </div>

        <div class="col-lg-4">
            <h5 class="fw-bold mb-3"><i class="bi bi-chat-square-text text-primary"></i> Feedback Overview</h5>
            <div class="panel">
                <div class="d-flex justify-content-between align-items-center mb-3">
                    <div><b style="font-size:17px">Today's Rating</b><div style="font-size:12px;color:var(--hh-muted)"><%: ReviewsText %></div></div>
                    <span class="rating-pill"><i class="bi bi-star-fill text-primary"></i> <%: OverallText %></span>
                </div>
                <div class="rate-row"><div class="top"><span>Taste</span><span><%: TasteText %>/5</span></div><div class="bar"><div class="bar-fill" style="width:<%: TasteWidth %>%"></div></div></div>
                <div class="rate-row"><div class="top"><span>Quality</span><span><%: QualityText %>/5</span></div><div class="bar"><div class="bar-fill" style="width:<%: QualityWidth %>%"></div></div></div>
                <div class="rate-row"><div class="top"><span>Hygiene</span><span><%: HygieneText %>/5</span></div><div class="bar"><div class="bar-fill" style="width:<%: HygieneWidth %>%"></div></div></div>
                <hr />
                <a class="btn-sm-hh" style="width:100%;justify-content:center" href="~/Student/MessFeedback.aspx" runat="server">Give Your Feedback &rarr;</a>
            </div>
        </div>
    </div>

    <div class="table-card">
        <div class="panel-head" style="padding:16px"><h5>Weekly Menu Schedule</h5><i class="bi bi-calendar-week text-primary"></i></div>
        <table class="hh-table">
            <thead><tr><th>Day</th><th>Breakfast</th><th>Lunch</th><th>Dinner</th></tr></thead>
            <tbody>
                <asp:Repeater ID="rptWeek" runat="server">
                    <ItemTemplate>
                        <tr>
                            <td><b><%#: Eval("DayName") %></b></td>
                            <td><%#: Eval("Breakfast") %></td>
                            <td><%#: Eval("Lunch") %></td>
                            <td><%#: Eval("Dinner") %></td>
                        </tr>
                    </ItemTemplate>
                </asp:Repeater>
                <tr id="trNone" runat="server" visible="false">
                    <td colspan="4" class="text-center text-muted py-4">The weekly menu has not been added yet.</td>
                </tr>
            </tbody>
        </table>
    </div>

</asp:Content>
