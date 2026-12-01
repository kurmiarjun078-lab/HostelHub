using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HostelHub.Helpers;

namespace HostelHub.Account
{
    public partial class ForgotPassword : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            pnlReset.Visible = Convert.ToBoolean(ViewState["ResetRequested"] ?? false);
        }

        protected void btnSendCode_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string identity = txtIdentity.Text.Trim();
            try
            {
                DataRow user = Db.Row(
                    "SELECT UserId, Email FROM dbo.Users WHERE IsActive = 1 AND (Email = @Id OR EnrollmentNo = @Id)",
                    Db.P("@Id", identity));

                if (user != null)
                {
                    string code = GenerateCode();
                    string hash = HashCode(code);
                    int userId = Convert.ToInt32(user["UserId"]);
                    DateTime expires = DateTime.UtcNow.AddMinutes(15);

                    Db.Execute(
                        "DELETE FROM dbo.PasswordResetTokens WHERE UserId = @UserId AND UsedAt IS NULL",
                        Db.P("@UserId", userId));
                    Db.Execute(
                        @"INSERT INTO dbo.PasswordResetTokens (UserId, TokenHash, ExpiresAt)
                          VALUES (@UserId, @Hash, @ExpiresAt)",
                        Db.P("@UserId", userId), Db.P("@Hash", hash), Db.P("@ExpiresAt", expires));

                    SendResetEmail(Convert.ToString(user["Email"]), code);
                }

                ViewState["ResetRequested"] = true;
                pnlReset.Visible = true;
                ShowMessage("If an active account matches the details provided, a reset code has been sent to its registered email address.", false);
            }
            catch (Exception ex)
            {
                ShowMessage("We could not send the reset code. Please try again later.", true);
                System.Diagnostics.Trace.TraceError("Password reset request failed: " + ex);
            }
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string code = txtCode.Text.Trim();
            string password = txtNewPassword.Text;
            if (password.Length < 8 || !Regex.IsMatch(password, "[A-Za-z]") || !Regex.IsMatch(password, "[0-9]"))
            {
                ShowMessage("Password must be at least 8 characters with at least one letter and one number.", true);
                return;
            }

            try
            {
                DataRow token = Db.Row(
                    @"SELECT TOP 1 ResetTokenId, UserId
                      FROM dbo.PasswordResetTokens
                      WHERE TokenHash = @Hash AND UsedAt IS NULL AND ExpiresAt > @Now
                      ORDER BY CreatedAt DESC",
                    Db.P("@Hash", HashCode(code)), Db.P("@Now", DateTime.UtcNow));

                if (token == null)
                {
                    ShowMessage("The reset code is invalid or has expired.", true);
                    return;
                }

                string salt = PasswordHelper.GenerateSalt();
                string hash = PasswordHelper.Hash(password, salt);
                using (SqlConnection con = Db.GetConnection())
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        using (SqlCommand updateUser = Db.Cmd(con, tx,
                            "UPDATE dbo.Users SET PasswordHash = @PasswordHash, PasswordSalt = @PasswordSalt WHERE UserId = @UserId",
                            Db.P("@PasswordHash", hash), Db.P("@PasswordSalt", salt), Db.P("@UserId", token["UserId"])))
                        {
                            updateUser.ExecuteNonQuery();
                        }

                        using (SqlCommand useToken = Db.Cmd(con, tx,
                            "UPDATE dbo.PasswordResetTokens SET UsedAt = SYSDATETIME() WHERE ResetTokenId = @TokenId AND UsedAt IS NULL",
                            Db.P("@TokenId", token["ResetTokenId"])))
                        {
                            useToken.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                }

                ViewState["ResetRequested"] = false;
                pnlReset.Visible = false;
                ShowMessage("Password reset successfully. You can now log in with your new password.", false);
            }
            catch (Exception ex)
            {
                ShowMessage("We could not reset the password. Please try again later.", true);
                System.Diagnostics.Trace.TraceError("Password reset failed: " + ex);
            }
        }

        private static string GenerateCode()
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] bytes = new byte[4];
                rng.GetBytes(bytes);
                return (BitConverter.ToUInt32(bytes, 0) % 1000000).ToString("D6");
            }
        }

        private static string HashCode(string code)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(code));
                var builder = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash) builder.Append(value.ToString("x2"));
                return builder.ToString();
            }
        }

        private static void SendResetEmail(string recipient, string code)
        {
            string host = GetSetting("SmtpHost", "HOSTELHUB_SMTP_HOST");
            string user = GetSetting("SmtpUser", "HOSTELHUB_SMTP_USER");
            string from = ConfigurationManager.AppSettings["SmtpFrom"];
            if (String.IsNullOrWhiteSpace(from)) from = user;
            if (String.IsNullOrWhiteSpace(host) || String.IsNullOrWhiteSpace(user) || String.IsNullOrWhiteSpace(from))
                throw new ConfigurationErrorsException("Gmail SMTP host, user, and sender are required.");

            int port;
            int.TryParse(GetSetting("SmtpPort", "HOSTELHUB_SMTP_PORT"), out port);
            if (port == 0) port = 587;

            using (var client = new SmtpClient(host, port))
            using (var message = new MailMessage(from, recipient))
            {
                string password = GetSetting("SmtpPassword", "HOSTELHUB_SMTP_PASSWORD");
                if (String.IsNullOrWhiteSpace(password))
                    throw new ConfigurationErrorsException("Gmail App Password is required.");

                client.EnableSsl = !String.Equals(GetSetting("SmtpEnableSsl", "HOSTELHUB_SMTP_SSL"), "false", StringComparison.OrdinalIgnoreCase);
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(user, password);
                message.Subject = "HostelHub password reset code";
                message.Body = "Your HostelHub password reset code is " + code + ". It expires in 15 minutes.";
                client.Send(message);
            }
        }

        private static string GetSetting(string appSettingName, string environmentName)
        {
            string value = Environment.GetEnvironmentVariable(environmentName);
            return String.IsNullOrWhiteSpace(value) ? ConfigurationManager.AppSettings[appSettingName] : value;
        }

        private void ShowMessage(string text, bool error)
        {
            lblMessage.CssClass = error ? "msg error" : "msg success";
            lblMessage.Text = text;
        }
    }
}