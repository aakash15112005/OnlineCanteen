using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web;

/// <summary>Explore Menu: search + meal-slot / collection filters + veg / favourites / sort. Adding to cart and favourites happens through Api.ashx.</summary>
public partial class MenuPage : EmployeePage
{
    public string Q = "";
    public string SearchBase = "";
    private int cat;
    private string col = "", sort = "";
    private bool veg, fav;


    protected void Page_Load(object sender, EventArgs e)
    {
        Q = (Request.QueryString["q"] ?? "").Trim();
        if (Q.Length > 40) Q = Q.Substring(0, 40);
        int.TryParse(Request.QueryString["cat"], out cat);
        col = Request.QueryString["col"] ?? "";
        col = ""; // Removed legacy collections.
        if (col != "") cat = 0;
        if (cat > 0 && Db.Scalar("SELECT 1 FROM Category WHERE CategoryId=@c AND IsEnabled=1", Db.P("@c", cat)) == null) cat = 0;   // unknown slot -> show everything
        veg = Request.QueryString["veg"] == "1";
        fav = Request.QueryString["fav"] == "1";
        sort = Request.QueryString["sort"] ?? "";
        if (sort != "rating" && sort != "plow" && sort != "phigh") sort = "";

        SearchBase = Link("q", null);
        BindChips();
        BindGrid();
    }

    /// <summary>Current query string with one key changed (value null = removed). Picking a meal slot clears the collection and the other way round.</summary>
    private string Link(string key, string value)
    {
        Dictionary<string, string> p = new Dictionary<string, string>();
        if (Q != "") p["q"] = Q;
        if (cat > 0) p["cat"] = cat.ToString();
        if (col != "") p["col"] = col;
        if (veg) p["veg"] = "1";
        if (fav) p["fav"] = "1";
        if (sort != "") p["sort"] = sort;
        if (key == "cat") p.Remove("col");
        if (key == "col") p.Remove("cat");
        if (value == null) p.Remove(key); else p[key] = value;
        StringBuilder sb = new StringBuilder(ResolveUrl("~/Menu.aspx"));
        bool first = true;
        foreach (KeyValuePair<string, string> kv in p)
        {
            sb.Append(first ? '?' : '&').Append(kv.Key).Append('=').Append(HttpUtility.UrlEncode(kv.Value));
            first = false;
        }
        return Server.HtmlEncode(sb.ToString());
    }

    private string Chip(string href, string html, bool active)
    {
        return "<a class='chip" + (active ? " active" : "") + "' href='" + href + "'>" + html + "</a>";
    }

    private void BindChips()
    {
        int nowId = Canteen.CurrentCategoryId();
        StringBuilder sb = new StringBuilder();
        sb.Append(Chip(Link("cat", null), "<i class='fa-solid fa-border-all'></i> All", cat == 0 && col == ""));
        DataTable cats = Db.Table("SELECT CategoryId, CategoryName, StartTime, EndTime FROM Category WHERE IsEnabled=1 ORDER BY StartTime");
        foreach (DataRow r in cats.Rows)
        {
            int id = (int)r["CategoryId"];
            sb.Append(Chip(Link("cat", id.ToString()),
                (id == nowId ? "<span class='now' title='Serving now'></span>" : "") + Ui.E(r["CategoryName"]) +
                " <small>" + ((TimeSpan)r["StartTime"]).ToString(@"hh\:mm") + "</small>", cat == id));
        }
        litChips.Text = sb.ToString();

        StringBuilder f = new StringBuilder();
        f.Append(Chip(Link("fav", fav ? null : "1"), "<i class='fa-solid fa-heart'></i> Favourites", fav));
        f.Append(Chip(Link("sort", sort == "rating" ? null : "rating"), "<i class='fa-solid fa-star'></i> Top rated", sort == "rating"));
        f.Append(Chip(Link("sort", sort == "plow" ? null : "plow"), "Price: low to high", sort == "plow"));
        f.Append(Chip(Link("sort", sort == "phigh" ? null : "phigh"), "Price: high to low", sort == "phigh"));
        litFilters.Text = f.ToString();
    }

    private void BindGrid()
    {
        StringBuilder sql = new StringBuilder(
            "SELECT " + Ui.FoodCols + ", CASE WHEN fv.UserId IS NULL THEN 0 ELSE 1 END AS IsFav " +
            @"FROM FoodItem f JOIN Category c ON c.CategoryId = f.CategoryId
              LEFT JOIN Favourite fv ON fv.FoodId = f.FoodId AND fv.UserId = @u WHERE f.IsVeg=1 AND c.IsEnabled=1
              AND ISNULL(f.Collection,'') NOT IN ('Beverages','Desserts','Healthy','Combos')
              AND LOWER(ISNULL(c.CategoryName,'')) NOT IN ('beverages','desserts','healthy food','healthy','combos','special combos')");
        List<SqlParameter> ps = new List<SqlParameter>();
        ps.Add(Db.P("@u", UserId));
        if (cat > 0) { sql.Append(" AND f.CategoryId=@c"); ps.Add(Db.P("@c", cat)); }
        if (col != "") { sql.Append(" AND f.Collection=@col"); ps.Add(Db.P("@col", col)); }
        if (Q != "")
        {
            string esc = Q.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
            sql.Append(" AND (f.FoodName LIKE '%' + @q + '%' OR f.Description LIKE '%' + @q + '%' OR c.CategoryName LIKE @q + '%' OR f.Collection LIKE @q + '%')");
            ps.Add(Db.P("@q", esc));
        }
        if (veg) sql.Append(" AND f.IsVeg=1");
        if (fav) sql.Append(" AND fv.UserId IS NOT NULL");
        sql.Append(" ORDER BY CASE WHEN f.AvailabilityType='CategoryTiming' AND c.IsEnabled=1 AND @now >= c.StartTime AND @now < c.EndTime THEN 0 WHEN f.AvailabilityType='AllDay' THEN 1 ELSE 2 END, f.IsAvailable DESC, ");
        sql.Append(sort == "rating" ? "f.Rating DESC, f.FoodName" : sort == "plow" ? "f.Price ASC, f.FoodName" : sort == "phigh" ? "f.Price DESC, f.FoodName" : "c.StartTime, f.FoodName");
        ps.Add(Db.P("@now", Canteen.IstNow().TimeOfDay));

        DataTable t = Db.Table(sql.ToString(), ps.ToArray());
        StringBuilder grid = new StringBuilder();
        for (int i = 0; i < t.Rows.Count; i++) grid.Append(Ui.FoodCard(t.Rows[i], true, i));
        litGrid.Text = grid.ToString();
        pnlEmpty.Visible = t.Rows.Count == 0;

        string summary = t.Rows.Count + (t.Rows.Count == 1 ? " item" : " items");
        if (cat > 0)
        {
            DataTable slot = Db.Table("SELECT CategoryName, StartTime, EndTime FROM Category WHERE CategoryId=@c", Db.P("@c", cat));
            if (slot.Rows.Count > 0)
                summary = Ui.E(slot.Rows[0]["CategoryName"]) + " is served " + ((TimeSpan)slot.Rows[0]["StartTime"]).ToString(@"hh\:mm") + " - " +
                          ((TimeSpan)slot.Rows[0]["EndTime"]).ToString(@"hh\:mm") + ". Ordering is available only during this time. &middot; " + summary;
        }
        if (!Canteen.IsCanteenOpenNow())
            summary = "Canteen is closed. All food items are unavailable for ordering now. Ordering automatically opens daily at " +
                      Canteen.IstNow().Date.Add(Canteen.CanteenOpenTime).ToString("h:mm tt") + " IST. &middot; " + summary;
        else
            summary = "Canteen open until " + Canteen.IstNow().Date.Add(Canteen.CanteenCloseTime).ToString("h:mm tt") + " IST. &middot; " + summary;
        if (Q != "") summary += " for &ldquo;" + Ui.E(Q) + "&rdquo;";
        litSummary.Text = summary;
    }
}
