using System;
using System.Security.Cryptography;
using System.Text;

/// <summary>Secure random tokens and hashing for them.</summary>
public static class Tokens
{
    public static string NewToken()
    {
        byte[] b = new byte[32];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
        return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static string Sha256(string text)
    {
        using (SHA256 sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""))).Replace("-", "");
    }
}
