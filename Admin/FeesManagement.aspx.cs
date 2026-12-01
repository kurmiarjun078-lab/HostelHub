using System;
using System.Data;
using System.Globalization;
using System.Web.UI.WebControls;
using HostelHub.Helpers;

namespace HostelHub.Admin
{
    public partial class FeesManagement : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindStudents();
                BindFees();
            }
        }

        private void BindStudents()
        {
            ddlStudent.DataSource = Db.Table(@"SELECT s.StudentId, u.FullName, u.EnrollmentNo
                                              FROM dbo.Students s INNER JOIN dbo.Users u ON u.UserId = s.UserId
                                              ORDER BY u.FullName");
            ddlStudent.DataTextField = "FullName";
            ddlStudent.DataValueField = "StudentId";
            ddlStudent.DataBind();
            ddlStudent.Items.Insert(0, new ListItem("Select student", ""));
        }

        private void BindFees()
        {
            DataRow totals = Db.Row(@"SELECT COUNT(*) AS Total,
                ISNULL(SUM(CASE WHEN Status <> 'Paid' THEN Amount ELSE 0 END), 0) AS PendingAmount,
                ISNULL(SUM(CASE WHEN Status = 'Paid' THEN Amount ELSE 0 END), 0) AS PaidAmount FROM dbo.Fees");
            lblTotal.Text = Db.Int(totals, "Total").ToString();
            lblPendingAmount.Text = Ui.Money(Convert.ToDecimal(totals["PendingAmount"]));
            lblPaidAmount.Text = Ui.Money(Convert.ToDecimal(totals["PaidAmount"]));

            DataTable fees = Db.Table(@"SELECT f.FeeId, f.Description, f.Amount, f.DueDate, f.Status,
                u.FullName, u.EnrollmentNo FROM dbo.Fees f
                INNER JOIN dbo.Students s ON s.StudentId = f.StudentId
                INNER JOIN dbo.Users u ON u.UserId = s.UserId
                ORDER BY CASE WHEN f.Status = 'Pending' THEN 0 WHEN f.Status = 'Overdue' THEN 1 ELSE 2 END,
                f.DueDate, u.FullName");
            rptFees.DataSource = fees;
            rptFees.DataBind();
            trNone.Visible = fees.Rows.Count == 0;
        }

        protected void btnNewFee_Click(object sender, EventArgs e)
        {
            ClearForm();
            lblFormTitle.Text = "Add Fee";
            pnlFeeForm.Visible = true;
        }

        protected void btnSaveFee_Click(object sender, EventArgs e)
        {
            int studentId;
            decimal amount;
            DateTime dueDate;
            if (!int.TryParse(ddlStudent.SelectedValue, out studentId) || studentId == 0 ||
                String.IsNullOrWhiteSpace(txtDescription.Text) || !Decimal.TryParse(txtAmount.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount) || amount < 0 ||
                !DateTime.TryParse(txtDueDate.Text, out dueDate))
            {
                ShowMessage("Please select a student and enter a valid description, amount, and due date.", false);
                pnlFeeForm.Visible = true;
                return;
            }

            try
            {
                int feeId;
                if (!int.TryParse(hfFeeId.Value, out feeId) || feeId == 0)
                {
                    Db.Execute(@"INSERT INTO dbo.Fees (StudentId, Description, Amount, DueDate, PaidOn, Status)
                                 VALUES (@S, @D, @A, @Due, CASE WHEN @Status = 'Paid' THEN CONVERT(date, SYSDATETIME()) ELSE NULL END, @Status)",
                        Db.P("@S", studentId), Db.P("@D", txtDescription.Text.Trim()), Db.P("@A", amount), Db.P("@Due", dueDate.Date), Db.P("@Status", ddlStatus.SelectedValue));
                    ShowMessage("Fee record added successfully.", true);
                }
                else
                {
                    Db.Execute(@"UPDATE dbo.Fees SET StudentId=@S, Description=@D, Amount=@A, DueDate=@Due,
                                 Status=@Status, PaidOn=CASE WHEN @Status='Paid' THEN ISNULL(PaidOn, CONVERT(date, SYSDATETIME())) ELSE NULL END WHERE FeeId=@Id",
                        Db.P("@S", studentId), Db.P("@D", txtDescription.Text.Trim()), Db.P("@A", amount), Db.P("@Due", dueDate.Date), Db.P("@Status", ddlStatus.SelectedValue), Db.P("@Id", feeId));
                    ShowMessage("Fee record updated successfully.", true);
                }
                pnlFeeForm.Visible = false;
                BindFees();
            }
            catch (Exception ex) { ShowMessage("Could not save fee: " + ex.Message, false); }
        }

        protected void rptFees_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int feeId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out feeId)) return;
            try
            {
                if (e.CommandName == "DeleteFee")
                {
                    Db.Execute("DELETE FROM dbo.Fees WHERE FeeId = @Id", Db.P("@Id", feeId));
                    ShowMessage("Fee record deleted.", true);
                }
                else if (e.CommandName == "MarkPaid")
                {
                    Db.Execute("UPDATE dbo.Fees SET Status='Paid', PaidOn=CONVERT(date, SYSDATETIME()) WHERE FeeId=@Id", Db.P("@Id", feeId));
                    ShowMessage("Fee marked as paid.", true);
                }
                else if (e.CommandName == "EditFee")
                {
                    DataRow fee = Db.Row("SELECT * FROM dbo.Fees WHERE FeeId=@Id", Db.P("@Id", feeId));
                    if (fee != null)
                    {
                        hfFeeId.Value = feeId.ToString(); ddlStudent.SelectedValue = Convert.ToString(fee["StudentId"]);
                        txtDescription.Text = Convert.ToString(fee["Description"]); txtAmount.Text = Convert.ToDecimal(fee["Amount"]).ToString("0.00", CultureInfo.InvariantCulture);
                        txtDueDate.Text = Convert.ToDateTime(fee["DueDate"]).ToString("yyyy-MM-dd"); ddlStatus.SelectedValue = Convert.ToString(fee["Status"]);
                        lblFormTitle.Text = "Edit Fee"; pnlFeeForm.Visible = true; return;
                    }
                }
                BindFees();
            }
            catch (Exception ex) { ShowMessage("Could not update fee: " + ex.Message, false); }
        }

        protected void btnCancel_Click(object sender, EventArgs e) { ClearForm(); pnlFeeForm.Visible = false; }

        private void ClearForm() { hfFeeId.Value = ""; ddlStudent.SelectedIndex = 0; txtDescription.Text = ""; txtAmount.Text = ""; txtDueDate.Text = DateTime.Today.ToString("yyyy-MM-dd"); ddlStatus.SelectedValue = "Pending"; }
        private void ShowMessage(string text, bool success) { lblMessage.CssClass = success ? "msg success" : "msg error"; lblMessage.Text = text; }
    }
}
