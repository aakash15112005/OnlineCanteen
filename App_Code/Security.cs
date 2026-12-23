using System;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

/// <summary>
/// Password hashing and password rules.
/// New hashes: "sha256:ITERATIONS:salt:hash" (PBKDF2-HMAC-SHA256).
/// Old hashes "ITERATIONS:salt:hash" (PBKDF2-HMAC-SHA1) are still accepted and are upgraded at the next login.
/// </summary>
public static class Security
{
    private const int Iterations = 100000;
    private const string Algo = "sha256";

    public static string HashPassword(string password)
    {
        byte[] salt = new byte[16];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
        byte[] hash = Derive(password, salt, Iterations, true);
        return Algo + ":" + Iterations + ":" + Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public static bool Verify(string password, string stored)
    {
        if (string.IsNullOrEmpty(stored) || password == null) return false;
        try
        {
            string[] parts = stored.Split(':');
            bool sha256;
            int iter;
            byte[] salt, expected;
            if (parts.Length == 4 && parts[0] == Algo)
            {
                sha256 = true;
                if (!int.TryParse(parts[1], out iter)) return false;
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            else if (parts.Length == 3)
            {
                sha256 = false;   // legacy format
                if (!int.TryParse(parts[0], out iter)) return false;
                salt = Convert.FromBase64String(parts[1]);
                expected = Convert.FromBase64String(parts[2]);
            }
            else return false;
            if (iter < 1) return false;

            byte[] actual = Derive(password, salt, iter, sha256);
            if (actual.Length != expected.Length) return false;
            int diff = 0;
            for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expected[i];
            return diff == 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>True when the stored hash uses the old algorithm or too few iterations.</summary>
    public static bool NeedsRehash(string stored)
    {
        if (string.IsNullOrEmpty(stored)) return false;
        string[] parts = stored.Split(':');
        if (parts.Length != 4 || parts[0] != Algo) return true;
        int iter;
        return !int.TryParse(parts[1], out iter) || iter < Iterations;
    }

    private static byte[] Derive(string password, byte[] salt, int iterations, bool sha256)
    {
        if (sha256)
        {
            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }
        using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, iterations))
            return kdf.GetBytes(32);
    }

    // used to keep the "unknown e-mail" path as slow as the "wrong password" path (stops user enumeration by timing)
    private static string dummy;
    public static void BurnTime(string password)
    {
        if (dummy == null) dummy = HashPassword("dummy-password-1");
        Verify(password ?? "", dummy);
    }

    private static readonly Regex Letter = new Regex("[A-Za-z]", RegexOptions.Compiled);
    private static readonly Regex Digit = new Regex("[0-9]", RegexOptions.Compiled);

    /// <summary>Returns null when the password is acceptable, otherwise the message to show.</summary>
    public static string PasswordError(string pw)
    {
        if (string.IsNullOrEmpty(pw) || pw.Length < 8) return "Password must have at least 8 characters.";
        if (pw.Length > 100) return "Password is too long (maximum 100 characters).";
        if (!Letter.IsMatch(pw) || !Digit.IsMatch(pw)) return "Password must contain at least one letter and one number.";
        return null;
    }

    /// <summary>Random temporary password (letters and digits, no look-alike characters).</summary>
    public static string TempPassword()
    {
        const string chars = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            while (true)
            {
                byte[] b = new byte[10];
                rng.GetBytes(b);
                char[] c = new char[10];
                for (int i = 0; i < c.Length; i++) c[i] = chars[b[i] % chars.Length];
                string s = new string(c);
                if (PasswordError(s) == null) return s;
            }
        }
    }
}
