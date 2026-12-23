using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;

/// <summary>
/// Login state helpers.
/// Besides the ASP.NET session, a second random token is stored in a separate HttpOnly cookie (OC_AUTH).
/// Both must match, so a stolen/forced session id alone is useless (protects against session fixation).
/// The session also has an idle timeout and an absolute timeout. Background polling (the .ashx handlers)
/// does NOT count as activity, so a forgotten browser tab cannot keep a session alive forever.
/// </summary>
public static class Auth
{
    public const string CookieName = "OC_AUTH";
    public const int IdleMinutes = 30;
    public const int AbsoluteHours = 8;

    public static void SignIn(HttpContext ctx, int userId, string userType, string fullName, bool mustChangePassword)
    {
        HttpSessionState s = ctx.Session;
        s.Clear();
        string token = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        s["UserId"] = userId;
        s["UserType"] = userType;
        s["FullName"] = fullName;
        s["AuthToken"] = token;
        s["LoginTime"] = DateTime.UtcNow;
        s["LastActivity"] = DateTime.UtcNow;
        s["MustChange"] = mustChangePassword;

        HttpCookie c = new HttpCookie(CookieName, token);
        c.HttpOnly = true;
        c.Secure = ctx.Request.IsSecureConnection;
        c.Path = ctx.Request.ApplicationPath;
        ctx.Response.Cookies.Add(c);
    }

    public const string RememberCookie = "OC_REMEMBER";
    public const int RememberDays = 30;
    private const string RememberPurpose = "OCPS.RememberMe.v1";

    /// <summary>Stores an encrypted, signed "keep me logged in" cookie. It stops working when the password changes.</summary>
    public static void Remember(HttpContext ctx, int userId, string passwordHash)
    {
        string data = userId + "|" + DateTime.UtcNow.AddDays(RememberDays).Ticks + "|" + Tokens.Sha256(passwordHash);
        byte[] sealedData = MachineKey.Protect(Encoding.UTF8.GetBytes(data), RememberPurpose);
        SetRememberCookie(ctx, HttpServerUtility.UrlTokenEncode(sealedData), DateTime.UtcNow.AddDays(RememberDays));
    }

    public static void Forget(HttpContext ctx)
    {
        if (ctx.Request.Cookies[RememberCookie] != null) SetRememberCookie(ctx, "", DateTime.UtcNow.AddDays(-1));
    }

    private static void SetRememberCookie(HttpContext ctx, string value, DateTime expires)
    {
        HttpCookie c = new HttpCookie(RememberCookie, value);
        c.HttpOnly = true;
        c.Secure = ctx.Request.IsSecureConnection;
        c.Path = ctx.Request.ApplicationPath;
        c.Expires = expires;
        ctx.Response.Cookies.Add(c);
    }

    /// <summary>Signs the user in again from the remember-me cookie. False when there is no usable cookie.</summary>
    public static bool TryRestore(HttpContext ctx)
    {
        HttpCookie c = ctx.Request.Cookies[RememberCookie];
        if (ctx.Session == null || c == null || string.IsNullOrEmpty(c.Value)) return false;
        try
        {
            byte[] raw = MachineKey.Unprotect(HttpServerUtility.UrlTokenDecode(c.Value), RememberPurpose);
            string[] p = Encoding.UTF8.GetString(raw).Split('|');
            if (p.Length == 3 && long.Parse(p[1]) > DateTime.UtcNow.Ticks)
            {
                DataRow r = Accounts.ById(int.Parse(p[0]));
                if (r != null && (bool)r["IsActive"] && Tokens.Sha256((string)r["PasswordHash"]) == p[2])
                {
                    Accounts.StartSession(ctx, r);
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write("Remember-me cookie rejected: " + ex.Message);
        }
        Forget(ctx);
        return false;
    }

    public static void SignOut(HttpContext ctx)
    {
        Forget(ctx);
        EndSession(ctx);
    }

    /// <summary>Ends an expired/invalid session but keeps the remember-me cookie.</summary>
    public static void EndSession(HttpContext ctx)
    {
        if (ctx.Session != null)
        {
            ctx.Session.Clear();
            ctx.Session.Abandon();
        }
        HttpCookie c = new HttpCookie(CookieName, "");
        c.Expires = DateTime.UtcNow.AddDays(-1);
        c.Path = ctx.Request.ApplicationPath;
        ctx.Response.Cookies.Add(c);
    }

    /// <param name="touch">true = this request counts as user activity (pages). false = background polling.</param>
    /// <param name="checkDb">true = also make sure the account still exists and is active.</param>
    public static bool IsValid(HttpContext ctx, bool touch, bool checkDb)
    {
        HttpSessionState s = ctx.Session;
        if (s == null || s["UserId"] == null) return false;

        HttpCookie c = ctx.Request.Cookies[CookieName];
        string token = s["AuthToken"] as string;
        if (c == null || token == null || c.Value != token) return false;

        if (!(s["LoginTime"] is DateTime) || !(s["LastActivity"] is DateTime)) return false;
        DateTime now = DateTime.UtcNow;
        if (now - (DateTime)s["LoginTime"] > TimeSpan.FromHours(AbsoluteHours)) return false;
        if (now - (DateTime)s["LastActivity"] > TimeSpan.FromMinutes(IdleMinutes)) return false;

        if (checkDb)
        {
            object active = Db.Scalar("SELECT IsActive FROM UserLogin WHERE UserId=@u", Db.P("@u", (int)s["UserId"]));
            if (active == null || !(bool)active) return false;
        }
        if (touch) s["LastActivity"] = now;
        return true;
    }
}
