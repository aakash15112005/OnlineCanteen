using System;
using System.Data;
using System.Text;

public partial class AdminReports : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;
        txtFrom.Text = DateTime.Today.AddDays(-6).ToString("yyyy-MM-dd");
        txtTo.Text = DateTime.Today.ToString("yyyy-MM-dd");
        Bind();
    }

    protected void btnShow_Click(object sender, EventArgs e) { Bind(); }

    /// <summary>Reads the two dates; a reversed range is swapped.</summary>
    private bool ReadRange(out DateTime from, out DateTime to)
    {
        if (!DateTime.TryParse(txtFrom.Text, out from)) from = DateTime.Today.AddDays(-6);
        if (!DateTime.TryParse(txtTo.Text, out to)) to = DateTime.Today;
        from = from.Date;
        to = to.Date;
        if (from > to)
        {
            DateTime x = from; from = to; to = x;
            txtFrom.Text = from.ToString("yyyy-MM-dd");
            txtTo.Text = to.ToString("yyyy-MM-dd");
            return true;
        }
        return false;
    }

    private void Bind()
    {
        DateTime from, to;
        bool swapped = ReadRange(out from, out to);
        DateTime toEx = to.AddDays(1);   // exclusive upper bound
        lblRange.Text = "Report from " + from.ToString("dd MMM yyyy") + " to " + to.ToString("dd MMM yyyy") +
            " (cancelled orders are excluded from revenue and item totals)." + (swapped ? " The dates were in the wrong order, so they were swapped." : "");

        litOrders.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM [Order] WHERE OrderDate >= @f AND OrderDate < @t", Db.P("@f", from), Db.P("@t", toEx)));
        litRevenue.Text = Convert.ToDecimal(Db.Scalar(
            @"SELECT ISNULL(SUM(p.Amount),0) FROM Payment p JOIN [Order] o ON o.OrderId=p.OrderId
              WHERE p.PaymentStatus='Success' AND o.OrderStatus<>'Cancelled' AND o.OrderDate >= @f AND o.OrderDate < @t", Db.P("@f", from), Db.P("@t", toEx))).ToString("0.00");
        litPending.Text = Convert.ToDecimal(Db.Scalar(
            @"SELECT ISNULL(SUM(p.Amount),0) FROM Payment p JOIN [Order] o ON o.OrderId=p.OrderId
              WHERE p.PaymentStatus<>'Success' AND o.OrderStatus<>'Cancelled' AND o.OrderDate >= @f AND o.OrderDate < @t", Db.P("@f", from), Db.P("@t", toEx))).ToString("0.00");
        litItems.Text = Convert.ToString(Db.Scalar(
            @"SELECT ISNULL(SUM(oi.Quantity),0) FROM OrderItem oi JOIN [Order] o ON o.OrderId=oi.OrderId
              WHERE o.OrderStatus<>'Cancelled' AND o.OrderDate >= @f AND o.OrderDate < @t", Db.P("@f", from), Db.P("@t", toEx)));

        rptStatus.DataSource = Db.Table(
            "SELECT OrderStatus, COUNT(*) AS Cnt FROM [Order] WHERE OrderDate >= @f AND OrderDate < @t GROUP BY OrderStatus", Db.P("@f", from), Db.P("@t", toEx));
        rptStatus.DataBind();
        rptMethod.DataSource = Db.Table(
            @"SELECT p.PaymentMethod, p.PaymentStatus, COUNT(*) AS Cnt, SUM(p.Amount) AS Total FROM Payment p JOIN [Order] o ON o.OrderId=p.OrderId
              WHERE o.OrderStatus<>'Cancelled' AND o.OrderDate >= @f AND o.OrderDate < @t GROUP BY p.PaymentMethod, p.PaymentStatus", Db.P("@f", from), Db.P("@t", toEx));
        rptMethod.DataBind();
        rptTop.DataSource = Db.Table(
            @"SELECT TOP 10 f.FoodName, SUM(oi.Quantity) AS Qty, SUM(oi.Amount) AS Total
              FROM OrderItem oi JOIN [Order] o ON o.OrderId=oi.OrderId JOIN FoodItem f ON f.FoodId=oi.FoodId
              WHERE o.OrderStatus<>'Cancelled' AND o.OrderDate >= @f AND o.OrderDate < @t
              GROUP BY f.FoodName ORDER BY Qty DESC", Db.P("@f", from), Db.P("@t", toEx));
        rptTop.DataBind();
    }

    /// <summary>Downloads every order of the selected date range as a CSV file (opens in Excel).</summary>
    protected void btnCsv_Click(object sender, EventArgs e)
    {
        DateTime from, to;
        ReadRange(out from, out to);
        DataTable t = Db.Table(
            @"SELECT o.OrderId, tk.TokenNumber, d.FullName, o.OrderDate, o.OrderStatus, p.PaymentMethod, p.PaymentStatus, o.TotalAmount
              FROM [Order] o JOIN Payment p ON p.OrderId = o.OrderId
              LEFT JOIN Token tk ON tk.OrderId = o.OrderId LEFT JOIN UserDetails d ON d.UserId = o.UserId
              WHERE o.OrderDate >= @f AND o.OrderDate < @t ORDER BY o.OrderDate",
            Db.P("@f", from), Db.P("@t", to.AddDays(1)));

        StringBuilder sb = new StringBuilder();
        sb.Append("Order,Token,Employee,Order date,Order status,Payment method,Payment status,Total (INR)\r\n");
        foreach (DataRow r in t.Rows)
        {
            sb.Append(r["OrderId"]).Append(',')
              .Append(Csv(r["TokenNumber"])).Append(',')
              .Append(Csv(r["FullName"])).Append(',')
              .Append(((DateTime)r["OrderDate"]).ToString("yyyy-MM-dd HH:mm")).Append(',')
              .Append(Csv(r["OrderStatus"])).Append(',')
              .Append(Csv(r["PaymentMethod"])).Append(',')
              .Append(Csv(r["PaymentStatus"])).Append(',')
              .Append(((decimal)r["TotalAmount"]).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append("\r\n");
        }

        Response.Clear();
        Response.ContentType = "text/csv";
        Response.AddHeader("Content-Disposition", "attachment; filename=orders_" + from.ToString("yyyyMMdd") + "_" + to.ToString("yyyyMMdd") + ".csv");
        Response.BinaryWrite(new UTF8Encoding(true).GetPreamble());   // BOM, so Excel shows names correctly
        Response.BinaryWrite(new UTF8Encoding(false).GetBytes(sb.ToString()));
        Response.End();
    }

    /// <summary>Quotes a value for CSV and neutralises spreadsheet formulas (a name starting with = + - @ would otherwise run in Excel).</summary>
    private static string Csv(object value)
    {
        string s = value == null || value == DBNull.Value ? "" : value.ToString();
        if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
