using System;
using System.Data;

public partial class ForgotPasswordPage : PublicPage
{
    // one reset mail per account every this many seconds
    private const int CooldownSeconds = 60;

    protected void btnSend_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        string email = txtEmail.Text.Trim();
        try
        {
            DataRow r = Accounts.ByEmail(email);
            if (r == null)
            {
                Log.Write("Forgot password: no account with email " + email);
            }
            else if (!(bool)r["IsActive"])
            {
                Log.Write("Forgot password: account is not active: " + email);
            }
            else
            {
                int uid = (int)r["UserId"];

                // seconds since the last request, measured by the database itself (null = never requested)
                object since = Db.Scalar("SELECT DATEDIFF(SECOND, ResetRequestedAt, GETDATE()) FROM UserLogin WHERE UserId=@u", Db.P("@u", uid));
                // a negative value means the stored time is in the "future" (clock/time-zone mismatch): do not block then
                if (since != null && Convert.ToInt64(since) < 0)
                    Log.Write("Forgot password: stored request time is " + (-Convert.ToInt64(since)) + " second(s) in the future, ignoring it: " + email);
                if (since != null && Convert.ToInt64(since) >= 0 && Convert.ToInt64(since) < CooldownSeconds)
                {
                    Log.Write("Forgot password: skipped, last request was " + since + " second(s) ago (limit " + CooldownSeconds + "): " + email);
                }
                else
                {
                    string token = Tokens.NewToken();
                    // only the hash is stored
                    Db.Exec(
                        @"UPDATE UserLogin SET ResetTokenHash=@h, ResetTokenExpires=DATEADD(MINUTE, @m, GETDATE()), ResetRequestedAt=GETDATE()
                          WHERE UserId=@u",
                        Db.P("@h", Tokens.Sha256(token)), Db.P("@m", Mailer.ResetMinutes), Db.P("@u", uid));
                    Log.Write("Forgot password: token saved, sending mail to " + email);

                    if (!Mailer.SendReset(Context, (string)r["Email"], token))
                    {
                        // mail failed: allow trying again immediately (the reason is in the previous log line)
                        Db.Exec("UPDATE UserLogin SET ResetRequestedAt=NULL WHERE UserId=@u", Db.P("@u", uid));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write("Forgot password: unexpected error for " + email + ": " + ex);
        }
        // same answer for unknown addresses, so accounts cannot be discovered
        Msg(lblMsg, "If that email is registered, a reset link has been sent. It expires in " + Mailer.ResetMinutes + " minutes.", true);
    }
}
