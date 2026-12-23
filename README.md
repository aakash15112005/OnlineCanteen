# Online Pre-Order Canteen System (OCPS)

OCPS is a canteen pre-order web application built with ASP.NET Web Forms, C#, .NET Framework 4.7.2, SQL Server (ADO.NET), Bootstrap 5.3 and Font Awesome.

## Repository contents

- `OnlineCanteen.sln` — Visual Studio solution.
- `OnlineCanteen/` — Web Forms pages, C# code-behind, shared application code, styles, scripts and images.
- `OnlineCanteen/Database/` — database documentation and the available SQL migration script.
- `AUTH_UPGRADE.md`, `FIXES.md`, `PROJECT_REVIEW_AND_CHANGES.md`, `Test_Checklist.md` and other project notes.

## Requirements

- Windows with Visual Studio 2019 or a compatible Visual Studio version that supports ASP.NET Web Forms and .NET Framework 4.7.2.
- .NET Framework 4.7.2 developer/targeting pack.
- SQL Server, SQL Server Express or LocalDB.
- An existing OCPS database compatible with this application.

## Run locally

1. Clone or download this repository.
2. Open `OnlineCanteen.sln` in Visual Studio. If needed, you can instead use **File > Open > Web Site** and select the `OnlineCanteen` folder containing `Default.aspx`.
3. Open `OnlineCanteen/Web.config` and update the `OCPS` connection string for your SQL Server instance and database. The checked-in example uses `(localdb)\MSSQLLocalDB` and a database named `OCPS_DB`.
4. Ensure your SQL Server database already contains the schema and data required by OCPS. **This repository does not include a full database backup or a complete database-creation script.** The only included SQL file is `OnlineCanteen/Database/SmartAvailability_Update.sql`; it is a migration for an existing compatible OCPS database, not a standalone database installer.
5. If the database has not yet received this migration, open the SQL file in SQL Server Management Studio and execute it with the intended OCPS database selected. Review the script before running it on important data.
6. Build the website/solution and run it using Visual Studio.

## Configuration and secrets

- Never commit real passwords, SMTP app passwords, private keys, database credentials or deployment publishing profiles.
- The `SmtpPassword` value in the included `Web.config` is blank. Configure your own SMTP settings locally if you need email functionality. Do not commit your real credential.
- `GoogleClientId` is an OAuth client identifier, not a client secret. Configure authorized origins and redirect URIs in the Google Cloud project for your own deployment.
- Update the connection string and other environment-specific settings for your local setup.

## Database notes

`OnlineCanteen/Database/SmartAvailability_Update.sql` adds `FoodItem.AvailabilityType` and `Category.IsEnabled` when they are not already present. It sets Snacks items to `AllDay` and disables ordering for the listed Beverages, Desserts, Healthy and Combos collections/categories. Check the SQL comments and results against your intended database before applying it.

For database setup, use the original project database backup or full schema scripts supplied separately by the project team. Do not assume this repository alone can create a fresh database.

## Important

This repository contains application source code and the available migration/documentation files. A successful local run also depends on a correctly configured compatible SQL Server database and local configuration.
