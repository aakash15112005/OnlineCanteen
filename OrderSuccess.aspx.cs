using System;
using System.Data;

public partial class OrderSuccessPage : EmployeePage
{
    public int OrderId { get; set; }

    protected void Page_Load(object sender, EventArgs e)
    {
        int id;
        if (!int.TryParse(Request.QueryString["id"], out id)) Response.Redirect("~/MyOrders.aspx");
        OrderId = id;
        DataTable t = Db.Table(
            @"SELECT o.TotalAmount, o.OrderStatus, o.OrderDate, o.DiscountAmount, o.CouponCode, p.PaymentMethod, p.PaymentStatus, t.TokenNumber
              FROM [Order] o JOIN Payment p ON p.OrderId = o.OrderId LEFT JOIN Token t ON t.OrderId = o.OrderId
              WHERE o.OrderId=@o AND o.UserId=@u",
            Db.P("@o", id), Db.P("@u", UserId));
        if (t.Rows.Count == 0 || t.Rows[0]["TokenNumber"] == DBNull.Value) Response.Redirect("~/MyOrders.aspx");
        DataRow r = t.Rows[0];
        string token = (string)r["TokenNumber"], status = (string)r["OrderStatus"], payStatus = (string)r["PaymentStatus"], method = (string)r["PaymentMethod"];
        decimal total = (decimal)r["TotalAmount"], discount = (decimal)r["DiscountAmount"];

        litToken.Text = Server.HtmlEncode(token);
        litOrder.Text = id.ToString();
        litTotal.Text = total.ToString("0.00");
        litPay.Text = Server.HtmlEncode(method) + (payStatus == "Success" ? " (paid)" : "");
        litProgress.Text = Ui.Progress(status);
        if (discount > 0)
            litSaved.Text = "<div class='alert alert-success py-2'><i class='fa-solid fa-tag'></i> You saved &#8377;" + discount.ToString("0.00") + " with " + Ui.E(r["CouponCode"]) + "</div>";

        if (status == "Pending" || status == "Preparing")
        {
            int mins = Canteen.EstimateMinutes(id);
            litEta.Text = "<div class='eta'><i class='fa-regular fa-clock'></i><div><b>Ready in about " + mins + " minutes</b><small>Around " +
                          ((DateTime)r["OrderDate"]).AddMinutes(mins).ToString("HH:mm") + " &middot; status: " + Ui.E(Canteen.StatusLabel(status)) + "</small></div></div>";
        }
        else if (status == "Ready")
            litEta.Text = "<div class='eta'><i class='fa-solid fa-bell'></i><div><b>Your food is ready!</b><small>Show the token at the counter</small></div></div>";

        // how to pay (nothing is marked as paid here: the canteen staff confirm the payment)
        if (payStatus != "Success" && status != "Cancelled")
        {
            if (method == "UPI")
            {
                string link = Payments.Gateway.BuildPayLink(id, token, total);
                litPayAction.Text = link != null
                    ? "<a class='btn btn-dark w-100' href='" + Server.HtmlEncode(link) + "' data-no-fade><i class='fa-solid fa-mobile-screen-button'></i> Pay &#8377;" + total.ToString("0.00") + " with UPI app</a>" +
                      "<p class='small text-muted mt-2 mb-0'>After paying, show your token. The canteen staff confirm the payment.</p>"
                    : "<p class='small text-muted mb-0'><i class='fa-solid fa-qrcode'></i> Pay &#8377;" + total.ToString("0.00") + " by scanning the canteen UPI QR at the counter and show your token.</p>";
            }
            else
                litPayAction.Text = "<p class='small text-muted mb-0'><i class='fa-solid fa-money-bill-wave'></i> Pay &#8377;" + total.ToString("0.00") + " in cash when you collect your food.</p>";
        }

        // Cancel only while the order is Pending and the payment is not confirmed (never after preparation started)
        btnCancelOrder.Visible = status == "Pending" && payStatus != "Success";
    }

    protected void btnCancelOrder_Click(object sender, EventArgs e)
    {
        int id;
        if (!int.TryParse(Request.QueryString["id"], out id)) Response.Redirect("~/MyOrders.aspx");
        bool ok = Canteen.CancelOrder(id, UserId);
        Response.Redirect("~/OrderDetails.aspx?id=" + id + "&c=" + (ok ? "1" : "0"));
    }
}
