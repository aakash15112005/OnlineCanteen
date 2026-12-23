using System;
using System.Data;
using System.Text;

/// <summary>Home page for guests and employees (admins go to their dashboard).</summary>
public partial class HomePage : PublicPage
{
    public string OrderNowUrl { get; set; }
    private int uid;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (Session["UserId"] != null && (string)Session["UserType"] == "Admin") Response.Redirect("~/Admin/Dashboard.aspx");
        uid = Session["UserId"] == null ? 0 : (int)Session["UserId"];
        bool member = uid > 0;

        OrderNowUrl = ResolveUrl("~/Menu.aspx?cat=" + Canteen.CurrentCategoryId());

        int h = Canteen.IstNow().Hour;
        string part = h < 12 ? "Good morning" : (h < 17 ? "Good afternoon" : "Good evening");
        if (member)
        {
            string name = (string)Session["FullName"] ?? "";
            string first = name.Trim().Split(' ')[0];
            litHello.Text = part + ", " + Ui.E(first) + " \U0001F44B";
            litHeadline.Text = "What would you like to <em>eat today?</em>";
        }
        else
        {
            litHello.Text = "Welcome to the company canteen";
            litHeadline.Text = "Hungry? <em>Skip the queue.</em>";
        }

        BindMeal();
        BindCategories();
        if (member) BindAgain();
        BindPopular();
        BindSpecial();
        BindReco(member);
        BindInfo();
    }

    // ---------- current meal availability
    private void BindMeal()
    {
        TimeSpan now = Canteen.IstNow().TimeOfDay;
        DataTable s = Db.Table(
            @"SELECT CategoryName, StartTime, EndTime, IsEnabled,
                     CASE WHEN @n >= StartTime AND @n < EndTime AND IsEnabled=1 THEN 1 ELSE 0 END AS IsNow
              FROM Category WHERE IsEnabled=1 ORDER BY StartTime", Db.P("@n", now));
        string text = "";
        foreach (DataRow r in s.Rows)
        {
            if (Convert.ToInt32(r["IsNow"]) == 1)
            {
                text = "<span class='pill'><i class='fa-solid fa-circle' style='font-size:.5rem'></i> Now serving</span> <span>" + Ui.E(r["CategoryName"]) +
                       " &middot; until " + ((TimeSpan)r["EndTime"]).ToString(@"hh\:mm") + "</span>";
                break;
            }
        }
        if (text == "")
        {
            foreach (DataRow r in s.Rows)
            {
                if (Convert.ToBoolean(r["IsEnabled"]) && (TimeSpan)r["StartTime"] > now)
                {
                    text = "<span class='pill'><i class='fa-regular fa-clock'></i> Next meal</span> <span>" + Ui.E(r["CategoryName"]) +
                           " at " + ((TimeSpan)r["StartTime"]).ToString(@"hh\:mm") + " &middot; you can pre-order now</span>";
                    break;
                }
            }
        }
        if (text == "") text = "<span class='pill'><i class='fa-regular fa-moon'></i> Closed for today</span> <span>Pre-order for tomorrow</span>";
        litMeal.Text = text;
    }

    // ---------- categories
    private string Tile(string url, string label, string pic)
    {
        return "<a class='cat-tile' href='" + ResolveUrl(url) + "'><img src='" + ResolveUrl(pic) + "' alt='' loading='lazy' width='72' height='72' /><span>" + Ui.E(label) + "</span></a>";
    }

    private void BindCategories()
    {
        StringBuilder sb = new StringBuilder();
        DataTable cats = Db.Table("SELECT CategoryId, CategoryName FROM Category WHERE IsEnabled=1 ORDER BY StartTime");
        foreach (DataRow r in cats.Rows)
            sb.Append(Tile("~/Menu.aspx?cat=" + r["CategoryId"], (string)r["CategoryName"], Ui.CategoryImage((string)r["CategoryName"])));
        litCats.Text = sb.ToString();
    }

    // ---------- food sections
    private const string FromFood =
        @" FROM FoodItem f JOIN Category c ON c.CategoryId = f.CategoryId
           LEFT JOIN Favourite fv ON fv.FoodId = f.FoodId AND fv.UserId = @u ";
    private const string IsFav = ", CASE WHEN fv.UserId IS NULL THEN 0 ELSE 1 END AS IsFav ";

    private string Section(string title, string sub, string linkUrl, string linkText, DataTable t)
    {
        if (t.Rows.Count == 0) return "";
        StringBuilder sb = new StringBuilder("<section class='section'><div class='section-head'><div><h2>" + title + "</h2><p>" + sub + "</p></div>");
        if (linkUrl != null) sb.Append("<a class='link-more' href='" + ResolveUrl(linkUrl) + "'>" + linkText + " <i class='fa-solid fa-arrow-right'></i></a>");
        sb.Append("</div><div class='food-grid'>");
        for (int i = 0; i < t.Rows.Count; i++) sb.Append(Ui.FoodCard(t.Rows[i], uid > 0, i));
        sb.Append("</div></section>");
        return sb.ToString();
    }

    private void BindAgain()
    {
        DataTable t = Db.Table(
            "SELECT TOP 4 " + Ui.FoodCols + IsFav + FromFood +
            @" JOIN (SELECT oi.FoodId, MAX(o.OrderDate) AS Last FROM OrderItem oi JOIN [Order] o ON o.OrderId = oi.OrderId
                      WHERE o.UserId=@u AND o.OrderStatus<>'Cancelled' GROUP BY oi.FoodId) r ON r.FoodId = f.FoodId
               WHERE f.IsVeg = 1 AND f.IsAvailable = 1 AND c.IsEnabled=1 AND ISNULL(f.Collection,'') NOT IN ('Beverages','Desserts','Healthy','Combos') ORDER BY r.Last DESC", Db.P("@u", uid));
        litAgain.Text = Section("Order again", "Your recently ordered items", "~/MyOrders.aspx", "My orders", t);
    }

    private void BindPopular()
    {
        DataTable t = Db.Table(
            "SELECT TOP 8 " + Ui.FoodCols + IsFav + FromFood +
            @" LEFT JOIN (SELECT oi.FoodId, SUM(oi.Quantity) AS Qty FROM OrderItem oi JOIN [Order] o ON o.OrderId = oi.OrderId
                          WHERE o.OrderStatus<>'Cancelled' GROUP BY oi.FoodId) s ON s.FoodId = f.FoodId
               WHERE f.IsVeg = 1 AND f.IsAvailable = 1 AND c.IsEnabled=1 AND ISNULL(f.Collection,'') NOT IN ('Beverages','Desserts','Healthy','Combos')
               ORDER BY ISNULL(s.Qty,0) DESC, f.Rating DESC, f.FoodName", Db.P("@u", uid));
        litPopular.Text = Section("Popular food", "Most ordered and highly rated in our canteen", "~/Menu.aspx", "See full menu", t);
    }

    private void BindReco(bool member)
    {
        DataTable t = Db.Table(
            "SELECT TOP 4 " + Ui.FoodCols + IsFav + FromFood +
            @" WHERE f.IsVeg = 1 AND f.IsAvailable = 1 AND c.IsEnabled=1 AND ISNULL(f.Collection,'') NOT IN ('Beverages','Desserts','Healthy','Combos')
                 AND f.FoodId NOT IN (SELECT oi.FoodId FROM OrderItem oi JOIN [Order] o ON o.OrderId = oi.OrderId WHERE o.UserId=@u)
               ORDER BY CASE WHEN f.CategoryId IN (
                        SELECT TOP 2 f2.CategoryId FROM OrderItem oi2 JOIN [Order] o2 ON o2.OrderId = oi2.OrderId JOIN FoodItem f2 ON f2.FoodId = oi2.FoodId
                        WHERE o2.UserId=@u GROUP BY f2.CategoryId ORDER BY SUM(oi2.Quantity) DESC) THEN 0 ELSE 1 END,
                        f.Rating DESC, f.FoodName", Db.P("@u", uid));
        litReco.Text = member
            ? Section("Recommended for you", "Based on what you like to order", "~/Menu.aspx", "Explore more", t)
            : Section("Top rated picks", "Fresh favourites from the canteen kitchen", "~/Menu.aspx", "Explore more", t);
    }

    // ---------- today's special
    private void BindSpecial()
    {
        DataTable t = Db.Table(
            "SELECT TOP 1 " + Ui.FoodCols + FromFood.Replace("LEFT JOIN Favourite fv ON fv.FoodId = f.FoodId AND fv.UserId = @u", "") +
            " WHERE f.IsVeg = 1 AND f.IsAvailable = 1 AND c.IsEnabled=1 AND ISNULL(f.Collection,'') NOT IN ('Beverages','Desserts','Healthy','Combos') AND f.IsSpecial = 1 ORDER BY CHECKSUM(f.FoodId, CAST(GETDATE() AS DATE))");
        if (t.Rows.Count == 0) { litSpecial.Text = ""; return; }
        DataRow r = t.Rows[0];
        DataTable cp = Db.Table(
            @"SELECT TOP 1 Code, Description FROM Coupon WHERE IsActive=1
                AND (ValidFrom IS NULL OR ValidFrom <= CAST(GETDATE() AS DATE)) AND (ValidTo IS NULL OR ValidTo >= CAST(GETDATE() AS DATE))
              ORDER BY DiscountValue DESC");
        StringBuilder sb = new StringBuilder("<section class='section'><div class='special reveal'><div><span class='tagline'><i class='fa-solid fa-fire'></i> Today&rsquo;s special</span>");
        sb.Append("<h2>" + Ui.E(r["FoodName"]) + "</h2><p>" + Ui.E(r["Description"]) + "</p>");
        sb.Append("<p><b style='font-size:1.4rem;color:#fff'>\u20B9" + Ui.Money(r["Price"]) + "</b> &nbsp;&middot;&nbsp; " + Convert.ToInt32(r["PrepMinutes"]) + " min &nbsp;&middot;&nbsp; \u2605 " + Convert.ToDecimal(r["Rating"]).ToString("0.0") + "</p>");
        if (cp.Rows.Count > 0) sb.Append("<p>Use code <b>" + Ui.E(cp.Rows[0]["Code"]) + "</b> at checkout.</p>");
        sb.Append("<div class='hero-cta'>");
        if (uid > 0) sb.Append("<button type='button' class='btn js-add' data-food='" + r["FoodId"] + "'><i class='fa-solid fa-plus'></i> Add to cart</button>");
        else sb.Append("<a class='btn' href='" + ResolveUrl("~/Login.aspx") + "'><i class='fa-solid fa-plus'></i> Log in to order</a>");
        sb.Append("<a class='btn btn-dark' href='" + ResolveUrl("~/Offers.aspx") + "'>All offers</a></div></div>");
        sb.Append("<div class='special-art'><img src='" + ResolveUrl(Canteen.FoodImage(r["Image"])) + "' alt='" + Ui.E(r["FoodName"]) + "' width='250' height='188' /></div></div></section>");
        litSpecial.Text = sb.ToString();
    }

    // ---------- canteen information
    private void BindInfo()
    {
        DataTable s = Db.Table("SELECT CategoryName, StartTime, EndTime FROM Category WHERE IsEnabled=1 ORDER BY StartTime");
        StringBuilder meals = new StringBuilder();
        string timing = "";
        foreach (DataRow r in s.Rows)
        {
            if (meals.Length > 0) meals.Append(", ");
            meals.Append(Ui.E(r["CategoryName"]));
        }
        if (s.Rows.Count > 0)
            timing = ((TimeSpan)s.Rows[0]["StartTime"]).ToString(@"hh\:mm") + " &ndash; " + ((TimeSpan)s.Rows[s.Rows.Count - 1]["EndTime"]).ToString(@"hh\:mm") + " (daily)";
        litTiming.Text = timing;
        litMeals.Text = meals.ToString();
        litLoc.Text = Ui.E(Ui.Setting("CanteenLocation", "Ground floor, Main building"));
        litContact.Text = Ui.E(Ui.Setting("CanteenPhone", "Ext. 100")) + "<br /><small>" + Ui.E(Ui.Setting("CanteenEmail", "canteen@company.com")) + "</small>";
    }
}
