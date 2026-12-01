using System;
using System.Data;
using System.Text;
using System.Web;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public partial class MessMenu : System.Web.UI.Page
    {
        protected string TodayName = "";
        protected string BreakfastText = "";
        protected string LunchText = "";
        protected string DinnerText = "";

        protected string ReviewsText = "No reviews yet";
        protected string OverallText = "0.0";
        protected string TasteText = "0.0";
        protected string QualityText = "0.0";
        protected string HygieneText = "0.0";
        protected string TasteWidth = "0";
        protected string QualityWidth = "0";
        protected string HygieneWidth = "0";

        protected void Page_Load(object sender, EventArgs e)
        {
            TodayName = DateTime.Today.DayOfWeek.ToString();

            try
            {
                LoadMenu();
                LoadRatings();
            }
            catch (Exception ex)
            {
                lblError.CssClass = "msg error";
                lblError.Text = "Could not load mess menu: " + ex.Message;
            }
        }

        private void LoadMenu()
        {
            DataRow today = Db.Row("SELECT Breakfast, Lunch, Dinner FROM dbo.MessMenu WHERE DayName = @D",
                                   Db.P("@D", TodayName));
            if (today != null)
            {
                BreakfastText = Db.Str(today, "Breakfast");
                LunchText = Db.Str(today, "Lunch");
                DinnerText = Db.Str(today, "Dinner");
            }

            DataTable week = Db.Table(
                @"SELECT DayName, Breakfast, Lunch, Dinner FROM dbo.MessMenu
                  ORDER BY CASE DayName WHEN 'Monday' THEN 1 WHEN 'Tuesday' THEN 2 WHEN 'Wednesday' THEN 3
                                        WHEN 'Thursday' THEN 4 WHEN 'Friday' THEN 5 WHEN 'Saturday' THEN 6
                                        ELSE 7 END");
            rptWeek.DataSource = week;
            rptWeek.DataBind();
            trNone.Visible = week.Rows.Count == 0;
        }

        // Aaj ke saare students ke ratings ka average
        private void LoadRatings()
        {
            DataRow r = Db.Row(
                @"SELECT COUNT(*) AS Reviews,
                         ISNULL(AVG(CAST(Taste AS FLOAT)), 0) AS Taste,
                         ISNULL(AVG(CAST(Quality AS FLOAT)), 0) AS Quality,
                         ISNULL(AVG(CAST(Hygiene AS FLOAT)), 0) AS Hygiene
                  FROM dbo.MessFeedback
                  WHERE CAST(CreatedAt AS DATE) = CAST(SYSDATETIME() AS DATE)");

            int reviews = Db.Int(r, "Reviews");
            if (reviews == 0) return;

            double taste = Convert.ToDouble(r["Taste"]);
            double quality = Convert.ToDouble(r["Quality"]);
            double hygiene = Convert.ToDouble(r["Hygiene"]);

            ReviewsText = "Based on " + reviews + (reviews == 1 ? " review" : " reviews");
            OverallText = Fmt((taste + quality + hygiene) / 3.0);
            TasteText = Fmt(taste);
            QualityText = Fmt(quality);
            HygieneText = Fmt(hygiene);
            TasteWidth = Ui.Pct(taste * 20.0);
            QualityWidth = Ui.Pct(quality * 20.0);
            HygieneWidth = Ui.Pct(hygiene * 20.0);
        }

        private static string Fmt(double v)
        {
            return v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        protected string MealCss(string meal)
        {
            return meal == Ui.CurrentMeal() ? "menu-card now" : "menu-card";
        }

        // "Poha, Jalebi, Milk" => <li>..</li> list
        protected string ItemsHtml(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "<li><i class=\"bi bi-dash-circle\"></i>Menu not added yet</li>";

            StringBuilder sb = new StringBuilder();
            foreach (string part in text.Split(','))
            {
                string item = part.Trim();
                if (item.Length == 0) continue;
                sb.Append("<li><i class=\"bi bi-check-circle\"></i>")
                  .Append(HttpUtility.HtmlEncode(item))
                  .Append("</li>");
            }
            return sb.ToString();
        }
    }
}
