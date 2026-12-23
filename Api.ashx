<%@ WebHandler Language="C#" Class="ApiHandler" %>
using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Web.SessionState;
using System.Web.Script.Serialization;

/// <summary>
/// Small JSON API used by Content/ocps.js (add to cart, favourites, notifications, search suggestions).
/// Changes need: POST + the X-Requested-With header (a web page of another site cannot send it, so this also blocks cross-site requests)
/// + a valid employee login. Search suggestions are read-only and open to everyone.
/// </summary>
public class ApiHandler : IHttpHandler, IRequiresSessionState
{
    public void ProcessRequest(HttpContext ctx)
    {
        ctx.Response.ContentType = "application/json";
        ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        string action = (ctx.Request["action"] ?? "").ToLower();
        try
        {
            if (action == "suggest") { Suggest(ctx); return; }
            if (action == "availability" && ctx.Request.HttpMethod == "GET") { Availability(ctx); return; }
            if (action == "dashboard" && ctx.Request.HttpMethod == "GET") { DashboardStats(ctx); return; }

            if (ctx.Request.HttpMethod != "POST" || ctx.Request.Headers["X-Requested-With"] != "XMLHttpRequest")
            {
                Fail(ctx, 400, "Bad request.");
                return;
            }
            if (action == "orderstatus")
            {
                if (!Auth.IsValid(ctx, true, true) || (string)ctx.Session["UserType"] != "Admin")
                {
                    Fail(ctx, 401, "Admin login required.");
                    return;
                }
                int orderId;
                if (!int.TryParse(ctx.Request.Form["order"], out orderId) || orderId <= 0)
                {
                    Fail(ctx, 400, "Invalid order.");
                    return;
                }
                string statusError = Canteen.SetOrderStatus(orderId, ctx.Request.Form["status"] ?? "");
                if (statusError != null) { Fail(ctx, 409, statusError); return; }
                ctx.Response.Write("{\"ok\":true,\"msg\":\"Order status updated.\"}");
                return;
            }

            if (!Auth.IsValid(ctx, true, true) || (string)ctx.Session["UserType"] != "Employee")
            {
                Fail(ctx, 401, "Please log in again.");
                return;
            }
            int uid = (int)ctx.Session["UserId"];
            int food;
            int.TryParse(ctx.Request.Form["food"], out food);

            if (action == "cart")
            {
                int cartId, qty = 0;
                int.TryParse(ctx.Request.Form["cart"], out cartId);
                string op = (ctx.Request.Form["op"] ?? "").ToLowerInvariant();
                if (cartId <= 0 || (op != "remove" && op != "inc" && op != "dec")) { Fail(ctx, 400, "Invalid cart action."); return; }
                DataTable current = Db.Table(
                    @"SELECT ct.CartId, ct.Quantity, f.FoodId, f.Price, f.IsAvailable, f.AvailabilityType,
                             c.IsEnabled AS CategoryEnabled, c.StartTime, c.EndTime
                      FROM Cart ct JOIN FoodItem f ON f.FoodId=ct.FoodId
                      JOIN Category c ON c.CategoryId=f.CategoryId
                      WHERE ct.CartId=@c AND ct.UserId=@u", Db.P("@c", cartId), Db.P("@u", uid));
                if (current.Rows.Count == 0) { Fail(ctx, 404, "Cart item not found."); return; }
                DataRow cr = current.Rows[0];
                bool canOrder = Canteen.IsFoodOrderableRow(cr);
                if (op == "remove")
                    Db.Exec("DELETE FROM Cart WHERE CartId=@c AND UserId=@u", Db.P("@c", cartId), Db.P("@u", uid));
                else
                {
                    if (!canOrder) { Fail(ctx, 409, "This item is not orderable at the current time."); return; }
                    if (op == "inc")
                        Db.Exec("UPDATE Cart SET Quantity=CASE WHEN Quantity>=50 THEN 50 ELSE Quantity+1 END WHERE CartId=@c AND UserId=@u", Db.P("@c", cartId), Db.P("@u", uid));
                    else
                        Db.Exec(@"IF EXISTS(SELECT 1 FROM Cart WHERE CartId=@c AND UserId=@u AND Quantity>1)
                                  UPDATE Cart SET Quantity=Quantity-1 WHERE CartId=@c AND UserId=@u
                                  ELSE DELETE FROM Cart WHERE CartId=@c AND UserId=@u", Db.P("@c", cartId), Db.P("@u", uid));
                }
                DataTable remaining = Db.Table(
                    @"SELECT ct.CartId, ct.Quantity, f.Price, f.IsAvailable, f.AvailabilityType,
                             c.IsEnabled AS CategoryEnabled, c.StartTime, c.EndTime
                      FROM Cart ct JOIN FoodItem f ON f.FoodId=ct.FoodId
                      JOIN Category c ON c.CategoryId=f.CategoryId WHERE ct.UserId=@u", Db.P("@u", uid));
                decimal subtotal = 0; int count = 0, rowQty = 0; decimal rowAmount = 0;
                foreach (DataRow rr in remaining.Rows)
                {
                    if (!Canteen.IsFoodOrderableRow(rr)) continue;
                    int q = Convert.ToInt32(rr["Quantity"]); count += q;
                    subtotal += q * Convert.ToDecimal(rr["Price"]);
                    if (Convert.ToInt32(rr["CartId"]) == cartId) { rowQty = q; rowAmount = q * Convert.ToDecimal(rr["Price"]); }
                }
                ctx.Response.Write("{\"ok\":true,\"count\":" + count + ",\"subtotal\":\"" + subtotal.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                    "\",\"qty\":" + rowQty + ",\"amount\":\"" + rowAmount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                    "\",\"exists\":" + (rowQty > 0 ? "true" : "false") + ",\"msg\":\"Cart updated.\"}");
            }
            else if (action == "add")
            {
                if (food <= 0 || !Canteen.AddToCart(uid, food, 1)) { Fail(ctx, 409, "Sorry, this item is not available right now."); return; }
                object nm = Db.Scalar("SELECT FoodName FROM FoodItem WHERE FoodId=@f", Db.P("@f", food));
                ctx.Response.Write("{\"ok\":true,\"count\":" + Canteen.CartCount(uid) + ",\"msg\":\"" + J((nm == null ? "Item" : (string)nm) + " added to cart") + "\"}");
            }
            else if (action == "fav")
            {
                if (food <= 0) { Fail(ctx, 400, "Bad request."); return; }
                int state;
                try
                {
                    state = Convert.ToInt32(Db.Scalar(
                        @"IF EXISTS (SELECT 1 FROM Favourite WHERE UserId=@u AND FoodId=@f)
                          BEGIN DELETE FROM Favourite WHERE UserId=@u AND FoodId=@f; SELECT 0; END
                          ELSE IF EXISTS (SELECT 1 FROM FoodItem WHERE FoodId=@f)
                          BEGIN INSERT INTO Favourite (UserId, FoodId) VALUES (@u, @f); SELECT 1; END
                          ELSE SELECT -1;", Db.P("@u", uid), Db.P("@f", food)));
                }
                catch (SqlException ex)
                {
                    if (!Db.IsDuplicate(ex)) throw;
                    state = 1;       // a double click added it a moment ago
                }
                if (state < 0) { Fail(ctx, 404, "Item not found."); return; }
                ctx.Response.Write("{\"ok\":true,\"fav\":" + (state == 1 ? "true" : "false") + ",\"msg\":\"" + (state == 1 ? "Saved to favourites" : "Removed from favourites") + "\"}");
            }
            else if (action == "readnotif")
            {
                Db.Exec("UPDATE Notification SET IsRead=1 WHERE UserId=@u AND IsRead=0", Db.P("@u", uid));
                ctx.Response.Write("{\"ok\":true}");
            }
            else Fail(ctx, 400, "Unknown action.");
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            try
            {
                ctx.Response.Clear();
                ctx.Response.ContentType = "application/json";
                ctx.Response.TrySkipIisCustomErrors = true;
                ctx.Response.StatusCode = 500;
                ctx.Response.Write("{\"ok\":false,\"msg\":\"The request could not be completed. Check App_Data\\errors.log for the server-side cause.\"}");
            }
            catch { }
        }
    }



    private static void DashboardStats(HttpContext ctx)
    {
        if (!Auth.IsValid(ctx, true, true) || (string)ctx.Session["UserType"] != "Admin")
        {
            Fail(ctx, 401, "Admin login required.");
            return;
        }
        string sql = @"SELECT
            (SELECT COUNT(*) FROM [Order]) AS TotalOrders,
            (SELECT COUNT(*) FROM [Order] WHERE CAST(OrderDate AS DATE)=CAST(GETDATE() AS DATE)) AS TodayOrders,
            (SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Pending') AS PendingOrders,
            (SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Preparing') AS PreparingOrders,
            (SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Ready') AS ReadyOrders,
            (SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Collected') AS CompletedOrders,
            (SELECT COUNT(*) FROM UserLogin WHERE UserType='Employee') AS TotalUsers,
            (SELECT COUNT(*) FROM FoodItem) AS TotalFoods,
            (SELECT ISNULL(SUM(p.Amount),0) FROM Payment p JOIN [Order] o ON o.OrderId=p.OrderId
             WHERE p.PaymentStatus='Success' AND o.OrderStatus<>'Cancelled'
             AND CAST(o.OrderDate AS DATE)=CAST(GETDATE() AS DATE)) AS TodayRevenue,
            (SELECT ISNULL(SUM(p.Amount),0) FROM Payment p JOIN [Order] o ON o.OrderId=p.OrderId
             WHERE p.PaymentStatus='Success' AND o.OrderStatus<>'Cancelled'
             AND YEAR(o.OrderDate)=YEAR(GETDATE()) AND MONTH(o.OrderDate)=MONTH(GETDATE())) AS MonthRevenue";
        DataTable t = Db.Table(sql);
        DataRow r = t.Rows[0];
        var payload = new
        {
            ok = true,
            stats = new
            {
                total = Convert.ToInt32(r["TotalOrders"]),
                today = Convert.ToInt32(r["TodayOrders"]),
                pending = Convert.ToInt32(r["PendingOrders"]),
                preparing = Convert.ToInt32(r["PreparingOrders"]),
                ready = Convert.ToInt32(r["ReadyOrders"]),
                completed = Convert.ToInt32(r["CompletedOrders"]),
                users = Convert.ToInt32(r["TotalUsers"]),
                foods = Convert.ToInt32(r["TotalFoods"]),
                todayRevenue = Convert.ToDecimal(r["TodayRevenue"]),
                monthRevenue = Convert.ToDecimal(r["MonthRevenue"])
            }
        };
        ctx.Response.Write(new JavaScriptSerializer().Serialize(payload));
    }

    private static void Availability(HttpContext ctx)
    {
        string raw = ctx.Request.QueryString["ids"] ?? "";
        string[] parts = raw.Split(',');
        List<int> ids = new List<int>();
        List<SqlParameter> parameters = new List<SqlParameter>();
        StringBuilder inList = new StringBuilder();
        foreach (string part in parts)
        {
            int id;
            if (!int.TryParse(part, out id) || id <= 0 || ids.Contains(id)) continue;
            string parameter = "@f" + ids.Count;
            if (inList.Length > 0) inList.Append(',');
            inList.Append(parameter);
            ids.Add(id);
            parameters.Add(Db.P(parameter, id));
            if (ids.Count >= 100) break;
        }

        DataTable rows = new DataTable();
        if (ids.Count > 0)
            rows = Db.Table(
                @"SELECT f.FoodId, f.IsAvailable, f.AvailabilityType, c.IsEnabled AS CategoryEnabled,
                         c.StartTime, c.EndTime, c.CategoryName
                  FROM FoodItem f JOIN Category c ON c.CategoryId=f.CategoryId
                  WHERE f.FoodId IN (" + inList + ")", parameters.ToArray());

        StringBuilder sb = new StringBuilder("{\"ok\":true,\"items\":[");
        for (int i = 0; i < rows.Rows.Count; i++)
        {
            DataRow r = rows.Rows[i];
            bool available = Canteen.IsFoodOrderableRow(r);
            string reason = "";
            if (!Convert.ToBoolean(r["IsAvailable"])) reason = "This item is currently unavailable.";
            else if (!string.Equals(Convert.ToString(r["AvailabilityType"]), "AllDay", StringComparison.OrdinalIgnoreCase))
            {
                if (!Convert.ToBoolean(r["CategoryEnabled"])) reason = Convert.ToString(r["CategoryName"]) + " ordering is disabled.";
                else if (!available)
                {
                    TimeSpan now = Canteen.IstNow().TimeOfDay, start = (TimeSpan)r["StartTime"];
                    DateTime opens = Canteen.IstNow().Date.Add(start).AddDays(now < start ? 0 : 1);
                    reason = Convert.ToString(r["CategoryName"]) + " is closed. Opens " + opens.ToString("h:mm tt") + (now < start ? " today" : " tomorrow") + " IST.";
                }
            }
            if (i > 0) sb.Append(',');
            sb.Append("{\"id\":").Append(r["FoodId"])
              .Append(",\"available\":").Append(available ? "true" : "false")
              .Append(",\"reason\":\"").Append(J(reason)).Append("\"}");
        }
        ctx.Response.Write(sb.Append("]}").ToString());
    }

    private static void Suggest(HttpContext ctx)
    {
        string q = (ctx.Request.QueryString["q"] ?? "").Trim();
        if (q.Length < 1 || q.Length > 40) { ctx.Response.Write("[]"); return; }
        string esc = q.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        DataTable t = Db.Table(
            @"SELECT TOP 6 f.FoodId, f.FoodName, f.Price, f.Image, c.CategoryName
              FROM FoodItem f JOIN Category c ON c.CategoryId = f.CategoryId
              WHERE f.IsVeg = 1 AND f.IsAvailable = 1 AND (f.FoodName LIKE '%' + @q + '%' OR c.CategoryName LIKE @q + '%' OR f.Collection LIKE @q + '%')
              ORDER BY CASE WHEN f.FoodName LIKE @q + '%' THEN 0 ELSE 1 END, f.FoodName", Db.P("@q", esc));
        StringBuilder sb = new StringBuilder("[");
        for (int i = 0; i < t.Rows.Count; i++)
        {
            DataRow r = t.Rows[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"n\":\"").Append(J((string)r["FoodName"])).Append("\",\"p\":\"").Append(Ui.Money(r["Price"]))
              .Append("\",\"c\":\"").Append(J((string)r["CategoryName"])).Append("\",\"i\":\"").Append(J(Ui.U(Canteen.FoodImage(r["Image"])))).Append("\"}");
        }
        ctx.Response.Write(sb.Append(']').ToString());
    }

    private static void Fail(HttpContext ctx, int code, string msg)
    {
        ctx.Response.TrySkipIisCustomErrors = true;   // keep our JSON body
        ctx.Response.StatusCode = code;
        ctx.Response.Write("{\"ok\":false,\"msg\":\"" + J(msg) + "\"}");
    }

    /// <summary>Escapes text for a JSON string.</summary>
    private static string J(string s)
    {
        if (s == null) return "";
        StringBuilder sb = new StringBuilder();
        foreach (char ch in s)
        {
            if (ch == '"') sb.Append("\\\"");
            else if (ch == '\\') sb.Append("\\\\");
            else if (ch < ' ') sb.Append(' ');
            else if (ch == '<') sb.Append("\\u003c");
            else sb.Append(ch);
        }
        return sb.ToString();
    }

    public bool IsReusable { get { return false; } }
}
