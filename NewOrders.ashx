<%@ WebHandler Language="C#" Class="NewOrdersHandler" %>
using System;
using System.Data;
using System.Web;
using System.Web.SessionState;

/// <summary>
/// Admin only: returns a short signature of the recent orders (count, newest id and a checksum of every status),
/// so the admin pages refresh when an order arrives OR when its status/payment changes (for example an employee cancels).
/// Background polling does not extend the login session (see Auth.IsValid).
/// </summary>
public class NewOrdersHandler : IHttpHandler, IReadOnlySessionState
{
    public void ProcessRequest(HttpContext ctx)
    {
        ctx.Response.ContentType = "text/plain";
        ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        if (!Auth.IsValid(ctx, false, true) || (string)ctx.Session["UserType"] != "Admin")
        {
            ctx.Response.StatusCode = 401;
            return;
        }
        DataTable t = Db.Table(
            @"SELECT COUNT(*) AS Cnt, ISNULL(MAX(o.OrderId),0) AS MaxId,
                     ISNULL(CHECKSUM_AGG(CHECKSUM(o.OrderId, o.OrderStatus, p.PaymentStatus)),0) AS Sig
              FROM [Order] o LEFT JOIN Payment p ON p.OrderId = o.OrderId
              WHERE o.OrderDate >= DATEADD(DAY, -2, GETDATE())");
        DataRow r = t.Rows[0];
        ctx.Response.Write(r["Cnt"] + ":" + r["MaxId"] + ":" + r["Sig"]);
    }

    public bool IsReusable { get { return false; } }
}
