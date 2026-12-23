using System;
using System.Web.UI.WebControls;

public partial class AdminPayments : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    private void Bind()
    {
        rptPay.DataSource = Db.Table(
            @"SELECT TOP 200 p.PaymentId, p.OrderId, p.PaymentMethod, p.PaymentStatus, p.Amount, d.FullName, o.OrderStatus
              FROM Payment p JOIN [Order] o ON o.OrderId = p.OrderId LEFT JOIN UserDetails d ON d.UserId = o.UserId
              ORDER BY p.PaymentId DESC");
        rptPay.DataBind();
    }

    protected void rptPay_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "Confirm") return;
        int orderId = int.Parse((string)e.CommandArgument);
        if (Canteen.MarkPaymentSuccess(orderId))
            Msg(lblMsg, "Payment for order #" + orderId + " confirmed.", true);
        else
            Msg(lblMsg, "Nothing to confirm for order #" + orderId + ": it is already paid or it was cancelled.", false);
        Bind();
    }
}
