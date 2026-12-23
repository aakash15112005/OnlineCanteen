using System;
using System.IO;
using System.Web;

/// <summary>Very small file logger. Writes to App_Data/errors.log (that folder is never served to browsers).</summary>
public static class Log
{
    private static readonly object Gate = new object();

    public static void Write(string text)
    {
        try
        {
            string dir = HttpContext.Current != null
                ? HttpContext.Current.Server.MapPath("~/App_Data")
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
            lock (Gate)
            {
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "errors.log");
                FileInfo fi = new FileInfo(file);
                if (fi.Exists && fi.Length > 1024 * 1024)
                    File.Move(file, Path.Combine(dir, "errors-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".log"));
                File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text + Environment.NewLine);
            }
        }
        catch
        {
            // logging must never break the application
        }
    }

    public static void Write(Exception ex)
    {
        if (ex == null) return;
        string url = "";
        try { if (HttpContext.Current != null) url = HttpContext.Current.Request.RawUrl; } catch { }
        Write("ERROR " + url + Environment.NewLine + ex.ToString() + Environment.NewLine);
    }
}
