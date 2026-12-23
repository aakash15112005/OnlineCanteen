using System;
using System.Data;

public partial class LoginForm : PublicPage
{
    private const int MaxAttempts = 5;      // wrong passwords allowed in a row
    private const int LockMinutes = 15;     // lock time after that

    protected void Page_Load(object sender, EventArgs e)
    {
        Bootstrap.EnsureReady();            // creates the default admin / adds new columns as soon as the DB exists
        phGoogle.Visible = GoogleAuth.ClientId.Length > 0;
        lblGoogleHint.Visible = !phGoogle.Visible && Request.IsLocal;
        if (IsPostBack) return;
        if (Request.QueryString["expired"] == "1") Msg(lblMsg, "Your session has expired. Please log in again.", false);
        else if (Request.QueryString["registered"] == "1") Msg(lblMsg, "Account created. You can log in now.", true);
        else if (Request.QueryString["reset"] == "1") Msg(lblMsg, "Password changed. Log in with your new password.", true);
    }

    protected void btnLogin_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        const string bad = "Invalid email or password, or the account is temporarily locked after too many failed attempts.";
        string email = txtEmail.Text.Trim();

        DataTable t = Db.Table(
            @"SELECT u.UserId, u.PasswordHash, u.UserType, u.IsActive, u.MustChangePassword, d.FullName,
                     CASE WHEN u.LockoutUntil IS NOT NULL AND u.LockoutUntil > GETDATE() THEN 1 ELSE 0 END AS IsLocked
              FROM UserLogin u LEFT JOIN UserDetails d ON d.UserId = u.UserId WHERE u.Email = @e",
            Db.P("@e", email));

        if (t.Rows.Count == 0)
        {
            Security.BurnTime(txtPassword.Text);    // same response time as a wrong password
            Show(bad);
            return;
        }
        DataRow r = t.Rows[0];
        int uid = (int)r["UserId"];

        if (Convert.ToInt32(r["IsLocked"]) == 1)
        {
            Security.BurnTime(txtPassword.Text);
            Show(bad);
            return;
        }

        string stored = (string)r["PasswordHash"];
        if (!Security.Verify(txtPassword.Text, stored))
        {
            // after MaxAttempts wrong passwords the account is locked for LockMinutes
            Db.Exec(@"UPDATE UserLogin
                         SET FailedAttempts = CASE WHEN FailedAttempts + 1 >= @m THEN 0 ELSE FailedAttempts + 1 END,
                             LockoutUntil   = CASE WHEN FailedAttempts + 1 >= @m THEN DATEADD(MINUTE, @l, GETDATE()) ELSE LockoutUntil END
                       WHERE UserId=@u",
                Db.P("@m", MaxAttempts), Db.P("@l", LockMinutes), Db.P("@u", uid));
            Show(bad);
            return;
        }

        if (!(bool)r["IsActive"])
        {
            Show("This account has been deactivated. Please contact the canteen admin.");
            return;
        }

        // success: clear the failed-attempt counter, remember the login time and upgrade an old password hash if needed
        string newHash = Security.NeedsRehash(stored) ? Security.HashPassword(txtPassword.Text) : stored;
        Db.Exec("UPDATE UserLogin SET LastLoginDate = GETDATE(), FailedAttempts = 0, LockoutUntil = NULL, PasswordHash = @h WHERE UserId=@u",
            Db.P("@h", newHash), Db.P("@u", uid));

        string type = (string)r["UserType"];
        bool mustChange = (bool)r["MustChangePassword"];
        string name = r["FullName"] == DBNull.Value ? email : (string)r["FullName"];
        Auth.SignIn(Context, uid, type, name, mustChange);
        if (chkRemember.Checked && !mustChange) Auth.Remember(Context, uid, newHash);
        else Auth.Forget(Context);

        Response.Redirect(Accounts.HomeUrl(Context, Request.QueryString["ReturnUrl"]));
    }

    protected void btnGoogle_Click(object sender, EventArgs e)
    {
        int uid;
        string error = GoogleAuth.SignIn(Context, hidCredential.Value, out uid);
        hidCredential.Value = "";
        if (error != null) { Msg(lblMsg, Server.HtmlEncode(error), false); return; }
        DataRow r = Accounts.ById(uid);
        if (chkRemember.Checked && !(bool)r["MustChangePassword"]) Auth.Remember(Context, uid, (string)r["PasswordHash"]);
        else Auth.Forget(Context);
        Response.Redirect(Accounts.HomeUrl(Context, Request.QueryString["ReturnUrl"]));
    }

    private void Show(string text)
    {
        Msg(lblMsg, Server.HtmlEncode(text), false);
    }
}
