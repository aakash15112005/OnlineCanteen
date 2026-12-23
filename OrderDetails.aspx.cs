using System;
using System.Data;

// Employees can open only their own orders; admins can open any order.
public partial class OrderDetailsPage : LoginPage
{
    public string PrepSeconds = "0";
    public int CurrentOrderId;

    public string BackUrl
    {
        get { return ResolveUrl(UserType == "Admin" ? "~/Admin/Orders.aspx" : "~/MyOrders.aspx"); }
    }

    protected void btnCancelOrder_Click(object sender, EventArgs e)
    {
        int id;
        if (!int.TryParse(Request.QueryString["id"], out id) || UserType == "Admin") Response.Redirect(BackUrl);
        // the database update only succeeds for the owner, while the order is still Pending and unpaid
        bool ok = Canteen.CancelOrder(id, UserId);
        Response.Redirect("~/OrderDetails.aspx?id=" + id + "&c=" + (ok ? "1" : "0"));
    }

    protected void btnReorder_Click(object sender, EventArgs e)
    {
        int id;
        if (!int.TryParse(Request.QueryString["id"], out id) || UserType == "Admin") Response.Redirect(BackUrl);
        if (Canteen.Reorder(UserId, id) > 0) Response.Redirect("~/Cart.aspx");
        Msg(lblMsg, "None of the items from this order are available right now.", false);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        int id;
        if (!int.TryParse(Request.QueryString["id"], out id)) Response.Redirect(BackUrl);
        string sql = @"SELECT o.OrderId, o.OrderDate, o.TotalAmount, o.DiscountAmount, o.CouponCode, o.OrderStatus, d.FullName, p.PaymentMethod, p.PaymentStatus,
                              tk.TokenNumber, tk.CollectionTime, o.EstimatedReadyAt,
                              CASE WHEN o.EstimatedReadyAt IS NULL THEN 0
                                   WHEN o.EstimatedReadyAt <= GETDATE() THEN 0
                                   ELSE DATEDIFF(SECOND, GETDATE(), o.EstimatedReadyAt) END AS PrepSeconds
                       FROM [Order] o JOIN Payment p ON p.OrderId = o.OrderId
                       LEFT JOIN UserDetails d ON d.UserId = o.UserId LEFT JOIN Token tk ON tk.OrderId = o.OrderId
                       WHERE o.OrderId=@o" + (UserType == "Admin" ? "" : " AND o.UserId=@u");
        DataTable t = Db.Table(sql, Db.P("@o", id), Db.P("@u", UserId));
        if (t.Rows.Count == 0) Response.Redirect(BackUrl);
        DataRow r = t.Rows[0];

        CurrentOrderId = id;
        litId.Text = id.ToString();
        litToken.Text = r["TokenNumber"] == DBNull.Value ? "<em>not generated yet</em>" : "<strong>" + Server.HtmlEncode((string)r["TokenNumber"]) + "</strong>";
        litDate.Text = ((DateTime)r["OrderDate"]).ToString("dd MMM yyyy HH:mm");
        litUser.Text = Server.HtmlEncode(r["FullName"] == DBNull.Value ? "" : (string)r["FullName"]);
        litStatus.Text = Ui.StatusPill((string)r["OrderStatus"]);
        litPay.Text = Server.HtmlEncode((string)r["PaymentMethod"]) + " <span id='liveOrderPaymentStatus' class='badge " + Canteen.BadgeClass((string)r["PaymentStatus"]) + "'>" + Server.HtmlEncode((string)r["PaymentStatus"]) + "</span>";
        litCollected.Text = r["CollectionTime"] == DBNull.Value ? "-" : ((DateTime)r["CollectionTime"]).ToString("dd MMM yyyy HH:mm");
        decimal discount = (decimal)r["DiscountAmount"];
        litTotal.Text = ((decimal)r["TotalAmount"]).ToString("0.00");
        litSubtotal.Text = ((decimal)r["TotalAmount"] + discount).ToString("0.00");
        phDisc.Visible = discount > 0;
        litDiscount.Text = discount.ToString("0.00");
        litCode.Text = Server.HtmlEncode(r["CouponCode"] == DBNull.Value ? "" : (string)r["CouponCode"]);
        litProgress.Text = Ui.Progress((string)r["OrderStatus"]);
        bool preparing = (string)r["OrderStatus"] == "Preparing" && r["EstimatedReadyAt"] != DBNull.Value;
        pnlPrepTime.Visible = true;
        pnlPrepTime.Style["display"] = preparing ? "" : "none";
        litEstimatedReady.Text = preparing ? ((DateTime)r["EstimatedReadyAt"]).ToString("hh:mm tt") : "Waiting for preparation";
        if (preparing) PrepSeconds = Convert.ToInt32(r["PrepSeconds"]).ToString();
        btnReorder.Visible = UserType != "Admin";

        // Cancel button: only the employee who owns the order, only while it is Pending and the cash is not confirmed.
        // Once the admin starts preparing it, the button is gone (and the server refuses a late click anyway).
        btnCancelOrder.Visible = UserType != "Admin" &&
            (string)r["OrderStatus"] == "Pending" && (string)r["PaymentStatus"] != "Success";

        if (!IsPostBack)
        {
            if (Request.QueryString["c"] == "1") Msg(lblMsg, "Order #" + id + " has been cancelled.", true);
            else if (Request.QueryString["c"] == "0") Msg(lblMsg, Canteen.CancelBlockedMessage, false);
        }

        rptItems.DataSource = Db.Table(
            "SELECT f.FoodName, oi.Quantity, oi.Price, oi.Amount FROM OrderItem oi JOIN FoodItem f ON f.FoodId = oi.FoodId WHERE oi.OrderId=@o",
            Db.P("@o", id));
        rptItems.DataBind();
    }
}
