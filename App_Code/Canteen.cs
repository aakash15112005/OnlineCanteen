using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Web;

/// <summary>Business logic: cart, orders, payments and token generation.</summary>
public static class Canteen
{
    public static readonly string[] OrderStatuses = new string[] { "Pending", "Preparing", "Ready", "Collected", "Cancelled" };

    // Daily canteen operating window (India Standard Time): breakfast reopening at 06:00,
    // automatic closing at 22:00. These constants are shared by menu, cart and checkout.
    public static readonly TimeSpan CanteenOpenTime = new TimeSpan(6, 0, 0);
    public static readonly TimeSpan CanteenCloseTime = new TimeSpan(22, 0, 0);

    public static bool IsCanteenOpenNow()
    {
        TimeSpan now = IstNow().TimeOfDay;
        return now >= CanteenOpenTime && now < CanteenCloseTime;
    }

    /// <summary>
    /// Allowed order life-cycle:  Pending -> Preparing -> Ready -> Collected,
    /// and Cancelled from any of the first three. Collected and Cancelled are final.
    /// </summary>
    public static string[] NextStatuses(string current)
    {
        switch (current)
        {
            case "Pending": return new string[] { "Preparing", "Cancelled" };
            case "Preparing": return new string[] { "Ready", "Cancelled" };
            case "Ready": return new string[] { "Collected", "Cancelled" };
            default: return new string[0];
        }
    }

    /// <summary>Items for the admin status drop-down: the current status followed by the allowed next ones.</summary>
    public static string[] StatusChoices(string current)
    {
        List<string> l = new List<string>();
        l.Add(current);
        l.AddRange(NextStatuses(current));
        return l.ToArray();
    }

    /// <summary>Category whose time slot contains "now"; otherwise the next one that starts today, otherwise the first.</summary>
    public static DateTime IstNow()
    {
        try { return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")); }
        catch { return DateTime.UtcNow.AddHours(5).AddMinutes(30); }
    }

    public static int CurrentCategoryId()
    {
        TimeSpan now = IstNow().TimeOfDay;
        object o = Db.Scalar("SELECT TOP 1 CategoryId FROM Category WHERE IsEnabled=1 AND @n >= StartTime AND @n < EndTime ORDER BY StartTime", Db.P("@n", now));
        if (o == null) o = Db.Scalar("SELECT TOP 1 CategoryId FROM Category WHERE IsEnabled=1 AND StartTime > @n ORDER BY StartTime", Db.P("@n", now));
        if (o == null) o = Db.Scalar("SELECT TOP 1 CategoryId FROM Category WHERE IsEnabled=1 ORDER BY StartTime");
        return o == null ? 0 : Convert.ToInt32(o);
    }

    public static bool IsFoodOrderableRow(DataRow row)
    {
        if (!IsCanteenOpenNow()) return false;
        if (row == null || !Convert.ToBoolean(row["IsAvailable"])) return false;
        string type = row.Table.Columns.Contains("AvailabilityType") && row["AvailabilityType"] != DBNull.Value
            ? Convert.ToString(row["AvailabilityType"]) : "CategoryTiming";
        if (string.Equals(type, "AllDay", StringComparison.OrdinalIgnoreCase)) return true;
        if (row.Table.Columns.Contains("CategoryEnabled") && !Convert.ToBoolean(row["CategoryEnabled"])) return false;
        if (!row.Table.Columns.Contains("StartTime") || !row.Table.Columns.Contains("EndTime")) return false;
        TimeSpan now = IstNow().TimeOfDay;
        return now >= (TimeSpan)row["StartTime"] && now < (TimeSpan)row["EndTime"];
    }

    public static bool IsFoodOrderable(int foodId, out string reason)
    {
        reason = "This item is currently unavailable.";
        if (!IsCanteenOpenNow())
        {
            reason = "The canteen is closed. Ordering opens at " + IstNow().Date.Add(CanteenOpenTime).ToString("h:mm tt") + " IST.";
            return false;
        }
        DataTable t = Db.Table(
            @"SELECT f.IsAvailable, f.AvailabilityType, c.IsEnabled AS CategoryEnabled,
                     c.StartTime, c.EndTime, c.CategoryName
              FROM FoodItem f JOIN Category c ON c.CategoryId=f.CategoryId WHERE f.FoodId=@f",
            Db.P("@f", foodId));
        if (t.Rows.Count == 0) { reason = "Food item not found."; return false; }
        DataRow r = t.Rows[0];
        if (!Convert.ToBoolean(r["IsAvailable"])) { reason = "This item is currently unavailable."; return false; }
        string type = Convert.ToString(r["AvailabilityType"]);
        if (string.Equals(type, "AllDay", StringComparison.OrdinalIgnoreCase)) { reason = ""; return true; }
        if (!Convert.ToBoolean(r["CategoryEnabled"])) { reason = Convert.ToString(r["CategoryName"]) + " ordering is currently disabled."; return false; }
        TimeSpan now = IstNow().TimeOfDay, start = (TimeSpan)r["StartTime"], end = (TimeSpan)r["EndTime"];
        if (now >= start && now < end) { reason = ""; return true; }
        string next = now < start ? "today at " + IstNow().Date.Add(start).ToString("h:mm tt") :
                      "tomorrow at " + IstNow().Date.AddDays(1).Add(start).ToString("h:mm tt");
        reason = Convert.ToString(r["CategoryName"]) + " is closed. Opens " + next + " IST.";
        return false;
    }

    public static int CartCount(int userId)
    {
        object o = Db.Scalar(
            @"SELECT ISNULL(SUM(ct.Quantity),0)
              FROM Cart ct JOIN FoodItem f ON f.FoodId=ct.FoodId
              JOIN Category c ON c.CategoryId=f.CategoryId
              WHERE ct.UserId=@u AND f.IsAvailable=1
                AND @n>=@open AND @n<@close
                AND (f.AvailabilityType='AllDay' OR (c.IsEnabled=1 AND @n>=c.StartTime AND @n<c.EndTime))",
            Db.P("@u", userId), Db.P("@n", IstNow().TimeOfDay),
            Db.P("@open", CanteenOpenTime), Db.P("@close", CanteenCloseTime));
        return o == null ? 0 : Convert.ToInt32(o);
    }

    /// <summary>Adds an item to the cart. Returns false when the item does not exist or is sold out.
    /// Safe against double clicks (the row is locked inside a transaction).</summary>
    public static bool AddToCart(int userId, int foodId, int qty)
    {
        if (qty < 1) qty = 1;
        if (qty > 50) qty = 50;
        using (SqlConnection c = Db.Open())
        using (SqlTransaction tx = c.BeginTransaction())
        {
            try
            {
                DataTable item = Db.Table(c, tx,
                    @"SELECT f.IsAvailable, f.AvailabilityType, c.IsEnabled AS CategoryEnabled,
                             c.StartTime, c.EndTime
                      FROM FoodItem f WITH (UPDLOCK, HOLDLOCK)
                      JOIN Category c ON c.CategoryId=f.CategoryId
                      WHERE f.FoodId=@f AND f.IsVeg=1", Db.P("@f", foodId));
                if (item.Rows.Count == 0 || !IsFoodOrderableRow(item.Rows[0]))
                {
                    tx.Rollback();
                    return false;
                }
                Db.Exec(c, tx,
                    @"UPDATE Cart WITH (UPDLOCK, HOLDLOCK)
                      SET Quantity = CASE WHEN Quantity + @q > 50 THEN 50 ELSE Quantity + @q END
                      WHERE UserId=@u AND FoodId=@f;
                      IF @@ROWCOUNT=0 INSERT INTO Cart (UserId, FoodId, Quantity) VALUES (@u,@f,@q);",
                    Db.P("@u", userId), Db.P("@f", foodId), Db.P("@q", qty));
                tx.Commit();
                return true;
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }
    }

    public static int PlaceOrder(int userId)
    {
        string err;
        return PlaceOrder(userId, "Cash", null, out err);
    }

    /// <summary>
    /// Creates an order from the available items in the user's cart, the pending payment row (Cash or UPI), the optional
    /// coupon discount, the token and a notification. Returns the new OrderId, or 0 when the cart has nothing orderable
    /// (or another request already took the cart), or when the coupon is not valid (then <paramref name="error"/> says why).
    /// The cart rows are locked first, so a double click can never create two orders or an order without items.
    /// The order total is calculated from the saved order items, so it always matches them.
    /// Sold-out items stay in the cart. Nothing is marked as paid here: the staff confirm the payment.
    /// </summary>
    public static int PlaceOrder(int userId, string method, string coupon, out string error)
    {
        error = null;
        if (method != "UPI") method = "Cash";
        using (SqlConnection c = Db.Open())
        using (SqlTransaction tx = c.BeginTransaction())
        {
            try
            {
                Db.Scalar(c, tx, "SELECT COUNT(*) FROM Cart WITH (UPDLOCK, HOLDLOCK) WHERE UserId=@u", Db.P("@u", userId));

                DataTable cartCheck = Db.Table(c, tx,
                    @"SELECT f.IsAvailable, f.AvailabilityType, c.IsEnabled AS CategoryEnabled,
                             c.StartTime, c.EndTime, f.FoodName, c.CategoryName
                      FROM Cart ct JOIN FoodItem f ON f.FoodId=ct.FoodId
                      JOIN Category c ON c.CategoryId=f.CategoryId
                      WHERE ct.UserId=@u", Db.P("@u", userId));
                foreach (DataRow item in cartCheck.Rows)
                {
                    if (!IsFoodOrderableRow(item))
                    {
                        tx.Rollback();
                        error = Convert.ToString(item["FoodName"]) + " is not orderable at the current time. Please remove it from your cart or try again during its category hours.";
                        return 0;
                    }
                }

                object orderable = Db.Scalar(c, tx,
                    @"SELECT COUNT(*) FROM Cart ct JOIN FoodItem f ON f.FoodId = ct.FoodId
                      WHERE ct.UserId=@u AND f.IsAvailable = 1", Db.P("@u", userId));
                if (Convert.ToInt32(orderable) == 0) { tx.Rollback(); return 0; }

                int orderId = Convert.ToInt32(Db.Scalar(c, tx,
                    @"INSERT INTO [Order] (UserId, OrderDate, TotalAmount, OrderStatus)
                      VALUES (@u, GETDATE(), 0, 'Pending'); SELECT SCOPE_IDENTITY();",
                    Db.P("@u", userId)));

                int rows = Db.Exec(c, tx,
                    @"INSERT INTO OrderItem (OrderId, FoodId, Quantity, Price, Amount)
                      SELECT @o, f.FoodId, ct.Quantity, f.Price, ct.Quantity * f.Price
                      FROM Cart ct JOIN FoodItem f ON f.FoodId = ct.FoodId
                      WHERE ct.UserId=@u AND f.IsAvailable = 1",
                    Db.P("@o", orderId), Db.P("@u", userId));

                decimal subtotal = Convert.ToDecimal(Db.Scalar(c, tx,
                    "SELECT ISNULL(SUM(Amount),0) FROM OrderItem WHERE OrderId=@o", Db.P("@o", orderId)));
                if (rows == 0 || subtotal <= 0) { tx.Rollback(); return 0; }

                // the coupon is checked again here, inside the transaction, on the real subtotal
                decimal discount = 0;
                string usedCode = null;
                if (!string.IsNullOrEmpty(coupon) && coupon.Trim().Length > 0)
                {
                    string cerr;
                    discount = CouponDiscount(c, tx, userId, coupon, subtotal, out cerr);
                    if (cerr != null) { tx.Rollback(); error = cerr; return 0; }
                    usedCode = coupon.Trim().ToUpper();
                }
                decimal payable = subtotal - discount;

                Db.Exec(c, tx, "UPDATE [Order] SET TotalAmount=@t, DiscountAmount=@d, CouponCode=@cc WHERE OrderId=@o",
                    Db.P("@t", payable), Db.P("@d", discount), Db.P("@cc", usedCode), Db.P("@o", orderId));

                // remove only what was ordered; sold-out items stay in the cart
                Db.Exec(c, tx,
                    @"DELETE FROM Cart WHERE UserId=@u
                        AND FoodId IN (SELECT FoodId FROM FoodItem WHERE IsAvailable = 1)", Db.P("@u", userId));

                Db.Exec(c, tx,
                    @"INSERT INTO Payment (OrderId, PaymentMethod, PaymentStatus, Amount)
                      VALUES (@o, @m, 'Pending', @a)",
                    Db.P("@o", orderId), Db.P("@m", method), Db.P("@a", payable));

                string token = GenerateToken(c, tx, orderId);
                Notify(c, tx, userId, "Order placed! Your token is " + token + ".", "OrderDetails.aspx?id=" + orderId);

                tx.Commit();
                return orderId;
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }
    }

    // ------------------------------------------------------------------ coupons

    /// <summary>
    /// Checks a coupon for this employee and subtotal. Returns the discount (0 when not valid; then <paramref name="error"/> holds the message).
    /// Pass c = null to run outside a transaction (used by the "Apply" button).
    /// </summary>
    public static decimal CouponDiscount(SqlConnection c, SqlTransaction tx, int userId, string code, decimal subtotal, out string error)
    {
        error = null;
        code = (code ?? "").Trim();
        if (code.Length == 0) { error = "Enter a coupon code."; return 0; }
        string sql = @"SELECT DiscountType, DiscountValue, MinOrder, MaxDiscount, OncePerUser,
                              CASE WHEN (ValidFrom IS NULL OR ValidFrom <= CAST(GETDATE() AS DATE))
                                    AND (ValidTo   IS NULL OR ValidTo   >= CAST(GETDATE() AS DATE)) THEN 1 ELSE 0 END AS InWindow
                       FROM Coupon WHERE Code=@c AND IsActive=1";
        DataTable t = c == null ? Db.Table(sql, Db.P("@c", code)) : Db.Table(c, tx, sql, Db.P("@c", code));
        if (t.Rows.Count == 0 || Convert.ToInt32(t.Rows[0]["InWindow"]) == 0) { error = "This coupon code is not valid or has expired."; return 0; }
        DataRow r = t.Rows[0];

        decimal min = (decimal)r["MinOrder"];
        if (subtotal < min) { error = "Add items worth \u20B9" + min.ToString("0.##") + " or more to use this coupon."; return 0; }

        if ((bool)r["OncePerUser"])
        {
            string usedSql = "SELECT COUNT(*) FROM [Order] WHERE UserId=@u AND CouponCode=@c AND OrderStatus<>'Cancelled'";
            object used = c == null ? Db.Scalar(usedSql, Db.P("@u", userId), Db.P("@c", code))
                                    : Db.Scalar(c, tx, usedSql, Db.P("@u", userId), Db.P("@c", code));
            if (Convert.ToInt32(used) > 0) { error = "You have already used this coupon."; return 0; }
        }

        decimal value = (decimal)r["DiscountValue"];
        decimal d = (string)r["DiscountType"] == "Percent" ? Math.Round(subtotal * value / 100m, 2) : value;
        if (r["MaxDiscount"] != DBNull.Value && d > (decimal)r["MaxDiscount"]) d = (decimal)r["MaxDiscount"];
        if (d > subtotal - 1) d = subtotal - 1;      // an order is never free
        if (d < 0) d = 0;
        return d;
    }

    // ------------------------------------------------------------------ notifications, favourites, reorder

    public static void Notify(SqlConnection c, SqlTransaction tx, int userId, string message, string link)
    {
        Db.Exec(c, tx, "INSERT INTO Notification (UserId, Message, Link) VALUES (@u, @m, @l)",
            Db.P("@u", userId), Db.P("@m", message), Db.P("@l", link));
    }

    /// <summary>Adds the still-available items of one of the user's past orders to the cart. Returns how many items were added.</summary>
    public static int Reorder(int userId, int orderId)
    {
        object r = Db.Scalar(@"SET XACT_ABORT ON;
            BEGIN TRAN;
            DECLARE @n INT;
            SELECT @n = COUNT(*) FROM OrderItem oi JOIN [Order] o ON o.OrderId = oi.OrderId JOIN FoodItem f ON f.FoodId = oi.FoodId
             JOIN Category c ON c.CategoryId=f.CategoryId
             WHERE o.OrderId=@o AND o.UserId=@u AND f.IsAvailable=1 AND @now>=@open AND @now<@close
               AND (f.AvailabilityType='AllDay' OR (c.IsEnabled=1 AND @now>=c.StartTime AND @now<c.EndTime));
            UPDATE ct SET Quantity = CASE WHEN ct.Quantity + oi.Quantity > 50 THEN 50 ELSE ct.Quantity + oi.Quantity END
              FROM Cart ct JOIN OrderItem oi ON oi.FoodId = ct.FoodId JOIN [Order] o ON o.OrderId = oi.OrderId JOIN FoodItem f ON f.FoodId = oi.FoodId
             JOIN Category c ON c.CategoryId=f.CategoryId
             WHERE ct.UserId=@u AND o.OrderId=@o AND o.UserId=@u AND f.IsAvailable=1 AND @now>=@open AND @now<@close
               AND (f.AvailabilityType='AllDay' OR (c.IsEnabled=1 AND @now>=c.StartTime AND @now<c.EndTime));
            INSERT INTO Cart (UserId, FoodId, Quantity)
            SELECT @u, oi.FoodId, CASE WHEN oi.Quantity > 50 THEN 50 ELSE oi.Quantity END
              FROM OrderItem oi JOIN [Order] o ON o.OrderId = oi.OrderId JOIN FoodItem f ON f.FoodId = oi.FoodId
             JOIN Category c ON c.CategoryId=f.CategoryId
             WHERE o.OrderId=@o AND o.UserId=@u AND f.IsAvailable=1 AND @now>=@open AND @now<@close
               AND (f.AvailabilityType='AllDay' OR (c.IsEnabled=1 AND @now>=c.StartTime AND @now<c.EndTime))
               AND NOT EXISTS (SELECT 1 FROM Cart ct WHERE ct.UserId=@u AND ct.FoodId = oi.FoodId);
            COMMIT TRAN;
            SELECT @n;", Db.P("@u", userId), Db.P("@o", orderId), Db.P("@now", IstNow().TimeOfDay),
            Db.P("@open", CanteenOpenTime), Db.P("@close", CanteenCloseTime));
        return r == null ? 0 : Convert.ToInt32(r);
    }

    /// <summary>Employee-facing names of the order statuses (the database values stay unchanged).</summary>
    public static string StatusLabel(string status)
    {
        switch (status)
        {
            case "Pending": return "Order Placed";
            case "Preparing": return "Preparing";
            case "Ready": return "Ready for Pickup";
            case "Collected": return "Completed";
            case "Cancelled": return "Cancelled";
            default: return status;
        }
    }

    private static string StatusMessage(string status, string token)
    {
        switch (status)
        {
            case "Preparing": return "Your order " + token + " is being prepared.";
            case "Ready": return "Your order " + token + " is ready for pickup!";
            case "Collected": return "Order " + token + " completed. Enjoy your meal!";
            case "Cancelled": return "Your order " + token + " was cancelled.";
            default: return "Order " + token + " is now " + status + ".";
        }
    }

    /// <summary>Estimated preparation time of an order in minutes (the slowest dish plus a small queue buffer).</summary>
    public static int EstimateMinutes(int orderId)
    {
        object o = Db.Scalar(@"SELECT MAX(f.PrepMinutes) FROM OrderItem oi JOIN FoodItem f ON f.FoodId = oi.FoodId WHERE oi.OrderId=@o", Db.P("@o", orderId));
        return (o == null ? 10 : Convert.ToInt32(o)) + 5;
    }

    /// <summary>Id of the user's order placed within the last few seconds (used after a double click), or 0.</summary>
    public static int RecentOrderId(int userId, int seconds)
    {
        object o = Db.Scalar(
            "SELECT TOP 1 OrderId FROM [Order] WHERE UserId=@u AND OrderDate >= DATEADD(SECOND, -@s, GETDATE()) ORDER BY OrderId DESC",
            Db.P("@u", userId), Db.P("@s", seconds));
        return o == null ? 0 : Convert.ToInt32(o);
    }

    /// <summary>Token number format T-YYYYMMDD-NNN; NNN restarts every day and simply grows past 999 (T-20261206-1000).
    /// The date comes from the database clock, the same clock that stamps the order.</summary>
    public static string GenerateToken(SqlConnection c, SqlTransaction tx, int orderId)
    {
        object existing = Db.Scalar(c, tx, "SELECT TokenNumber FROM Token WHERE OrderId=@o", Db.P("@o", orderId));
        if (existing != null) return (string)existing;

        string prefix = "T-" + Convert.ToString(Db.Scalar(c, tx, "SELECT CONVERT(char(8), GETDATE(), 112)")) + "-";
        object max = Db.Scalar(c, tx,
            @"SELECT ISNULL(MAX(CAST(SUBSTRING(TokenNumber, LEN(@p) + 1, 10) AS INT)), 0)
              FROM Token WITH (UPDLOCK, HOLDLOCK)
              WHERE TokenNumber LIKE CAST(@p AS VARCHAR(20)) + '%'", Db.P("@p", prefix));
        int next = Convert.ToInt32(max) + 1;
        string token = prefix + next.ToString("000");
        Db.Exec(c, tx, "INSERT INTO Token (OrderId, TokenNumber, GeneratedDate) VALUES (@o, @t, GETDATE())",
            Db.P("@o", orderId), Db.P("@t", token));
        return token;
    }

    /// <summary>Marks the cash payment as received. Returns false when there was nothing to confirm
    /// (already paid, or the order is cancelled).</summary>
    public static bool MarkPaymentSuccess(int orderId)
    {
        return Db.Exec(
            @"UPDATE Payment SET PaymentStatus='Success'
              WHERE OrderId=@o AND PaymentStatus<>'Success'
                AND EXISTS (SELECT 1 FROM [Order] WHERE OrderId=@o AND OrderStatus<>'Cancelled')",
            Db.P("@o", orderId)) > 0;
    }

    /// <summary>
    /// Changes the order status following the life-cycle in NextStatuses().
    /// Returns null on success, otherwise the message to show. "Collected" also records the collection time and
    /// marks the cash as received. Everything happens in one transaction.
    /// </summary>
    public static string SetOrderStatus(int orderId, string status)
    {
        if (Array.IndexOf(OrderStatuses, status) < 0) return "Unknown status.";
        using (SqlConnection c = Db.Open())
        using (SqlTransaction tx = c.BeginTransaction())
        {
            try
            {
                object cur = Db.Scalar(c, tx,
                    "SELECT OrderStatus FROM [Order] WITH (UPDLOCK, ROWLOCK) WHERE OrderId=@o", Db.P("@o", orderId));
                if (cur == null) { tx.Rollback(); return "Order #" + orderId + " was not found."; }
                string current = (string)cur;

                if (current == status) { tx.Rollback(); return "Order #" + orderId + " is already " + current + "."; }
                if (Array.IndexOf(NextStatuses(current), status) < 0)
                {
                    tx.Rollback();
                    return NextStatuses(current).Length == 0
                        ? "Order #" + orderId + " is " + current + " and cannot be changed any more."
                        : "Order #" + orderId + " is " + current + ". It can only move to: " + string.Join(", ", NextStatuses(current)) + ".";
                }

                if (status == "Preparing")
                {
                    // One order has one preparation estimate: use the longest-preparing item,
                    // plus the existing five-minute kitchen buffer. Stamp it once in SQL Server.
                    Db.Exec(c, tx, @"UPDATE [Order]
                                     SET OrderStatus=@s,
                                         PreparationStartedAt=GETDATE(),
                                         EstimatedReadyAt=DATEADD(MINUTE,
                                             (SELECT ISNULL(MAX(f.PrepMinutes), 10) + 5
                                              FROM OrderItem oi
                                              JOIN FoodItem f ON f.FoodId=oi.FoodId
                                              WHERE oi.OrderId=@o), GETDATE())
                                     WHERE OrderId=@o",
                        Db.P("@s", status), Db.P("@o", orderId));
                }
                else
                {
                    Db.Exec(c, tx, "UPDATE [Order] SET OrderStatus=@s WHERE OrderId=@o",
                        Db.P("@s", status), Db.P("@o", orderId));
                }
                if (status == "Collected")
                {
                    GenerateToken(c, tx, orderId);   // makes sure a token exists
                    Db.Exec(c, tx, "UPDATE Token SET CollectionTime = ISNULL(CollectionTime, GETDATE()) WHERE OrderId=@o", Db.P("@o", orderId));
                    Db.Exec(c, tx, "UPDATE Payment SET PaymentStatus='Success' WHERE OrderId=@o", Db.P("@o", orderId));
                }
                // Capture notification details, then commit the actual order change first.
                object owner = Db.Scalar(c, tx, "SELECT UserId FROM [Order] WHERE OrderId=@o", Db.P("@o", orderId));
                object tk = Db.Scalar(c, tx, "SELECT TokenNumber FROM Token WHERE OrderId=@o", Db.P("@o", orderId));
                tx.Commit();

                // Notifications are secondary and use a separate connection. A notification
                // schema/permission issue must never roll back a successful order status change.
                if (owner != null)
                {
                    try
                    {
                        Db.Exec("INSERT INTO Notification (UserId, Message, Link) VALUES (@u, @m, @l)",
                            Db.P("@u", Convert.ToInt32(owner)),
                            Db.P("@m", StatusMessage(status, tk == null ? "#" + orderId : Convert.ToString(tk))),
                            Db.P("@l", "OrderDetails.aspx?id=" + orderId));
                    }
                    catch (Exception notificationError)
                    {
                        Log.Write("Order status saved but notification failed for order #" + orderId + ": " + notificationError);
                    }
                }
                return null;
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }
    }

    public const string CancelBlockedMessage =
        "This order can no longer be cancelled: preparation has already started or the cash was received. Please ask at the canteen counter.";

    /// <summary>
    /// An employee can cancel only their own order, and only while it is still Pending (the admin has not started
    /// preparing it) and the cash is not confirmed. The rule is checked inside the UPDATE itself, so a page that
    /// was opened earlier cannot cancel an order that has meanwhile moved to Preparing, Ready or Collected.
    /// </summary>
    public static bool CancelOrder(int orderId, int userId)
    {
        return Db.Exec(@"UPDATE [Order] SET OrderStatus='Cancelled'
                         WHERE OrderId=@o AND UserId=@u AND OrderStatus='Pending'
                           AND NOT EXISTS (SELECT 1 FROM Payment WHERE OrderId=@o AND PaymentStatus='Success')",
            Db.P("@o", orderId), Db.P("@u", userId)) > 0;
    }

    public static string BadgeClass(string status)
    {
        switch (status)
        {
            case "Pending": return "badge-warning";
            case "Preparing": return "badge-info";
            case "Ready": return "badge-primary";
            case "Collected": return "badge-success";
            case "Cancelled": return "badge-secondary";
            case "Success": return "badge-success";
            case "Failed": return "badge-danger";
            default: return "badge-light";
        }
    }

    /// <summary>Emoji shown on food cards that have no uploaded picture.</summary>
    public static string FoodEmoji(string categoryName, string foodName)
    {
        string f = (foodName ?? "").ToLower();
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "juice|lassi|chaas|shake|lemon")) return "\U0001F964";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "pizza")) return "\U0001F355";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "burger")) return "\U0001F354";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "noodle|maggi|pasta")) return "\U0001F35C";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "fries")) return "\U0001F35F";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "ice cream|kulfi")) return "\U0001F368";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "jamun|halwa")) return "\U0001F36E";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "paratha|roti|thepla")) return "\U0001FAD3";
        if (System.Text.RegularExpressions.Regex.IsMatch(f, "paneer|chole|dal")) return "\U0001F372";
        if (f.Contains("tea") || f.Contains("coffee")) return "\u2615";
        if (f.Contains("sandwich")) return "\U0001F96A";
        if (f.Contains("dosa") || f.Contains("idli") || f.Contains("poha")) return "\U0001F95E";
        if (f.Contains("biryani") || f.Contains("pulao") || f.Contains("khichdi") || f.Contains("thali")) return "\U0001F35B";
        if (f.Contains("samosa") || f.Contains("vada")) return "\U0001F95F";
        string c = (categoryName ?? "").ToLower();
        if (c.Contains("break")) return "\U0001F373";
        if (c.Contains("lunch")) return "\U0001F35B";
        if (c.Contains("snack")) return "\U0001F35F";
        if (c.Contains("dinner")) return "\U0001F372";
        return "\U0001F37D";
    }

    private static readonly string[] PhotoExt = new string[] { ".webp", ".jpg", ".jpeg", ".png" };

    /// <summary>
    /// Virtual path of a dish picture. The built-in artwork is ~/Images/food/Folder/name.svg; if you copy a real photo
    /// with the same name (name.webp / name.jpg / name.png) into that folder, the photo is used automatically.
    /// </summary>
    public static string FoodImage(object image)
    {
        string s = image == null || image == DBNull.Value ? "" : image.ToString();
        if (s.Length == 0) return "~/Content/no-image.svg";
        if (s.StartsWith("~/Images/food/", StringComparison.OrdinalIgnoreCase) && s.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) && HttpContext.Current != null)
        {
            string stem = s.Substring(0, s.Length - 4);
            // real photos live in their own folder; the database path stays the same
            string photo = "~/Images/photos/" + stem.Substring("~/Images/food/".Length);
            foreach (string ext in PhotoExt)
            {
                try { if (File.Exists(HttpContext.Current.Server.MapPath(photo + ext))) return photo + ext; } catch { }
            }
            foreach (string ext in PhotoExt)
            {
                try { if (File.Exists(HttpContext.Current.Server.MapPath(stem + ext))) return stem + ext; } catch { }
            }
        }
        if (s.Length > 0 && HttpContext.Current != null)
        {
            try
            {
                string physical = HttpContext.Current.Server.MapPath(s);
                if (File.Exists(physical)) return s;
            }
            catch { }
        }
        return "~/Content/no-image.svg";
    }
}
