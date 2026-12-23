using System;
using System.Web;
using System.Web.UI;

/// <summary>Base class for every page: no browser caching (Back button after logout shows nothing) + message helper.</summary>
public class BasePage : Page
{
    protected override void OnInit(EventArgs e)
    {
        Bootstrap.EnsureReady();   // cheap after the first success; upgrades an older database when the site is opened
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Response.Cache.SetNoStore();
        Response.Cache.SetExpires(DateTime.UtcNow.AddDays(-1));
        base.OnInit(e);
    }

    protected void Msg(System.Web.UI.WebControls.Label l, string text, bool ok)
    {
        l.Text = text;
        l.CssClass = ok ? "alert alert-success d-block" : "alert alert-danger d-block";
        l.Visible = true;
    }
}

/// <summary>Pages that anyone may open (home, login, register). A stale/expired login is cleared here.</summary>
public class PublicPage : BasePage
{
    protected override void OnInit(EventArgs e)
    {
        if (!Auth.IsValid(Context, false, false))
        {
            if (Auth.TryRestore(Context))
            {
                bool authPage = Request.Path.EndsWith("/Login.aspx", StringComparison.OrdinalIgnoreCase);
                Response.Redirect(authPage ? Accounts.HomeUrl(Context, Request.QueryString["ReturnUrl"]) : Request.RawUrl);
            }
            if (Session["UserId"] != null) Auth.EndSession(Context);
        }
        base.OnInit(e);
    }
}

/// <summary>Base class for pages that need a logged-in, still-active user.</summary>
public class LoginPage : BasePage
{
    public int UserId
    {
        get { return Session["UserId"] == null ? 0 : (int)Session["UserId"]; }
    }
    public string UserType
    {
        get { return Session["UserType"] == null ? "" : (string)Session["UserType"]; }
    }

    protected override void OnInit(EventArgs e)
    {
        if (!Auth.IsValid(Context, true, true))
        {
            if (!Auth.IsValid(Context, false, true) && Auth.TryRestore(Context)) Response.Redirect(Request.RawUrl);
            bool hadSession = Session["UserId"] != null;
            Auth.EndSession(Context);
            Response.Redirect("~/Login.aspx?" + (hadSession ? "expired=1&" : "") + "ReturnUrl=" + Server.UrlEncode(Request.RawUrl));
            return;
        }

        // protects every postback from cross-site request forgery
        ViewStateUserKey = Session.SessionID;

        // first login with a temporary/default password: only the Profile page (change password) is allowed
        if (Session["MustChange"] is bool && (bool)Session["MustChange"] &&
            !Request.Path.EndsWith("/Profile.aspx", StringComparison.OrdinalIgnoreCase))
        {
            Response.Redirect("~/Profile.aspx");
            return;
        }
        base.OnInit(e);
    }
}

/// <summary>Employee-only pages. Admins are sent to their dashboard.</summary>
public class EmployeePage : LoginPage
{
    protected override void OnInit(EventArgs e)
    {
        base.OnInit(e);
        if (UserType == "Admin") Response.Redirect("~/Admin/Dashboard.aspx");
    }
}

/// <summary>Admin-only pages.</summary>
public class AdminPage : LoginPage
{
    protected override void OnInit(EventArgs e)
    {
        base.OnInit(e);
        if (UserType != "Admin") Response.Redirect("~/Menu.aspx");
    }
}
