using System;
using System.Configuration;
using System.Data.SqlClient;

/// <summary>
/// Runs once the database is reachable: adds columns that newer versions of the app need
/// (so an older OCPS_DB keeps working) and creates the default admin account when none exists.
/// If the database is not there yet (script not run), it simply tries again on the next call.
/// </summary>
public static class Bootstrap
{
    private static readonly object Gate = new object();
    private static bool ready;
    private static DateTime lastTry = DateTime.MinValue;

    public static void EnsureReady()
    {
        if (ready) return;
        lock (Gate)
        {
            if (ready) return;
            if ((DateTime.UtcNow - lastTry).TotalSeconds < 10) return;   // do not hammer / spam the log
            lastTry = DateTime.UtcNow;
            try
            {
                CreateDatabase();
                Upgrade();
                RunScript("~/Database/MoreFood.sql");
                RunScript("~/Database/Upgrade_v3.sql");
                RunScript("~/Database/RemoveNonVeg.sql");
                RunScript("~/Database/Upgrade_v4_auth.sql");
                SeedAdmin();
                ready = true;
            }
            catch (Exception ex)
            {
                Log.Write("Bootstrap: database not ready (run Database\\OCPS_Database.sql). " + ex.Message);
            }
        }
    }

    // First run: builds OCPS_DB from Database\OCPS_Database.sql, so no manual SQL step is needed.
    private static void CreateDatabase()
    {
        SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(Db.ConnStr);
        if (b.InitialCatalog != "OCPS_DB") return;
        b.InitialCatalog = "master";
        using (SqlConnection c = new SqlConnection(b.ConnectionString))
        {
            c.Open();
            if (new SqlCommand("SELECT OBJECT_ID('OCPS_DB.dbo.Token')", c).ExecuteScalar() != DBNull.Value) return;
            string sql = System.IO.File.ReadAllText(System.Web.Hosting.HostingEnvironment.MapPath("~/Database/OCPS_Database.sql"));
            foreach (string part in System.Text.RegularExpressions.Regex.Split(sql, @"(?m)^\s*GO\s*$"))
                if (part.Trim().Length > 0) new SqlCommand(part, c).ExecuteNonQuery();
        }
    }

    /// <summary>Runs a .sql file batch by batch (GO separators). The "USE database" line is dropped, so the connection string decides the database.</summary>
    private static void RunScript(string virtualPath)
    {
        string path = System.Web.Hosting.HostingEnvironment.MapPath(virtualPath);
        if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return;
        string sql = System.IO.File.ReadAllText(path);
        sql = System.Text.RegularExpressions.Regex.Replace(sql, @"(?mi)^\s*USE\s+\w+\s*;?\s*$", "");
        foreach (string part in System.Text.RegularExpressions.Regex.Split(sql, @"(?m)^\s*GO\s*$"))
            if (part.Trim().Length > 0) Db.Exec(part);
    }

    private static void Upgrade()
    {
        Db.Exec(@"IF COL_LENGTH('dbo.UserLogin','FailedAttempts') IS NULL
                      ALTER TABLE dbo.UserLogin ADD FailedAttempts INT NOT NULL CONSTRAINT DF_UserLogin_Failed DEFAULT 0");
        Db.Exec(@"IF COL_LENGTH('dbo.UserLogin','LockoutUntil') IS NULL
                      ALTER TABLE dbo.UserLogin ADD LockoutUntil DATETIME NULL");
        Db.Exec(@"IF COL_LENGTH('dbo.UserLogin','MustChangePassword') IS NULL
                      ALTER TABLE dbo.UserLogin ADD MustChangePassword BIT NOT NULL CONSTRAINT DF_UserLogin_MustChange DEFAULT 0");
        Db.Exec(@"IF COL_LENGTH('dbo.Order','PreparationStartedAt') IS NULL
                      ALTER TABLE dbo.[Order] ADD PreparationStartedAt DATETIME NULL");
        Db.Exec(@"IF COL_LENGTH('dbo.Order','EstimatedReadyAt') IS NULL
                      ALTER TABLE dbo.[Order] ADD EstimatedReadyAt DATETIME NULL");

        // Smart food availability: AllDay items bypass meal-slot timing; category items follow IST schedules.
        Db.Exec(@"IF COL_LENGTH('dbo.FoodItem','AvailabilityType') IS NULL
                  ALTER TABLE dbo.FoodItem ADD AvailabilityType VARCHAR(20) NOT NULL
                      CONSTRAINT DF_FoodItem_AvailabilityType DEFAULT('CategoryTiming') WITH VALUES");
        Db.Exec(@"IF COL_LENGTH('dbo.Category','IsEnabled') IS NULL
                      ALTER TABLE dbo.Category ADD IsEnabled BIT NOT NULL
                          CONSTRAINT DF_Category_IsEnabled DEFAULT(1) WITH VALUES");

        // Snacks are available throughout canteen operating hours.
        Db.Exec(@"UPDATE f SET AvailabilityType='AllDay'
                  FROM dbo.FoodItem f INNER JOIN dbo.Category c ON c.CategoryId=f.CategoryId
                  WHERE LOWER(LTRIM(RTRIM(c.CategoryName)))='snacks'");
        // Remove legacy collections from employee ordering.
        Db.Exec(@"UPDATE f SET IsAvailable=0
                  FROM dbo.FoodItem f LEFT JOIN dbo.Category c ON c.CategoryId=f.CategoryId
                  WHERE LOWER(LTRIM(RTRIM(ISNULL(f.Collection,'')))) IN ('beverages','desserts','healthy','combos')
                     OR LOWER(LTRIM(RTRIM(ISNULL(c.CategoryName,'')))) IN
                        ('beverages','desserts','healthy','healthy food','combos','special combos')");
        Db.Exec(@"UPDATE c SET IsEnabled=0 FROM dbo.Category c
                  WHERE LOWER(LTRIM(RTRIM(c.CategoryName))) IN
                  ('beverages','desserts','healthy','healthy food','combos','special combos')");
    }

    private static void SeedAdmin()
    {
        if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM UserLogin WHERE UserType='Admin'")) > 0) return;

        // Default admin must change the password at first login (set ForceAdminPasswordChange=false in Web.config to disable for a demo).
        bool force = !string.Equals(ConfigurationManager.AppSettings["ForceAdminPasswordChange"], "false", StringComparison.OrdinalIgnoreCase);

        using (SqlConnection c = Db.Open())
        using (SqlTransaction tx = c.BeginTransaction())
        {
            try
            {
                int uid = Convert.ToInt32(Db.Scalar(c, tx,
                    @"INSERT INTO UserLogin (Email, PasswordHash, UserType, RegistrationDate, MustChangePassword)
                      VALUES (@e, @p, 'Admin', GETDATE(), @m); SELECT SCOPE_IDENTITY();",
                    Db.P("@e", "admin@canteen.com"), Db.P("@p", Security.HashPassword("Admin@123")), Db.P("@m", force)));
                Db.Exec(c, tx, "INSERT INTO UserDetails (UserId, FullName, PhoneNumber) VALUES (@u, 'Canteen Admin', '0000000000')", Db.P("@u", uid));
                Db.Exec(c, tx, "INSERT INTO Admin (UserId, AdminName, Role) VALUES (@u, 'Canteen Admin', 'Admin')", Db.P("@u", uid));
                tx.Commit();
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }
    }
}
