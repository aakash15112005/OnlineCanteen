using System;
using System.Web.UI.WebControls;

public partial class AdminUsers : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    private void Bind()
    {
        rptUsers.DataSource = Db.Table(
            @"SELECT u.UserId, u.Email, u.UserType, u.IsActive, u.RegistrationDate, u.LastLoginDate, d.FullName, d.PhoneNumber
              FROM UserLogin u LEFT JOIN UserDetails d ON d.UserId = u.UserId ORDER BY u.UserType, d.FullName");
        rptUsers.DataBind();
    }

    protected void rptUsers_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int userId = int.Parse((string)e.CommandArgument);
        if (e.CommandName == "Toggle")
        {
            Db.Exec("UPDATE UserLogin SET IsActive = 1 - IsActive WHERE UserId=@u AND UserType='Employee'", Db.P("@u", userId));
        }
        else if (e.CommandName == "Reset")
        {
            // for an employee who forgot the password: a temporary one that must be changed at the next login
            string temp = Security.TempPassword();
            int n = Db.Exec(
                @"UPDATE UserLogin SET PasswordHash=@h, MustChangePassword=1, FailedAttempts=0, LockoutUntil=NULL
                  WHERE UserId=@u AND UserType='Employee'",
                Db.P("@h", Security.HashPassword(temp)), Db.P("@u", userId));
            if (n > 0)
                Msg(lblMsg, "Temporary password: <strong>" + temp + "</strong> &ndash; tell it to the employee. They must choose a new password at the next login.", true);
        }
        Bind();
    }
}
