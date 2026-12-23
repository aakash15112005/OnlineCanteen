using System;

public partial class ResetPasswordPage : PublicPage
{
    private const string Valid = "ResetTokenHash=@t AND ResetTokenExpires > GETDATE() AND IsActive = 1";

    private string TokenHash
    {
        get { return Tokens.Sha256(Request.QueryString["token"]); }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        Response.AppendHeader("Referrer-Policy", "no-referrer");   // keep the token out of referrers
        if (!IsPostBack && Db.Scalar("SELECT 1 FROM UserLogin WHERE " + Valid, Db.P("@t", TokenHash)) == null) Invalid();
    }

    protected void btnReset_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        string error = Security.PasswordError(txtPassword.Text);
        if (error == null && txtPassword.Text != txtConfirm.Text) error = "Passwords do not match.";
        if (error != null) { Msg(lblMsg, error, false); return; }

        // one statement: the link can be used only once
        int rows = Db.Exec(
            @"UPDATE UserLogin SET PasswordHash=@h, ResetTokenHash=NULL, ResetTokenExpires=NULL,
                     MustChangePassword=0, FailedAttempts=0, LockoutUntil=NULL WHERE " + Valid,
            Db.P("@h", Security.HashPassword(txtPassword.Text)), Db.P("@t", TokenHash));
        if (rows != 1) { Invalid(); return; }

        Auth.SignOut(Context);
        Response.Redirect("~/Login.aspx?reset=1");
    }

    private void Invalid()
    {
        phForm.Visible = false;
        lnkAgain.Visible = true;
        Msg(lblMsg, "This reset link is invalid, already used or expired.", false);
    }
}
