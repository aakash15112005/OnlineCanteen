using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;

/// <summary>
/// "Sign in with Google" (OAuth 2.0 / OpenID Connect through Google Identity Services).
/// The browser receives a signed ID token; this class verifies it on the server. No client secret is needed.
/// </summary>
public static class GoogleAuth
{
    private const string CertsUrl = "https://www.googleapis.com/oauth2/v3/certs";
    private static readonly object Gate = new object();
    private static ArrayList keys;
    private static DateTime keysUntil;

    public static string ClientId
    {
        get { return (ConfigurationManager.AppSettings["GoogleClientId"] ?? "").Trim(); }
    }

    /// <summary>One-time value that ties a Google token to this browser session (blocks replay and login CSRF).</summary>
    public static string Nonce(HttpContext ctx)
    {
        string n = ctx.Session["GoogleNonce"] as string;
        if (n == null) ctx.Session["GoogleNonce"] = n = Tokens.NewToken();
        return n;
    }

    /// <summary>Verifies the token, then finds, links or creates the account and signs in. Returns an error message or null.</summary>
    public static string SignIn(HttpContext ctx, string credential, out int userId)
    {
        userId = 0;
        const string failed = "Google sign-in failed. Please try again.";
        Dictionary<string, object> claims;
        try
        {
            claims = Verify(credential, ClientId, ctx.Session["GoogleNonce"] as string, GetKeys(Header(credential, "kid")));
        }
        catch (Exception ex)
        {
            Log.Write("Google sign-in: " + ex.Message);
            return failed;
        }

        string sub = Text(claims, "sub");
        string email = Text(claims, "email");
        string name = Text(claims, "name");
        if (name.Length == 0) name = email;
        if (name.Length > 100) name = name.Substring(0, 100);
        if (sub.Length == 0 || email.Length == 0 || email.Length > 100 || !IsTrue(claims, "email_verified")) return failed;

        // Google is the authority for an address only for Gmail and Google Workspace accounts.
        bool authoritative = email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || Text(claims, "hd").Length > 0;

        DataRow r = Accounts.ByGoogle(sub);
        if (r == null)
        {
            r = Accounts.ByEmail(email);
            if (r != null)
            {
                if (!authoritative) return "An account with this email exists. Please log in with your password.";
                if (r["GoogleSubject"] != DBNull.Value) return "This email is linked to a different Google account.";
                Db.Exec("UPDATE UserLogin SET GoogleSubject=@g WHERE UserId=@u AND GoogleSubject IS NULL",
                    Db.P("@g", sub), Db.P("@u", (int)r["UserId"]));
            }
            else
            {
                try
                {
                    // no usable password: "google:..." never verifies. The user can set one with Forgot password.
                    r = Accounts.ById(Accounts.Create(email, "google:" + Tokens.NewToken(), name, "", sub));
                }
                catch (SqlException ex)
                {
                    if (!Db.IsDuplicate(ex)) throw;
                    r = Accounts.ByEmail(email);
                    if (r == null) return failed;
                }
            }
        }
        if (!(bool)r["IsActive"]) return "This account has been deactivated. Please contact the canteen admin.";

        userId = (int)r["UserId"];
        Accounts.StartSession(ctx, r);
        return null;
    }

    /// <summary>Checks signature (RS256), issuer, audience, expiry and nonce. Throws when anything is wrong.</summary>
    public static Dictionary<string, object> Verify(string token, string clientId, string nonce, ArrayList jwks)
    {
        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(nonce)) throw new Exception("not configured or session expired");
        string[] p = (token ?? "").Split('.');
        if (p.Length != 3) throw new Exception("malformed token");
        if (Header(token, "alg") != "RS256") throw new Exception("unexpected algorithm");
        string kid = Header(token, "kid");

        bool signed = false;
        foreach (Dictionary<string, object> k in jwks)
        {
            if (Text(k, "kid") != kid) continue;
            using (RSA rsa = RSA.Create())
            {
                rsa.ImportParameters(new RSAParameters { Modulus = Decode(Text(k, "n")), Exponent = Decode(Text(k, "e")) });
                signed = rsa.VerifyData(Encoding.ASCII.GetBytes(p[0] + "." + p[1]), Decode(p[2]),
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
        }
        if (!signed) throw new Exception("bad signature");

        Dictionary<string, object> c = Json(Encoding.UTF8.GetString(Decode(p[1])));
        string iss = Text(c, "iss");
        if (iss != "accounts.google.com" && iss != "https://accounts.google.com") throw new Exception("wrong issuer");
        if (Text(c, "aud") != clientId) throw new Exception("wrong audience");
        long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        if (!c.ContainsKey("exp") || Convert.ToInt64(c["exp"]) < now - 60) throw new Exception("token expired");
        if (Text(c, "nonce") != nonce) throw new Exception("nonce mismatch");
        return c;
    }

    private static ArrayList GetKeys(string kid)
    {
        lock (Gate)
        {
            bool known = false;
            if (keys != null)
                foreach (Dictionary<string, object> k in keys) if (Text(k, "kid") == kid) known = true;
            if (known && DateTime.UtcNow < keysUntil) return keys;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (WebClient w = new WebClient())
                keys = (ArrayList)Json(w.DownloadString(CertsUrl))["keys"];
            keysUntil = DateTime.UtcNow.AddHours(1);
            return keys;
        }
    }

    private static string Header(string token, string name)
    {
        return Text(Json(Encoding.UTF8.GetString(Decode((token ?? "").Split('.')[0]))), name);
    }

    private static Dictionary<string, object> Json(string s)
    {
        return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(s);
    }

    private static string Text(Dictionary<string, object> d, string key)
    {
        object o;
        return d != null && d.TryGetValue(key, out o) && o != null ? Convert.ToString(o) : "";
    }

    private static bool IsTrue(Dictionary<string, object> d, string key)
    {
        return string.Equals(Text(d, key), "true", StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] Decode(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
