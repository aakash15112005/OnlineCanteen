using System;
using System.Data;
using System.Text.RegularExpressions;

// Used by employees and admins: profile details and password change.
public partial class ProfilePage : LoginPage
{
    private bool MustChange
    {
        get { return Session["MustChange"] is bool && (bool)Session["MustChange"]; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        bool employee = UserType != "Admin";
        pnlEmp.Visible = employee;
        pnlLinks.Visible = employee;
        if (IsPostBack) return;
        DataTable t = Db.Table(
            @"SELECT u.Email, d.FullName, d.PhoneNumber, d.Department, d.Building, d.[Floor] AS Fl, d.DeskNo
              FROM UserLogin u LEFT JOIN UserDetails d ON d.UserId=u.UserId WHERE u.UserId=@u",
            Db.P("@u", UserId));
        if (t.Rows.Count > 0)
        {
            DataRow r = t.Rows[0];
            txtEmail.Text = (string)r["Email"];
            txtName.Text = Str(r["FullName"]);
            txtPhone.Text = Str(r["PhoneNumber"]);
            txtDept.Text = Str(r["Department"]);
            txtBuilding.Text = Str(r["Building"]);
            txtFloor.Text = Str(r["Fl"]);
            txtDesk.Text = Str(r["DeskNo"]);
            litHeadName.Text = Server.HtmlEncode(txtName.Text);
            litHeadMail.Text = Server.HtmlEncode(txtEmail.Text);
            litInitial.Text = Server.HtmlEncode(txtName.Text.Length > 0 ? txtName.Text.Substring(0, 1).ToUpper() : "U");
        }
        if (employee) litFavCount.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM Favourite WHERE UserId=@u", Db.P("@u", UserId)));
        if (MustChange) Msg(lblPwd, "For your security you must set a new password before you can continue.", false);
    }

    private static string Str(object o)
    {
        return o == DBNull.Value ? "" : (string)o;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        string name = txtName.Text.Trim();
        string phone = txtPhone.Text.Trim();
        if (!Regex.IsMatch(phone, @"^[0-9+ \-]{7,15}$")) { Msg(lblMsg, "Enter a valid phone number.", false); return; }
        bool employee = UserType != "Admin";
        string dept = employee ? txtDept.Text.Trim() : null, building = employee ? txtBuilding.Text.Trim() : null;
        string floor = employee ? txtFloor.Text.Trim() : null, desk = employee ? txtDesk.Text.Trim() : null;
        Db.Exec(@"IF EXISTS (SELECT 1 FROM UserDetails WHERE UserId=@u)
                      UPDATE UserDetails SET FullName=@n, PhoneNumber=@p,
                             Department = CASE WHEN @emp = 1 THEN @dep ELSE Department END,
                             Building   = CASE WHEN @emp = 1 THEN @bld ELSE Building END,
                             [Floor]    = CASE WHEN @emp = 1 THEN @flr ELSE [Floor] END,
                             DeskNo     = CASE WHEN @emp = 1 THEN @dsk ELSE DeskNo END
                       WHERE UserId=@u
                  ELSE INSERT INTO UserDetails (UserId, FullName, PhoneNumber, Department, Building, [Floor], DeskNo) VALUES (@u, @n, @p, @dep, @bld, @flr, @dsk)",
            Db.P("@u", UserId), Db.P("@n", name), Db.P("@p", phone), Db.P("@emp", employee ? 1 : 0),
            Db.P("@dep", dept), Db.P("@bld", building), Db.P("@flr", floor), Db.P("@dsk", desk));
        Session["FullName"] = name;
        litHeadName.Text = Server.HtmlEncode(name);
        litHeadMail.Text = Server.HtmlEncode(txtEmail.Text);
        litInitial.Text = Server.HtmlEncode(name.Substring(0, 1).ToUpper());
        if (employee) litFavCount.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM Favourite WHERE UserId=@u", Db.P("@u", UserId)));
        Msg(lblMsg, "Profile saved.", true);
    }

    protected void btnPwd_Click(object sender, EventArgs e)
    {
        string stored = (string)Db.Scalar("SELECT PasswordHash FROM UserLogin WHERE UserId=@u", Db.P("@u", UserId));
        if (!Security.Verify(txtOld.Text, stored)) { Msg(lblPwd, "Current password is wrong.", false); return; }
        string err = Security.PasswordError(txtNew.Text);
        if (err != null) { Msg(lblPwd, err, false); return; }
        if (txtNew.Text != txtConfirm.Text) { Msg(lblPwd, "New password and confirmation do not match.", false); return; }
        if (txtNew.Text == txtOld.Text) { Msg(lblPwd, "The new password must be different from the current one.", false); return; }

        Db.Exec("UPDATE UserLogin SET PasswordHash=@h, MustChangePassword=0, FailedAttempts=0, LockoutUntil=NULL WHERE UserId=@u",
            Db.P("@h", Security.HashPassword(txtNew.Text)), Db.P("@u", UserId));

        bool wasForced = MustChange;
        Session["MustChange"] = false;
        if (wasForced) Response.Redirect("~/Default.aspx");      // goes to the menu / admin dashboard
        Msg(lblPwd, "Password changed.", true);
    }
}
