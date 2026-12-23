using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class AdminOrders : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;
        ddlStatus.Items.Add(new ListItem("All", ""));
        foreach (string s in Canteen.OrderStatuses) ddlStatus.Items.Add(s);
        string st = Request.QueryString["status"] ?? "";
        ddlStatus.SelectedValue = ddlStatus.Items.FindByValue(st) == null ? "" : st;
        Bind();
    }

    private void Bind()
    {
        string sql = @"SELECT TOP 200 o.OrderId, o.OrderDate, o.TotalAmount, o.OrderStatus,
                              o.PreparationStartedAt, o.EstimatedReadyAt,
                              CASE WHEN o.OrderStatus <> 'Preparing' OR o.EstimatedReadyAt IS NULL OR o.EstimatedReadyAt <= GETDATE() THEN 0
                                   ELSE DATEDIFF(SECOND, GETDATE(), o.EstimatedReadyAt) END AS PrepSeconds,
                              d.FullName, p.PaymentMethod, p.PaymentStatus, tk.TokenNumber
                       FROM [Order] o JOIN Payment p ON p.OrderId = o.OrderId
                       LEFT JOIN UserDetails d ON d.UserId = o.UserId LEFT JOIN Token tk ON tk.OrderId = o.OrderId WHERE 1=1";
        System.Collections.Generic.List<System.Data.SqlClient.SqlParameter> ps = new System.Collections.Generic.List<System.Data.SqlClient.SqlParameter>();
        if (ddlStatus.SelectedValue != "") { sql += " AND o.OrderStatus=@s"; ps.Add(Db.P("@s", ddlStatus.SelectedValue)); }
        DateTime day;
        if (DateTime.TryParse(txtDate.Text, out day)) { sql += " AND CAST(o.OrderDate AS DATE)=@d"; ps.Add(Db.P("@d", day.Date)); }
        sql += " ORDER BY o.OrderDate DESC";
        DataTable t = Db.Table(sql, ps.ToArray());
        rptOrders.DataSource = t;
        rptOrders.DataBind();
        lblEmpty.Visible = t.Rows.Count == 0;
        lblLimit.Visible = t.Rows.Count >= 200;
    }

    protected void btnRefresh_Click(object sender, EventArgs e) { Bind(); }

    protected void Filter_Changed(object sender, EventArgs e) { Bind(); }

    protected void btnClear_Click(object sender, EventArgs e)
    {
        ddlStatus.SelectedValue = "";
        txtDate.Text = "";
        Bind();
    }

    protected void rptOrders_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "Save") return;
        int id = int.Parse((string)e.CommandArgument);
        string status = ((DropDownList)e.Item.FindControl("ddlRowStatus")).SelectedValue;
        string error = Canteen.SetOrderStatus(id, status);
        if (error == null) Msg(lblMsg, "Order #" + id + " is now " + status + ".", true);
        else Msg(lblMsg, error, false);
        Bind();
    }
}
