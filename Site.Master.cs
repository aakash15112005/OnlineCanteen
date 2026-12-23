using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI;

/// <summary>
/// Builds the page frame: desktop navbar, mobile top bar + fixed bottom tabs (employee / guest),
/// or the sidebar dashboard shell (admin). The pages only fill the "Body" placeholder.
/// </summary>
public partial class SiteMaster : MasterPage
{
    private string page;

    protected void Page_Load(object sender, EventArgs e)
    {
        page = System.IO.Path.GetFileName(Request.Path).ToLower();
        object uid = Session["UserId"];
        string type = Session["UserType"] as string;

        bodyTag.Attributes["data-api"] = ResolveUrl("~/Api.ashx");
        bodyTag.Attributes["data-menu"] = ResolveUrl("~/Menu.aspx");
        bodyTag.Attributes["data-login"] = ResolveUrl("~/Login.aspx?expired=1");
        bodyTag.Attributes["data-fallback"] = ResolveUrl("~/Content/no-image.svg");
        if (page == "menu.aspx" && Request.QueryString["fav"] == "1") bodyTag.Attributes["data-page"] = "favs";
        Page.Title = TitleFor(page);

        if (uid != null && type == "Admin") BuildAdmin();
        else if (uid != null) BuildEmployee((int)uid);
        else BuildGuest();
    }

    // ------------------------------------------------------------------ titles
    private static string TitleFor(string p)
    {
        string t;
        switch (p)
        {
            case "default.aspx": t = "Home"; break;
            case "menu.aspx": t = "Explore Menu"; break;
            case "cart.aspx": t = "My Cart"; break;
            case "checkout.aspx": t = "Checkout"; break;
            case "myorders.aspx": t = "My Orders"; break;
            case "orderdetails.aspx": t = "Order Details"; break;
            case "ordersuccess.aspx": t = "Order Confirmed"; break;
            case "offers.aspx": t = "Offers"; break;
            case "about.aspx": t = "About Us"; break;
            case "profile.aspx": t = "My Profile"; break;
            case "login.aspx": t = "Login"; break;
            case "register.aspx": t = "Register"; break;
            case "dashboard.aspx": t = "Dashboard"; break;
            case "orders.aspx": t = "Manage Orders"; break;
            case "tokens.aspx": t = "Tokens"; break;
            case "payments.aspx": t = "Payments"; break;
            case "fooditems.aspx": t = "Food Items"; break;
            case "categories.aspx": t = "Categories"; break;
            case "users.aspx": t = "Employees"; break;
            case "reports.aspx": t = "Reports"; break;
            default: t = null; break;
        }
        return t == null ? "OCPS - Online Pre-Order Canteen" : t + " | OCPS";
    }

    private string PageTitle()
    {
        string t = TitleFor(page);
        int i = t.IndexOf(" | OCPS");
        return i > 0 ? t.Substring(0, i) : "OCPS";
    }

    // ------------------------------------------------------------------ small html helpers
    private string Brand()
    {
        return "<a class='brand' href='" + ResolveUrl("~/Default.aspx") + "'><img src='" + ResolveUrl("~/Images/Logo/logo.svg") + "' alt='' />" +
               "<span>OCPS<small>" + Ui.E(Ui.Setting("CanteenName", "Orbit Tech Canteen")) + "</small></span></a>";
    }

    private string NavLink(string url, string text, string icon, bool active)
    {
        return "<li><a href='" + ResolveUrl("~/" + url) + "'" + (active ? " class='active'" : "") + "><i class='fa-solid " + icon + "'></i>" + text + "</a></li>";
    }

    private string Tab(string url, string text, string icon, bool active, string extra)
    {
        return "<a href='" + ResolveUrl("~/" + url) + "' class='" + (active ? "active " : "") + (extra != null && extra.Length > 0 ? "js-cart-target" : "") + "'><i class='fa-solid " + icon + "'></i><span>" + text + "</span>" + (extra ?? "") + "</a>";
    }

    private static string Ago(DateTime t)
    {
        TimeSpan s = DateTime.Now - t;
        if (s.TotalMinutes < 1) return "just now";
        if (s.TotalMinutes < 60) return (int)s.TotalMinutes + " min ago";
        if (s.TotalHours < 24) return (int)s.TotalHours + " h ago";
        return t.ToString("dd MMM, HH:mm");
    }

    private string CenterLinks(bool member)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append(NavLink("Default.aspx", "Home", "fa-house", page == "default.aspx"));
        if (member)
        {
            sb.Append(NavLink("Menu.aspx", "Explore Menu", "fa-utensils", page == "menu.aspx"));
            sb.Append(NavLink("MyOrders.aspx", "My Orders", "fa-receipt", page == "myorders.aspx" || page == "orderdetails.aspx" || page == "ordersuccess.aspx"));
        }
        sb.Append(NavLink("Offers.aspx", "Offers", "fa-tags", page == "offers.aspx"));
        sb.Append(NavLink("About.aspx", "About Us", "fa-circle-info", page == "about.aspx"));
        return sb.ToString();
    }

    // ------------------------------------------------------------------ guest
    private void BuildGuest()
    {
        StringBuilder h = new StringBuilder();
        h.Append("<header class='topnav'><div class='container-ocps topnav-in'>").Append(Brand());
        h.Append("<ul class='nav-center'>").Append(CenterLinks(false)).Append("</ul>");
        h.Append("<div class='nav-right ms-auto ms-lg-0'>");
        h.Append("<a class='btn btn-outline-primary btn-sm btn-nav' href='" + ResolveUrl("~/Login.aspx") + "'>Login</a>");
        h.Append("<a class='btn btn-primary btn-sm btn-nav' href='" + ResolveUrl("~/Register.aspx") + "'>Sign up</a>");
        h.Append("</div></div></header>");
        litHeader.Text = h.ToString();
        litWrapStart.Text = "<main><div class='container-ocps'>";
        litWrapEnd.Text = "</div></main>" + Footer();
    }

    private string Footer()
    {
        return "<footer class='site-foot'><div class='container-ocps f-in'><span>&copy; " + DateTime.Now.Year + " Orbit Tech &middot; Online Pre-Order Canteen System</span>" +
               "<span><a href='" + ResolveUrl("~/About.aspx") + "'>About</a> &nbsp;&middot;&nbsp; <a href='" + ResolveUrl("~/Offers.aspx") + "'>Offers</a></span></div></footer>";
    }

    // ------------------------------------------------------------------ employee
    private void BuildEmployee(int uid)
    {
        bodyTag.Attributes["class"] = "has-tabs";
        string name = (string)Session["FullName"] ?? "";
        string initial = name.Length > 0 ? name.Substring(0, 1).ToUpper() : "U";

        DataTable c = Db.Table(
            @"SELECT (SELECT ISNULL(SUM(Quantity),0) FROM Cart WHERE UserId=@u) AS CartN,
                     (SELECT COUNT(*) FROM Notification WHERE UserId=@u AND IsRead=0) AS Unread,
                     (SELECT COUNT(*) FROM UserDetails WHERE UserId=@u AND (Department IS NULL OR Department=N'')) AS NeedsProfile", Db.P("@u", uid));
        int cartN = Convert.ToInt32(c.Rows[0]["CartN"]);
        int unread = Convert.ToInt32(c.Rows[0]["Unread"]);
        bool needsProfile = Convert.ToInt32(c.Rows[0]["NeedsProfile"]) > 0;
        DataTable notes = Db.Table("SELECT TOP 6 Message, Link, IsRead, CreatedDate FROM Notification WHERE UserId=@u ORDER BY NotificationId DESC", Db.P("@u", uid));

        StringBuilder h = new StringBuilder();
        h.Append("<header class='topnav'><div class='container-ocps topnav-in'>").Append(Brand());
        h.Append("<ul class='nav-center'>").Append(CenterLinks(true)).Append("</ul>");
        h.Append("<div class='nav-right ms-auto ms-lg-0'>");
        h.Append("<button type='button' class='ic-btn desk-only js-search-toggle' aria-label='Search'><i class='fa-solid fa-magnifying-glass'></i></button>");

        // notifications
        h.Append("<div class='dd' data-notif='1'><button type='button' class='ic-btn' data-dd-toggle aria-label='Notifications'><i class='fa-regular fa-bell'></i>" +
                 "<span class='badge-dot js-notif-count' data-n='" + unread + "'>" + unread + "</span></button>");
        h.Append("<div class='dd-menu notif-menu'><div class='dd-head'><b>Notifications</b><small>Order updates appear here</small></div>");
        if (notes.Rows.Count == 0) h.Append("<div class='notif-empty'><i class='fa-regular fa-bell-slash fa-lg mb-2 d-block'></i>No notifications yet</div>");
        foreach (DataRow r in notes.Rows)
        {
            string link = r["Link"] == DBNull.Value ? "MyOrders.aspx" : (string)r["Link"];
            h.Append("<a class='notif-item" + ((bool)r["IsRead"] ? "" : " unread") + "' href='" + ResolveUrl("~/" + link) + "'>" + Ui.E(r["Message"]) +
                     "<small>" + Ago((DateTime)r["CreatedDate"]) + "</small></a>");
        }
        h.Append("</div></div>");

        // cart (desktop; phones use the bottom tab)
        h.Append("<a class='ic-btn desk-only js-cart-target' href='" + ResolveUrl("~/Cart.aspx") + "' aria-label='Cart'><i class='fa-solid fa-bag-shopping'></i>" +
                 "<span class='badge-dot js-cart-count' data-n='" + cartN + "'>" + cartN + "</span></a>");

        // profile
        h.Append("<div class='dd'><button type='button' class='avatar border-0' data-dd-toggle aria-label='Profile menu'>" + Ui.E(initial) + "</button>");
        h.Append("<div class='dd-menu'><div class='dd-head'><b>" + Ui.E(name) + "</b><small>Employee</small></div>" +
                 "<a class='item' href='" + ResolveUrl("~/Profile.aspx") + "'><i class='fa-regular fa-user'></i>My profile</a>" +
                 "<a class='item' href='" + ResolveUrl("~/MyOrders.aspx") + "'><i class='fa-solid fa-receipt'></i>My orders</a>" +
                 "<a class='item' href='" + ResolveUrl("~/Menu.aspx?fav=1") + "'><i class='fa-regular fa-heart'></i>Favourite foods</a>" +
                 "<a class='item' href='" + ResolveUrl("~/Logout.aspx") + "' data-no-fade><i class='fa-solid fa-right-from-bracket'></i>Logout</a></div></div>");
        h.Append("</div></div>");

        // desktop search drop-down
        h.Append("<div class='search-pop' id='searchPop'><div class='container-ocps'><div class='search-box'>" +
                 "<i class='fa-solid fa-magnifying-glass s-ic'></i><input type='search' data-base='" + ResolveUrl("~/Menu.aspx") + "' placeholder='Search food or category...' autocomplete='off' aria-label='Search food' />" +
                 "<button type='button' class='s-clear' aria-label='Clear'><i class='fa-solid fa-xmark'></i></button><div class='suggest'></div></div></div></div>");
        h.Append("</header>");
        litHeader.Text = h.ToString();

        litWrapStart.Text = "<main><div class='container-ocps'>";
        litWrapEnd.Text = "</div></main>" + Footer();

        // first-time profile reminder
        if (needsProfile && page != "profile.aspx" && page != "ordersuccess.aspx")
            litNag.Text = "<div class='nag'><i class='fa-solid fa-id-badge lead'></i><span>Complete your profile (department, building, floor and desk) so the canteen knows where you sit. " +
                          "<a href='" + ResolveUrl("~/Profile.aspx") + "'><b>Update now</b></a></span><button type='button' class='nag-x' aria-label='Dismiss'><i class='fa-solid fa-xmark'></i></button></div>";

        // mobile bottom tabs
        StringBuilder t = new StringBuilder("<nav class='m-tabs' aria-label='Main'>");
        t.Append(Tab("Default.aspx", "Home", "fa-house", page == "default.aspx" || page == "offers.aspx" || page == "about.aspx", null));
        t.Append(Tab("Menu.aspx", "Explore", "fa-compass", page == "menu.aspx", null));
        t.Append(Tab("Cart.aspx", "Cart", "fa-bag-shopping", page == "cart.aspx" || page == "checkout.aspx", "<span class='badge-dot js-cart-count' data-n='" + cartN + "'>" + cartN + "</span>"));
        t.Append(Tab("MyOrders.aspx", "Orders", "fa-receipt", page == "myorders.aspx" || page == "orderdetails.aspx" || page == "ordersuccess.aspx", null));
        t.Append(Tab("Profile.aspx", "Profile", "fa-user", page == "profile.aspx", null));
        t.Append("</nav>");
        litTabs.Text = t.ToString();
    }

    // ------------------------------------------------------------------ admin
    private string Side(string url, string text, string icon)
    {
        string file = System.IO.Path.GetFileName(url).ToLower();
        bool active = file == page || (page == "orderdetails.aspx" && file == "orders.aspx");
        return "<a class='sl" + (active ? " active" : "") + "' href='" + ResolveUrl("~/" + url) + "'><i class='fa-solid " + icon + "'></i>" + text + "</a>";
    }

    private void BuildAdmin()
    {
        bodyTag.Attributes["class"] = "is-admin";
        string name = (string)Session["FullName"] ?? "Admin";
        StringBuilder s = new StringBuilder("<div class='admin-shell'><aside class='sidebar'>");
        s.Append(Brand());
        s.Append("<div class='side-title'>Overview</div>");
        s.Append(Side("Admin/Dashboard.aspx", "Dashboard", "fa-gauge-high"));
        s.Append("<div class='side-title'>Canteen</div>");
        s.Append(Side("Admin/Orders.aspx", "Orders", "fa-receipt"));
        s.Append(Side("Admin/Tokens.aspx", "Tokens", "fa-ticket"));
        s.Append(Side("Admin/Payments.aspx", "Payments", "fa-wallet"));
        s.Append("<div class='side-title'>Menu</div>");
        s.Append(Side("Admin/FoodItems.aspx", "Food Items", "fa-utensils"));
        s.Append(Side("Admin/Categories.aspx", "Categories", "fa-layer-group"));
        s.Append(Side("Admin/Offers.aspx", "Offers & Coupons", "fa-tags"));
        s.Append("<div class='side-title'>People &amp; Insights</div>");
        s.Append(Side("Admin/Users.aspx", "Employees", "fa-users"));
        s.Append(Side("Admin/Reports.aspx", "Reports", "fa-chart-line"));
        s.Append("<div class='side-foot'>");
        s.Append(Side("Profile.aspx", "Change Password", "fa-key"));
        s.Append("<a class='sl' href='" + ResolveUrl("~/Logout.aspx") + "' data-no-fade><i class='fa-solid fa-right-from-bracket'></i>Logout</a>");
        s.Append("</div></aside><div class='admin-body'>");
        s.Append("<div class='admin-top'><button type='button' class='ic-btn menu-btn' aria-label='Menu'><i class='fa-solid fa-bars'></i></button>" +
                 "<span class='ttl'>" + Ui.E(PageTitle()) + "</span><span class='sp'></span>" +
                 "<span class='d-none d-sm-inline text-muted fw-semibold'>" + Ui.E(name) + "</span>" +
                 "<a class='avatar' href='" + ResolveUrl("~/Profile.aspx") + "' aria-label='Profile'>" + Ui.E(name.Length > 0 ? name.Substring(0, 1).ToUpper() : "A") + "</a></div>");
        s.Append("<div class='admin-main'>");
        litHeader.Text = s.ToString();
        litWrapStart.Text = "";
        litWrapEnd.Text = "</div></div></div><div class='scrim'></div>";
    }
}
