<%@ WebHandler Language="C#" Class="OrderStatusHandler" %>
using System;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.SessionState;

/// <summary>Returns the signed-in employee's latest order states as JSON for in-place updates.</summary>
public class OrderStatusHandler : IHttpHandler, IReadOnlySessionState
{
    public void ProcessRequest(HttpContext ctx)
    {
        ctx.Response.ContentType = "application/json";
        ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        if (!Auth.IsValid(ctx, false, true))
        {
            ctx.Response.StatusCode = 401;
            return;
        }
        int userId = (int)ctx.Session["UserId"];
        DataTable t = Db.Table(
            @"SELECT o.OrderId, o.OrderStatus, p.PaymentStatus, o.EstimatedReadyAt,
                     CASE WHEN o.OrderStatus <> 'Preparing' OR o.EstimatedReadyAt IS NULL OR o.EstimatedReadyAt <= GETDATE() THEN 0
                          ELSE DATEDIFF(SECOND, GETDATE(), o.EstimatedReadyAt) END AS PrepSeconds
              FROM [Order] o JOIN Payment p ON p.OrderId=o.OrderId
              WHERE o.UserId=@u ORDER BY o.OrderId", Db.P("@u", userId));
        StringBuilder sb = new StringBuilder("{\"orders\":[");
        for (int i = 0; i < t.Rows.Count; i++)
        {
            DataRow r = t.Rows[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"id\":").Append(r["OrderId"])
              .Append(",\"status\":\"").Append(Convert.ToString(r["OrderStatus"])).Append("\"")
              .Append(",\"payment\":\"").Append(Convert.ToString(r["PaymentStatus"])).Append("\"")
              .Append(",\"prepSeconds\":").Append(r["PrepSeconds"])
              .Append(",\"estimatedReady\":\"")
              .Append(r["EstimatedReadyAt"] == DBNull.Value ? "" : ((DateTime)r["EstimatedReadyAt"]).ToString("hh:mm tt", CultureInfo.InvariantCulture))
              .Append("\"}");
        }
        ctx.Response.Write(sb.Append("]}").ToString());
    }

    public bool IsReusable { get { return false; } }
}
