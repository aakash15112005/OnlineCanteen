using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;

/// <summary>Account queries shared by the login, register, Google and password reset pages.</summary>
public static class Accounts
{
    private const string Select =
        @"SELECT u.UserId, u.Email, u.PasswordHash, u.UserType, u.IsActive, u.MustChangePassword, u.GoogleSubject, d.FullName
            FROM UserLogin u LEFT JOIN UserDetails d ON d.UserId = u.UserId ";

    private static DataRow First(string where, SqlParameter p)
    {
        DataTable t = Db.Table(Select + where, p);
        return t.Rows.Count == 0 ? null : t.Rows[0];
    }

    public static DataRow ById(int id) { return First("WHERE u.UserId=@v", Db.P("@v", id)); }
    public static DataRow ByEmail(string email) { return First("WHERE u.Email=@v", Db.P("@v", email)); }
    public static DataRow ByGoogle(string subject) { return First("WHERE u.GoogleSubject=@v", Db.P("@v", subject)); }

    /// <summary>Creates an Employee account (both tables in one transaction). Returns the new UserId.</summary>
    public static int Create(string email, string passwordHash, string fullName, string phone, string googleSubject)
    {
        using (SqlConnection c = Db.Open())
        using (SqlTransaction tx = c.BeginTransaction())
        {
            int uid = Convert.ToInt32(Db.Scalar(c, tx,
                @"INSERT INTO UserLogin (Email, PasswordHash, UserType, RegistrationDate, GoogleSubject)
                  VALUES (@e, @p, 'Employee', GETDATE(), @g); SELECT SCOPE_IDENTITY();",
                Db.P("@e", email), Db.P("@p", passwordHash), Db.P("@g", googleSubject)));
            Db.Exec(c, tx, "INSERT INTO UserDetails (UserId, FullName, PhoneNumber) VALUES (@u, @n, @p)",
                Db.P("@u", uid), Db.P("@n", fullName), Db.P("@p", phone));
            tx.Commit();   // disposing without Commit rolls back
            return uid;
        }
    }

    /// <summary>Same session keys as before; also records the login time.</summary>
    public static void StartSession(HttpContext ctx, DataRow r)
    {
        int uid = (int)r["UserId"];
        Db.Exec("UPDATE UserLogin SET LastLoginDate = GETDATE(), FailedAttempts = 0, LockoutUntil = NULL WHERE UserId=@u", Db.P("@u", uid));
        string name = r["FullName"] == DBNull.Value ? (string)r["Email"] : (string)r["FullName"];
        Auth.SignIn(ctx, uid, (string)r["UserType"], name, (bool)r["MustChangePassword"]);
    }

    /// <summary>Where a signed-in user goes: forced password change, then ReturnUrl, then the role's home page.</summary>
    public static string HomeUrl(HttpContext ctx, string returnUrl)
    {
        if (ctx.Session["MustChange"] is bool && (bool)ctx.Session["MustChange"]) return "~/Profile.aspx";
        if (IsLocalUrl(returnUrl)) return returnUrl;
        return (ctx.Session["UserType"] as string) == "Admin" ? "~/Admin/Dashboard.aspx" : "~/Menu.aspx";
    }

    /// <summary>Only a path on this site is accepted. "//host" and "/\\host" are treated as external by browsers.</summary>
    public static bool IsLocalUrl(string url)
    {
        if (string.IsNullOrEmpty(url) || url[0] != '/') return false;
        if (url.Length == 1) return true;
        if (url[1] == '/' || url[1] == '\\') return false;
        foreach (char ch in url) if (ch < ' ') return false;
        return true;
    }
}
