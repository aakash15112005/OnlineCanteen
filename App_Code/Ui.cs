using System;
using System.Configuration;
using System.Data;
using System.Text;
using System.Web;

/// <summary>Small helpers that build the shared pieces of HTML (food cards, status pills, settings).</summary>
public static class Ui
{
    /// <summary>Columns every food query must return for FoodCard(). The query needs: FoodItem f JOIN Category c.</summary>
    public const string FoodCols =
        "f.FoodId, f.FoodName, f.Description, f.Price, f.Image, f.IsAvailable, f.IsVeg, f.PrepMinutes, f.Rating, f.Collection, f.IsSpecial, f.AvailabilityType, c.CategoryName, c.StartTime, c.EndTime, c.IsEnabled AS CategoryEnabled";

    public static string E(object o)
    {
        return HttpUtility.HtmlEncode(o == null || o == DBNull.Value ? "" : o.ToString());
    }

    public static string U(string virtualPath)
    {
        return VirtualPathUtility.ToAbsolute(virtualPath);
    }

    public static string Money(object o)
    {
        return Convert.ToDecimal(o).ToString("0.##");
    }

    /// <summary>Canteen details shown on the home and about pages (edit them in Web.config, appSettings).</summary>
    public static string Setting(string key, string fallback)
    {
        string v = ConfigurationManager.AppSettings[key];
        return string.IsNullOrEmpty(v) ? fallback : v;
    }

    /// <summary>One food card. Buttons are wired by Content/ocps.js (Api.ashx), so adding to cart / favourites needs no page reload.</summary>
    public static string FoodCard(DataRow r, bool loggedIn, int index)
    {
        int id = Convert.ToInt32(r["FoodId"]);
        bool avail = Canteen.IsFoodOrderableRow(r);
        bool manuallyAvailable = Convert.ToBoolean(r["IsAvailable"]);
        string availabilityType = Convert.ToString(r["AvailabilityType"]);
        bool allDay = string.Equals(availabilityType, "AllDay", StringComparison.OrdinalIgnoreCase);
        bool veg = (bool)r["IsVeg"];
        bool fav = r.Table.Columns.Contains("IsFav") && Convert.ToInt32(r["IsFav"]) == 1;
        string name = E(r["FoodName"]);
        string login = U("~/Login.aspx") + "?ReturnUrl=" + HttpUtility.UrlEncode(HttpContext.Current.Request.RawUrl);

        StringBuilder sb = new StringBuilder();
        sb.Append("<article class='food-card reveal").Append(avail ? "" : " soldout").Append("' data-food-card='").Append(id)
          .Append("' data-availability-type='").Append(E(availabilityType)).Append("' style='--i:").Append(index % 8).Append("'>");
        sb.Append("<div class='fc-media sk'>");
        sb.Append("<img class='sk-img' src='").Append(U(Canteen.FoodImage(r["Image"]))).Append("' alt='").Append(name).Append("' loading='lazy' width='600' height='450' />");
        sb.Append("<span class='veg-dot ").Append(veg ? "veg" : "nonveg").Append("' title='").Append(veg ? "Vegetarian" : "Non-vegetarian").Append("'><i></i></span>");
        if (r["IsSpecial"] != DBNull.Value && (bool)r["IsSpecial"] && avail) sb.Append("<span class='fc-tag'><i class='fa-solid fa-fire'></i> Special</span>");
        if (loggedIn)
            sb.Append("<button type='button' class='fc-fav js-fav").Append(fav ? " on" : "").Append("' data-food='").Append(id)
              .Append("' aria-label='Favourite' aria-pressed='").Append(fav ? "true" : "false").Append("'><i class='fa-solid fa-heart'></i></button>");
        else
            sb.Append("<a class='fc-fav' href='").Append(login).Append("' aria-label='Log in to save favourites'><i class='fa-solid fa-heart'></i></a>");
        sb.Append("</div><div class='fc-body'>");
        sb.Append("<h3 class='fc-name'>").Append(name).Append("</h3>");
        sb.Append("<p class='fc-desc'>").Append(E(r["Description"])).Append("</p>");
        sb.Append("<div class='fc-meta'><span class='rate'><i class='fa-solid fa-star'></i> ").Append(Convert.ToDecimal(r["Rating"]).ToString("0.0")).Append("</span>");
        sb.Append("<span><i class='fa-regular fa-clock'></i> ").Append(Convert.ToInt32(r["PrepMinutes"])).Append(" min</span>");
        sb.Append("<span class='slot'>").Append(E(r["CategoryName"])).Append("</span></div>");
        sb.Append("<div class='small mt-1 availability-note'>");
        if (!manuallyAvailable) sb.Append("<span class='text-danger'>Temporarily unavailable</span>");
        else if (allDay) sb.Append("<span class='text-success'>Available all day</span>");
        else if (avail) sb.Append("<span class='text-success'>Available now</span>");
        else if (!Convert.ToBoolean(r["CategoryEnabled"])) sb.Append("<span class='text-muted'>Category ordering disabled</span>");
        else
        {
            TimeSpan now = Canteen.IstNow().TimeOfDay, start = (TimeSpan)r["StartTime"];
            string opening = now < start ? "Opens today at " : "Opens tomorrow at ";
            DateTime date = Canteen.IstNow().Date.Add(start).AddDays(now < start ? 0 : 1);
            sb.Append("<span class='text-muted'>").Append(opening).Append(date.ToString("h:mm tt")).Append(" IST</span>");
        }
        sb.Append("</div>");
        sb.Append("<div class='fc-foot'><span class='fc-price'>\u20B9").Append(Money(r["Price"])).Append("</span>");
        if (loggedIn)
            sb.Append("<button type='button' class='btn-add js-add' data-food='").Append(id).Append("'")
              .Append(avail ? "" : " disabled='disabled'").Append("><i class='fa-solid fa-plus'></i><span>")
              .Append(avail ? "Add" : (manuallyAvailable ? "Closed" : "Unavailable")).Append("</span></button>");
        else if (!avail)
            sb.Append("<span class='pill pill-off'>").Append(manuallyAvailable ? "Closed now" : "Unavailable").Append("</span>");
        else
            sb.Append("<a class='btn-add' href='").Append(login).Append("'><i class='fa-solid fa-plus'></i><span>Add</span></a>");
        sb.Append("</div></div></article>");
        return sb.ToString();
    }


    /// <summary>The order progress bar (Order Placed -> Preparing -> Ready for Pickup -> Completed).</summary>
    public static string Progress(string status)
    {
        if (status == "Cancelled")
            return "<div class='progress-steps'><div class='st cancel now done'><div class='dot'><i class='fa-solid fa-xmark'></i></div>Order cancelled</div></div>";
        string[] steps = new string[] { "Pending", "Preparing", "Ready", "Collected" };
        string[] labels = new string[] { "Order Placed", "Preparing", "Ready for Pickup", "Completed" };
        string[] icons = new string[] { "fa-hourglass-half", "fa-fire", "fa-bell", "fa-bag-shopping" };
        int cur = Array.IndexOf(steps, status);
        StringBuilder sb = new StringBuilder("<div class='progress-steps'>");
        for (int i = 0; i < steps.Length; i++)
            sb.Append("<div class='st" + (i < cur ? " done" : (i == cur ? " done now" : "")) + "'><div class='dot'><i class='fa-solid " + icons[i] + "'></i></div>" + labels[i] + "</div>");
        return sb.Append("</div>").ToString();
    }

    /// <summary>Order status as a coloured pill with the employee-facing name.</summary>
    public static string StatusPill(string status)
    {
        return "<span class='badge " + Canteen.BadgeClass(status) + "'>" + E(Canteen.StatusLabel(status)) + "</span>";
    }

    /// <summary>Category tile picture for a meal slot / collection name (falls back to a generic tile).</summary>
    public static string CategoryImage(string name)
    {
        string n = (name ?? "").ToLower().Replace(" food", "").Replace("special ", "").Trim();
        string[] known = new string[] { "breakfast", "lunch", "dinner", "snacks" };
        return Array.IndexOf(known, n) >= 0 ? "~/Images/Categories/" + n + ".svg" : "~/Images/Categories/lunch.svg";
    }
}
