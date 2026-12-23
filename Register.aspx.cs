using System;
using System.Data.SqlClient;

public partial class RegisterForm : PublicPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        phGoogle.Visible = GoogleAuth.ClientId.Length > 0;
        lblGoogleHint.Visible = !phGoogle.Visible && Request.IsLocal;
    }

    protected void btnGoogle_Click(object sender, EventArgs e)
    {
        int uid;
        string error = GoogleAuth.SignIn(Context, hidCredential.Value, out uid);
        hidCredential.Value = "";
        if (error != null) { Msg(lblMsg, Server.HtmlEncode(error), false); return; }
        Response.Redirect(Accounts.HomeUrl(Context, Request.QueryString["ReturnUrl"]));
    }

    protected void btnRegister_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        string email = txtEmail.Text.Trim();

        string pwError = Security.PasswordError(txtPassword.Text);
        if (pwError != null) { Msg(lblMsg, pwError, false); return; }

        if (Db.Scalar("SELECT 1 FROM UserLogin WHERE Email=@e", Db.P("@e", email)) != null)
        {
            Msg(lblMsg, "This email is already registered.", false);
            return;
        }

        try
        {
            Accounts.Create(email, Security.HashPassword(txtPassword.Text), txtName.Text.Trim(), txtPhone.Text.Trim(), null);
        }
        catch (SqlException ex)
        {
            if (!Db.IsDuplicate(ex)) throw;
            // two people registering the same e-mail at the same moment
            Msg(lblMsg, "This email is already registered.", false);
            return;
        }
        Response.Redirect("~/Login.aspx?registered=1");
    }
}
