using System;
using System.Data;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Admin
{
    public partial class MessManagement : Page
    {
        private static readonly string[] Days =
        {
            "Monday", "Tuesday", "Wednesday", "Thursday",
            "Friday", "Saturday", "Sunday"
        };

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindAll();
            }
        }

        private void BindAll()
        {
            try
            {
                BindMenu();
                BindTodayMenu();
                BindFeedback();
            }
            catch (Exception ex)
            {
                ShowMessage("Could not load mess data: " + ex.Message, false);
            }
        }

        private void BindMenu()
        {
            DataTable menus = Db.Table(
                @"SELECT DayName AS [Day], Breakfast, Lunch, Dinner FROM dbo.MessMenu
                  ORDER BY CASE DayName WHEN 'Monday' THEN 1 WHEN 'Tuesday' THEN 2 WHEN 'Wednesday' THEN 3
                                        WHEN 'Thursday' THEN 4 WHEN 'Friday' THEN 5 WHEN 'Saturday' THEN 6
                                        ELSE 7 END");

            rptMenu.DataSource = menus;
            rptMenu.DataBind();
            trNoMenu.Visible = menus.Rows.Count == 0;
        }

        private void BindTodayMenu()
        {
            string today = DateTime.Today.DayOfWeek.ToString();
            lblToday.Text = today;

            DataRow menu = Db.Row("SELECT Breakfast, Lunch, Dinner FROM dbo.MessMenu WHERE DayName = @D", Db.P("@D", today));

            if (menu == null)
            {
                lblTodayBreakfast.Text = "No breakfast menu has been added.";
                lblTodayLunch.Text = "No lunch menu has been added.";
                lblTodayDinner.Text = "No dinner menu has been added.";
            }
            else
            {
                lblTodayBreakfast.Text = Server.HtmlEncode(Db.Str(menu, "Breakfast"));
                lblTodayLunch.Text = Server.HtmlEncode(Db.Str(menu, "Lunch"));
                lblTodayDinner.Text = Server.HtmlEncode(Db.Str(menu, "Dinner"));
            }
        }

        private void BindFeedback()
        {
            DataTable feedback = Db.Table(
                @"SELECT TOP 10 ISNULL(r.RoomNumber, '-') AS Room,
                         CAST(ROUND((f.Taste + f.Quality + f.Hygiene) / 3.0, 0) AS INT) AS Rating,
                         ISNULL(f.Comment, '') AS Comment, f.CreatedAt AS [Date]
                  FROM dbo.MessFeedback f
                  INNER JOIN dbo.Students s ON s.StudentId = f.StudentId
                  LEFT JOIN dbo.Rooms r ON r.RoomId = s.RoomId
                  ORDER BY f.CreatedAt DESC, f.FeedbackId DESC");

            rptFeedback.DataSource = feedback;
            rptFeedback.DataBind();
            lblNoFeedback.Visible = feedback.Rows.Count == 0;

            object avg = Db.Scalar("SELECT AVG((Taste + Quality + Hygiene) / 3.0) FROM dbo.MessFeedback");
            double average = (avg == null || avg == DBNull.Value) ? 0 : Convert.ToDouble(avg);
            lblAverageRating.Text = average.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        protected string GetStars(int rating)
        {
            rating = Math.Max(0, Math.Min(5, rating));
            return new string('\u2605', rating) + new string('\u2606', 5 - rating);
        }

        protected void btnAddMenu_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable existing = Db.Table("SELECT DayName FROM dbo.MessMenu");
                string availableDay = Days.FirstOrDefault(
                    d => existing.Select("DayName = '" + d + "'").Length == 0);

                if (availableDay == null)
                {
                    ShowMessage("All seven days already have menu records. Edit an existing day instead.", false);
                    return;
                }

                ClearForm();
                ddlDay.SelectedValue = availableDay;
                ddlDay.Enabled = true;

                lblFormTitle.Text = "Add Menu";
                btnSaveMenu.Text = "Add Menu";
                pnlMenuForm.Visible = true;
                lblMessage.Text = "";
            }
            catch (Exception ex)
            {
                ShowMessage("Action failed: " + ex.Message, false);
            }
        }

        protected void btnSaveMenu_Click(object sender, EventArgs e)
        {
            string day = ddlDay.SelectedValue;
            string breakfast = txtBreakfast.Text.Trim();
            string lunch = txtLunch.Text.Trim();
            string dinner = txtDinner.Text.Trim();
            string originalDay = hfOriginalDay.Value;

            if (!Days.Contains(day))
            {
                ShowMessage("Please select a valid day.", false);
                return;
            }

            if (breakfast.Length == 0 || lunch.Length == 0 || dinner.Length == 0)
            {
                ShowMessage("Please enter breakfast, lunch, and dinner menus.", false);
                pnlMenuForm.Visible = true;
                return;
            }

            if (breakfast.Length > 500 || lunch.Length > 500 || dinner.Length > 500)
            {
                ShowMessage("Each meal can have at most 500 characters.", false);
                pnlMenuForm.Visible = true;
                return;
            }

            try
            {
                if (string.IsNullOrEmpty(originalDay))
                {
                    int exists = Db.ScalarInt("SELECT COUNT(*) FROM dbo.MessMenu WHERE DayName = @D", Db.P("@D", day));
                    if (exists > 0)
                    {
                        ShowMessage("A menu already exists for " + day + ". Please edit that menu.", false);
                        pnlMenuForm.Visible = true;
                        return;
                    }

                    Db.Execute(
                        "INSERT INTO dbo.MessMenu (DayName, Breakfast, Lunch, Dinner) VALUES (@D, @B, @L, @Di)",
                        Db.P("@D", day), Db.P("@B", breakfast), Db.P("@L", lunch), Db.P("@Di", dinner));

                    ShowMessage("Menu for " + day + " added successfully.", true);
                }
                else
                {
                    if (day != originalDay &&
                        Db.ScalarInt("SELECT COUNT(*) FROM dbo.MessMenu WHERE DayName = @D", Db.P("@D", day)) > 0)
                    {
                        ShowMessage("A menu already exists for " + day + ".", false);
                        pnlMenuForm.Visible = true;
                        return;
                    }

                    int rows = Db.Execute(
                        "UPDATE dbo.MessMenu SET DayName = @D, Breakfast = @B, Lunch = @L, Dinner = @Di WHERE DayName = @Orig",
                        Db.P("@D", day), Db.P("@B", breakfast), Db.P("@L", lunch),
                        Db.P("@Di", dinner), Db.P("@Orig", originalDay));

                    if (rows == 0)
                    {
                        ShowMessage("The selected menu was not found.", false);
                        BindAll();
                        return;
                    }

                    ShowMessage("Menu for " + day + " updated successfully.", true);
                }
            }
            catch (Exception ex)
            {
                ShowMessage("Could not save menu: " + ex.Message, false);
                pnlMenuForm.Visible = true;
                return;
            }

            HideForm();
            BindAll();
        }

        protected void btnCancelMenu_Click(object sender, EventArgs e)
        {
            HideForm();
            lblMessage.Text = "";
            BindAll();
        }

        protected void rptMenu_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string day = Convert.ToString(e.CommandArgument);

            try
            {
                if (e.CommandName == "DeleteMenu")
                {
                    Db.Execute("DELETE FROM dbo.MessMenu WHERE DayName = @D", Db.P("@D", day));
                    ShowMessage("Menu for " + day + " deleted successfully.", true);
                    BindAll();
                    return;
                }

                DataRow menu = Db.Row(
                    "SELECT DayName, Breakfast, Lunch, Dinner FROM dbo.MessMenu WHERE DayName = @D", Db.P("@D", day));

                if (menu == null)
                {
                    ShowMessage("The selected menu was not found.", false);
                    BindAll();
                    return;
                }

                if (e.CommandName == "EditMenu")
                {
                    hfOriginalDay.Value = Db.Str(menu, "DayName");
                    ddlDay.SelectedValue = Db.Str(menu, "DayName");
                    txtBreakfast.Text = Db.Str(menu, "Breakfast");
                    txtLunch.Text = Db.Str(menu, "Lunch");
                    txtDinner.Text = Db.Str(menu, "Dinner");

                    ddlDay.Enabled = true;
                    lblFormTitle.Text = "Edit " + day + " Menu";
                    btnSaveMenu.Text = "Update Menu";
                    pnlMenuForm.Visible = true;
                    lblMessage.Text = "";
                }
            }
            catch (Exception ex)
            {
                ShowMessage("Action failed: " + ex.Message, false);
            }
        }

        private void ClearForm()
        {
            hfOriginalDay.Value = "";
            txtBreakfast.Text = "";
            txtLunch.Text = "";
            txtDinner.Text = "";
            ddlDay.Enabled = true;
        }

        private void HideForm()
        {
            pnlMenuForm.Visible = false;
            ClearForm();
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.CssClass = success ? "mess-message text-success" : "mess-message text-danger";
            lblMessage.Text = message;
        }
    }
}
