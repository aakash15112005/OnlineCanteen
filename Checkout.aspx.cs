using System;
using System.Data;
using System.Text;

/// <summary>Checkout: employee details, items, coupon, payment method -> places the order (one transaction) and shows the token.</summary>
public partial class CheckoutPage : EmployeePage
{
    public string PayMethod = "UPI";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack && Request.Form["pay"] == "Cash") PayMethod = "Cash";
        Bind();
    }

    private void Bind()
    {
        DataTable t = Db.Table(
            @"SELECT f.FoodName, f.Price, f.Image, f.PrepMinutes, f.IsAvailable, f.AvailabilityType,
                     c.IsEnabled AS CategoryEnabled, c.StartTime, c.EndTime, ct.Quantity,
                     ct.Quantity * f.Price AS Amount
              FROM Cart ct JOIN FoodItem f ON f.FoodId = ct.FoodId
              JOIN Category c ON c.CategoryId=f.CategoryId
              WHERE ct.UserId=@u ORDER BY ct.CartId", Db.P("@u", UserId));
        if (t.Rows.Count == 0)
        {
            pnlCheckout.Visible = false;
            pnlEmpty.Visible = true;
            return;
        }

        decimal subtotal = 0;
        int maxPrep = 0;
        bool invalidItem = false;
        StringBuilder sb = new StringBuilder();
        foreach (DataRow r in t.Rows)
        {
            bool canOrder = Canteen.IsFoodOrderableRow(r);
            if (canOrder)
            {
                subtotal += (decimal)r["Amount"];
                if ((int)r["PrepMinutes"] > maxPrep) maxPrep = (int)r["PrepMinutes"];
            }
            else invalidItem = true;
            sb.Append("<div class='cart-line px-0'><div class='thumb sk' style='width:56px;height:56px;border-radius:14px'><img class='sk-img' src='" + Ui.U(Canteen.FoodImage(r["Image"])) + "' alt='' /></div>" +
                      "<div class='name'>" + Ui.E(r["FoodName"]) + "<small>" + r["Quantity"] + " &times; &#8377;" + Ui.Money(r["Price"]) +
                      (canOrder ? "" : " &middot; <span class='text-danger'>Unavailable – remove from cart</span>") + "</small></div>" +
                      "<div class='amt'>&#8377;" + (canOrder ? Ui.Money(r["Amount"]) : "0.00") + "</div></div>");
        }
        litItems.Text = sb.ToString();
        litEta.Text = (maxPrep + 5).ToString();
        btnPlace.Enabled = !invalidItem && subtotal > 0;
        if (invalidItem)
            Msg(lblMsg, "Your cart contains an item outside its ordering time or an item disabled by Admin. Return to cart and remove unavailable items before placing the order.", false);

        // employee details
        DataTable u = Db.Table(
            @"SELECT l.Email, d.FullName, d.PhoneNumber, d.Department, d.Building, d.[Floor] AS Fl, d.DeskNo
              FROM UserLogin l LEFT JOIN UserDetails d ON d.UserId = l.UserId WHERE l.UserId=@u", Db.P("@u", UserId));
        if (u.Rows.Count > 0)
        {
            DataRow r = u.Rows[0];
            litDetails.Text = Detail("Name", r["FullName"]) + Detail("Phone", r["PhoneNumber"]) + Detail("Email", r["Email"]) +
                              Detail("Department", r["Department"]) + Detail("Building / Floor", Join(r["Building"], r["Fl"])) + Detail("Desk / Table", r["DeskNo"]);
        }

        // coupon
        decimal discount = 0;
        string code = hfCoupon.Value;
        if (!string.IsNullOrEmpty(code))
        {
            string err;
            discount = Canteen.CouponDiscount(null, null, UserId, code, subtotal, out err);
            if (err != null)
            {
                hfCoupon.Value = "";
                code = "";
                discount = 0;
                ShowCoupon(err, false);
            }
        }
        pnlDisc.Visible = discount > 0;
        btnRemoveCoupon.Visible = discount > 0;
        litCode.Text = Ui.E(code);
        litDiscount.Text = discount.ToString("0.00");
        litSubtotal.Text = subtotal.ToString("0.00");
        litTotal.Text = (subtotal - discount).ToString("0.00");
    }

    private static string Detail(string label, object value)
    {
        string v = value == null || value == DBNull.Value || value.ToString().Trim() == "" ? "<span class='text-muted'>Not set</span>" : Ui.E(value);
        return "<div><small>" + label + "</small><b>" + v + "</b></div>";
    }

    private static object Join(object a, object b)
    {
        string x = a == DBNull.Value ? "" : (string)a, y = b == DBNull.Value ? "" : (string)b;
        if (x == "" && y == "") return DBNull.Value;
        return (x + (x != "" && y != "" ? " / " : "") + y);
    }

    private void ShowCoupon(string text, bool ok)
    {
        lblCoupon.Text = text;
        lblCoupon.CssClass = (ok ? "small fw-bold text-success" : "small fw-bold text-danger") + " d-block";
        lblCoupon.Visible = true;
    }

    protected void btnApply_Click(object sender, EventArgs e)
    {
        string code = txtCoupon.Text.Trim().ToUpper();
        DataTable t = Db.Table(@"SELECT ct.Quantity, f.Price, f.IsAvailable, f.AvailabilityType,
                                       c.IsEnabled AS CategoryEnabled, c.StartTime, c.EndTime
                                FROM Cart ct JOIN FoodItem f ON f.FoodId=ct.FoodId
                                JOIN Category c ON c.CategoryId=f.CategoryId WHERE ct.UserId=@u", Db.P("@u", UserId));
        decimal cartSubtotal = 0;
        foreach (DataRow row in t.Rows)
            if (Canteen.IsFoodOrderableRow(row)) cartSubtotal += Convert.ToInt32(row["Quantity"]) * Convert.ToDecimal(row["Price"]);
        string err;
        decimal d = Canteen.CouponDiscount(null, null, UserId, code, cartSubtotal, out err);
        if (err != null) { hfCoupon.Value = ""; Bind(); ShowCoupon(err, false); return; }
        hfCoupon.Value = code;
        Bind();
        ShowCoupon("Coupon applied. You save \u20B9" + d.ToString("0.00") + ".", true);
    }

    protected void btnRemoveCoupon_Click(object sender, EventArgs e)
    {
        hfCoupon.Value = "";
        txtCoupon.Text = "";
        Bind();
    }

    protected void btnPlace_Click(object sender, EventArgs e)
    {
        string method = Request.Form["pay"] == "Cash" ? "Cash" : "UPI";
        string err;
        int orderId = Canteen.PlaceOrder(UserId, method, hfCoupon.Value, out err);
        if (orderId == 0)
        {
            if (err == null)
            {
                // a double click: the first request already placed the order -> show its token
                int recent = Canteen.RecentOrderId(UserId, 20);
                if (recent > 0) Response.Redirect("~/OrderSuccess.aspx?id=" + recent);
                err = "There is nothing orderable in your cart (items may be sold out).";
            }
            else hfCoupon.Value = "";
            Bind();
            Msg(lblMsg, err, false);
            return;
        }
        Response.Redirect("~/OrderSuccess.aspx?id=" + orderId);
    }
}
