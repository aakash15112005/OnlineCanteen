using System;
using System.Data;
using System.Globalization;
using System.Text;

public partial class AdminDashboard : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        litTotal.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM [Order]"));
        litToday.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM [Order] WHERE CAST(OrderDate AS DATE)=CAST(GETDATE() AS DATE)"));
        litPending.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Pending'"));
        litPreparing.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Preparing'"));
        litReady.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Ready'"));
        litCompleted.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM [Order] WHERE OrderStatus='Collected'"));
        litUsers.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM UserLogin WHERE UserType='Employee'"));
        litFoods.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM FoodItem"));
        object rev = Db.Scalar(
            @"SELECT ISNULL(SUM(p.Amount),0) FROM Payment p JOIN [Order] o ON o.OrderId=p.OrderId
              WHERE p.PaymentStatus='Success' AND o.OrderStatus<>'Cancelled' AND CAST(o.OrderDate AS DATE)=CAST(GETDATE() AS DATE)");
        litRevenue.Text = Convert.ToDecimal(rev).ToString("0.00");
        object monthRev = Db.Scalar(
            @"SELECT ISNULL(SUM(p.Amount),0) FROM Payment p JOIN [Order] o ON o.OrderId=p.OrderId
              WHERE p.PaymentStatus='Success' AND o.OrderStatus<>'Cancelled'
                AND YEAR(o.OrderDate)=YEAR(GETDATE()) AND MONTH(o.OrderDate)=MONTH(GETDATE())");
        litMonthRevenue.Text = Convert.ToDecimal(monthRev).ToString("0.00");

        DataTable recent = Db.Table(
            @"SELECT TOP 8 o.OrderId, o.OrderDate, o.TotalAmount, o.OrderStatus, d.FullName, tk.TokenNumber
              FROM [Order] o LEFT JOIN UserDetails d ON d.UserId = o.UserId LEFT JOIN Token tk ON tk.OrderId = o.OrderId
              ORDER BY o.OrderDate DESC");
        rptRecent.DataSource = recent;
        rptRecent.DataBind();
        lblNone.Visible = recent.Rows.Count == 0;

        BindBars();
        BindStatus();
        BindTop();
    }

    private static string Pct(decimal part, decimal whole)
    {
        return whole <= 0 ? "0" : Math.Round(part * 100 / whole, 1).ToString(CultureInfo.InvariantCulture);
    }

    private void BindBars()
    {
        DataTable t = Db.Table(
            @"SELECT d.D, ISNULL(x.Rev,0) AS Rev, ISNULL(x.Cnt,0) AS Cnt
              FROM (SELECT CAST(DATEADD(DAY, -v.n, GETDATE()) AS DATE) AS D FROM (VALUES (0),(1),(2),(3),(4),(5),(6)) v(n)) d
              LEFT JOIN (SELECT CAST(o.OrderDate AS DATE) AS D,
                                SUM(CASE WHEN p.PaymentStatus='Success' THEN p.Amount ELSE 0 END) AS Rev, COUNT(*) AS Cnt
                         FROM [Order] o JOIN Payment p ON p.OrderId = o.OrderId
                         WHERE o.OrderStatus<>'Cancelled' AND o.OrderDate >= DATEADD(DAY, -6, CAST(GETDATE() AS DATE))
                         GROUP BY CAST(o.OrderDate AS DATE)) x ON x.D = d.D
              ORDER BY d.D");
        decimal max = 0;
        foreach (DataRow r in t.Rows) if ((decimal)r["Rev"] > max) max = (decimal)r["Rev"];
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < t.Rows.Count; i++)
        {
            DataRow r = t.Rows[i];
            decimal v = (decimal)r["Rev"];
            string ratio = max <= 0 ? "0" : Math.Round(v / max, 3).ToString(CultureInfo.InvariantCulture);
            sb.Append("<div class='bar" + (i == t.Rows.Count - 1 ? " today" : "") + "' title='" + r["Cnt"] + " orders'><span class='v'>" + (v > 0 ? "&#8377;" + v.ToString("0") : "") + "</span>" +
                      "<i style='height:calc((100% - 40px) * " + ratio + ");animation-delay:" + (i * 60) + "ms'></i><em>" + ((DateTime)r["D"]).ToString("ddd") + "</em></div>");
        }
        litBars.Text = sb.ToString();
    }

    private void BindStatus()
    {
        DataTable t = Db.Table("SELECT OrderStatus, COUNT(*) AS N FROM [Order] GROUP BY OrderStatus");
        decimal total = 0;
        foreach (DataRow r in t.Rows) total += Convert.ToInt32(r["N"]);
        StringBuilder sb = new StringBuilder();
        foreach (string s in Canteen.OrderStatuses)
        {
            int n = 0;
            foreach (DataRow r in t.Rows) if ((string)r["OrderStatus"] == s) n = Convert.ToInt32(r["N"]);
            sb.Append("<div class='hbar s-" + s + "'><div class='t'><span>" + Ui.E(Canteen.StatusLabel(s)) + "</span><span>" + n + "</span></div><div class='tr'><i style='width:" + Pct(n, total) + "%'></i></div></div>");
        }
        litStatus.Text = sb.ToString();
    }

    private void BindTop()
    {
        DataTable t = Db.Table(
            @"SELECT TOP 5 f.FoodName, SUM(oi.Quantity) AS Q
              FROM OrderItem oi JOIN [Order] o ON o.OrderId = oi.OrderId JOIN FoodItem f ON f.FoodId = oi.FoodId
              WHERE o.OrderStatus<>'Cancelled' GROUP BY f.FoodName ORDER BY SUM(oi.Quantity) DESC");
        if (t.Rows.Count == 0) { litTop.Text = "<p class='text-muted mb-0'>No sales yet.</p>"; return; }
        decimal max = Convert.ToDecimal(t.Rows[0]["Q"]);
        StringBuilder sb = new StringBuilder();
        foreach (DataRow r in t.Rows)
            sb.Append("<div class='hbar'><div class='t'><span>" + Ui.E(r["FoodName"]) + "</span><span>" + r["Q"] + "</span></div><div class='tr'><i style='width:" + Pct(Convert.ToDecimal(r["Q"]), max) + "%'></i></div></div>");
        litTop.Text = sb.ToString();
    }
}
