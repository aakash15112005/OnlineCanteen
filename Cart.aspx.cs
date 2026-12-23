using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class CartPage : EmployeePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    private void Bind()
    {
        DataTable t = Db.Table(
            @"SELECT ct.CartId, f.FoodName, f.Price, f.Image, f.IsAvailable, f.AvailabilityType,
                     c.IsEnabled AS CategoryEnabled, c.StartTime, c.EndTime, ct.Quantity
              FROM Cart ct JOIN FoodItem f ON f.FoodId = ct.FoodId
              JOIN Category c ON c.CategoryId=f.CategoryId
              WHERE ct.UserId=@u ORDER BY ct.CartId", Db.P("@u", UserId));
        if (!t.Columns.Contains("CanOrder")) t.Columns.Add("CanOrder", typeof(bool));
        if (!t.Columns.Contains("Amount")) t.Columns.Add("Amount", typeof(decimal));
        decimal total = 0; int items = 0; bool anyUnavailable = false;
        foreach (DataRow r in t.Rows)
        {
            bool can = Canteen.IsFoodOrderableRow(r);
            r["CanOrder"] = can;
            decimal amount = can ? Convert.ToInt32(r["Quantity"]) * Convert.ToDecimal(r["Price"]) : 0m;
            r["Amount"] = amount;
            if (can) { total += amount; items += Convert.ToInt32(r["Quantity"]); }
            else anyUnavailable = true;
        }
        pnlCart.Visible = t.Rows.Count > 0;
        pnlEmpty.Visible = t.Rows.Count == 0;
        rptCart.DataSource = t;
        rptCart.DataBind();
        litCount.Text = items.ToString();
        litSubtotal.Text = total.ToString("0.00");
        litTotal.Text = total.ToString("0.00");
        lnkCheckout.Enabled = items > 0 && !anyUnavailable;
        lnkCheckout.CssClass = "btn btn-primary btn-lg w-100" + (lnkCheckout.Enabled ? "" : " disabled");
        if (anyUnavailable)
            Msg(lblMsg, "Some items are currently unavailable because their category is closed or the item is disabled. Remove those items before checkout.", false);
    }

    protected void rptCart_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int cartId;
        if (!int.TryParse((string)e.CommandArgument, out cartId)) return;
        if (e.CommandName == "Remove")
        {
            Db.Exec("DELETE FROM Cart WHERE CartId=@c AND UserId=@u", Db.P("@c", cartId), Db.P("@u", UserId));
        }
        else if (e.CommandName == "Inc")
        {
            Db.Exec("UPDATE Cart SET Quantity = CASE WHEN Quantity >= 50 THEN 50 ELSE Quantity + 1 END WHERE CartId=@c AND UserId=@u",
                Db.P("@c", cartId), Db.P("@u", UserId));
        }
        else if (e.CommandName == "Dec")
        {
            // one tap below 1 removes the line
            Db.Exec(@"IF EXISTS (SELECT 1 FROM Cart WHERE CartId=@c AND UserId=@u AND Quantity > 1)
                          UPDATE Cart SET Quantity = Quantity - 1 WHERE CartId=@c AND UserId=@u
                      ELSE DELETE FROM Cart WHERE CartId=@c AND UserId=@u",
                Db.P("@c", cartId), Db.P("@u", UserId));
        }
        Response.Redirect("~/Cart.aspx");
    }
}
