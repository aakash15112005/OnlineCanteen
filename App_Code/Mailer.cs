using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Web;

/// <summary>Sends the password reset e-mail (settings are in Web.config appSettings).</summary>
public static class Mailer
{
    private static string S(string key) { return (ConfigurationManager.AppSettings[key] ?? "").Trim(); }

    /// <summary>
    /// With SMTP configured the mail is sent right away (15 second limit) and the result, success or the exact error,
    /// is written to App_Data\errors.log. Without SMTP, requests from this computer only save the mail as a .eml file
    /// in App_Data\mail so the feature can be tested.
    /// </summary>
    public static bool SendReset(HttpContext ctx, string to, string token)
    {
        bool smtp = S("SmtpHost").Length > 0;
        string site = S("SiteUrl").TrimEnd('/');
        if (site.Length == 0)
        {
            // never build an e-mailed link from the request's Host header on a real server
            if (smtp || !ctx.Request.IsLocal) { Log.Write("Reset mail not sent: set SiteUrl in Web.config."); return false; }
            site = ctx.Request.Url.GetLeftPart(UriPartial.Authority) + ctx.Request.ApplicationPath.TrimEnd('/');
        }
        if (!smtp && !ctx.Request.IsLocal) { Log.Write("Reset mail not sent: set SmtpHost in Web.config."); return false; }

        string from = S("SmtpFrom").Length > 0 ? S("SmtpFrom") : (S("SmtpUser").Length > 0 ? S("SmtpUser") : "no-reply@ocps.local");
        MailMessage m = new MailMessage(from, to);
        m.Subject = "Reset your OCPS password";
        m.Body = "Hello,\r\n\r\nOpen this link to set a new password. It works once and expires in " + ResetMinutes +
                 " minutes:\r\n\r\n" + site + "/ResetPassword.aspx?token=" + token +
                 "\r\n\r\nIf you did not ask for this, ignore this e-mail.\r\n";

        SmtpClient client = new SmtpClient();
        if (smtp)
        {
            int port;
            client.Host = S("SmtpHost");
            client.Port = int.TryParse(S("SmtpPort"), out port) ? port : 587;
            client.EnableSsl = !S("SmtpSsl").Equals("false", StringComparison.OrdinalIgnoreCase);
            client.Timeout = 15000;
            client.UseDefaultCredentials = false;   // must be set BEFORE Credentials
            client.Credentials = new NetworkCredential(S("SmtpUser"), S("SmtpPassword").Replace(" ", ""));
            // Gmail needs TLS 1.2
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            return Send(client, m, to, true);
        }
        else
        {
            string dir = ctx.Server.MapPath("~/App_Data/mail");
            Directory.CreateDirectory(dir);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = dir;
            return Send(client, m, to, false);
        }
    }

    public const int ResetMinutes = 30;

    private static bool Send(SmtpClient client, MailMessage m, string to, bool real)
    {
        try
        {
            using (m) client.Send(m);
            if (real) Log.Write("Reset mail sent OK to " + to);
            return true;
        }
        catch (Exception ex)
        {
            string detail = ex.Message;
            for (Exception i = ex.InnerException; i != null; i = i.InnerException) detail += " | " + i.Message;
            Log.Write("Reset mail FAILED to " + to + ": " + detail);
            return false;
        }
    }
}
