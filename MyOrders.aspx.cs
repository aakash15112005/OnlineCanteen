using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class MyOrdersPage : EmployeePage
{
    private string filter = "";

    protected void Page_Load(object sender, EventArgs e)
    {
        filter = Request.QueryString["f"] ?? "";
        if (filter != "active" && filter != "done" && filter != "cancelled") filter = "";
        if (!IsPostBack) Bind();
        BindChips();
    }

    private void BindChips()
    {
        string[] keys = new string[] { "", "active", "done", "cancelled" };
        string[] names = new string[] { "All", "Active", "Completed", "Cancelled" };
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < keys.Length; i++)
            sb.Append("<a class='chip" + (filter == keys[i] ? " active" : "") + "' href='" + ResolveUrl("~/MyOrders.aspx") + (keys[i] == "" ? "" : "?f=" + keys[i]) + "'>" + names[i] + "</a>");
        litChips.Text = sb.ToString();
    }

    protected void rptOrders_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int orderId;
        if (!int.TryParse((string)e.CommandArgument, out orderId)) return;
        if (e.CommandName == "Cancel")
        {
            if (Canteen.CancelOrder(orderId, UserId)) Msg(lblMsg, "Order #" + orderId + " has been cancelled.", true);
            else Msg(lblMsg, "Order #" + orderId + ": " + Canteen.CancelBlockedMessage, false);
            Bind();
        }
        else if (e.CommandName == "Reorder")
        {
            int n = Canteen.Reorder(UserId, orderId);
            if (n > 0) Response.Redirect("~/Cart.aspx");
            Msg(lblMsg, "None of the items from order #" + orderId + " are available right now.", false);
            Bind();
        }
    }

    private void Bind()
    {
        string where = filter == "active" ? " AND o.OrderStatus IN ('Pending','Preparing','Ready')"
                     : filter == "done" ? " AND o.OrderStatus = 'Collected'"
                     : filter == "cancelled" ? " AND o.OrderStatus = 'Cancelled'" : "";
        DataTable t = Db.Table(
            @"SELECT o.OrderId, o.OrderDate, o.TotalAmount, o.OrderStatus, p.PaymentMethod, p.PaymentStatus, tk.TokenNumber,
                     STUFF((SELECT ', ' + CAST(oi.Quantity AS VARCHAR(5)) + ' x ' + f.FoodName
                            FROM OrderItem oi JOIN FoodItem f ON f.FoodId = oi.FoodId WHERE oi.OrderId = o.OrderId
                            FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS Items
              FROM [Order] o JOIN Payment p ON p.OrderId = o.OrderId LEFT JOIN Token tk ON tk.OrderId = o.OrderId
              WHERE o.UserId=@u" + where + " ORDER BY o.OrderDate DESC", Db.P("@u", UserId));
        rptOrders.DataSource = t;
        rptOrders.DataBind();
        pnlEmpty.Visible = t.Rows.Count == 0;
    }
}
