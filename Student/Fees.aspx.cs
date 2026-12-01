using System;
using System.Data;
using HostelHub.Helpers;

namespace HostelHub.Student
{
    public partial class Fees : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            try { LoadFees(); }
            catch (Exception ex) { ShowMessage("Could not load fees: " + ex.Message, false); }
        }

        private void LoadFees()
        {
            int studentId = AuthHelper.StudentId;
            if (studentId == 0) { ShowMessage("Student profile not found. Please contact the hostel office.", false); return; }

            DataRow totals = Db.Row(@"SELECT ISNULL(SUM(Amount),0) AS Total,
                ISNULL(SUM(CASE WHEN Status <> 'Paid' THEN Amount ELSE 0 END),0) AS Due,
                ISNULL(SUM(CASE WHEN Status = 'Paid' THEN Amount ELSE 0 END),0) AS Paid
                FROM dbo.Fees WHERE StudentId=@S", Db.P("@S", studentId));
            lblTotal.Text = Ui.Money(Convert.ToDecimal(totals["Total"]));
            lblDue.Text = Ui.Money(Convert.ToDecimal(totals["Due"]));
            lblPaid.Text = Ui.Money(Convert.ToDecimal(totals["Paid"]));

            DataTable fees = Db.Table(@"SELECT Description, Amount, DueDate, PaidOn, Status FROM dbo.Fees
                WHERE StudentId=@S ORDER BY CASE WHEN Status='Paid' THEN 1 ELSE 0 END, DueDate DESC, FeeId DESC", Db.P("@S", studentId));
            rptFees.DataSource = fees;
            rptFees.DataBind();
            trNone.Visible = fees.Rows.Count == 0;
        }

        protected string StatusCss(string status)
        {
            if (status == "Paid") return "success";
            if (status == "Overdue") return "danger";
            return "warning";
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.CssClass = success ? "msg success" : "msg error";
            lblMessage.Text = text;
        }
    }
}
