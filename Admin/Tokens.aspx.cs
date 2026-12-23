using System;
using System.Web.UI.WebControls;

public partial class AdminTokens : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind("");
    }

    private void Bind(string search)
    {
        // the characters % _ [ have a special meaning inside LIKE; escape them so they are searched literally
        string escaped = search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        rptTokens.DataSource = Db.Table(
            @"SELECT TOP 100 tk.TokenNumber, tk.OrderId, tk.GeneratedDate, tk.CollectionTime, o.OrderStatus, d.FullName
              FROM Token tk JOIN [Order] o ON o.OrderId = tk.OrderId LEFT JOIN UserDetails d ON d.UserId = o.UserId
              WHERE tk.TokenNumber LIKE '%' + @s + '%' ORDER BY tk.TokenId DESC", Db.P("@s", escaped));
        rptTokens.DataBind();
    }

    protected void btnSearch_Click(object sender, EventArgs e) { Bind(txtSearch.Text.Trim()); }
    protected void btnAll_Click(object sender, EventArgs e) { txtSearch.Text = ""; Bind(""); }

    protected void rptTokens_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "Collect") return;
        int orderId = int.Parse((string)e.CommandArgument);
        string error = Canteen.SetOrderStatus(orderId, "Collected");
        if (error == null) Msg(lblMsg, "Order #" + orderId + " marked as collected.", true);
        else Msg(lblMsg, error, false);
        Bind(txtSearch.Text.Trim());
    }
}
