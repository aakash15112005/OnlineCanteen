using System;

public partial class LogoutPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        Auth.SignOut(Context);
        Response.Redirect("~/Login.aspx");
    }
}
