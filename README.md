# OCPS – Online Pre-Order Canteen System

ASP.NET Web Forms application using C#, .NET Framework 4.7.2, SQL Server (ADO.NET), Bootstrap 5.3 and Font Awesome.

## Setup

1. Open `OnlineCanteen.sln` in Visual Studio 2019 or a compatible version. Alternatively, use **File > Open > Web Site** and select this `OnlineCanteen` folder.
2. Make sure the .NET Framework 4.7.2 targeting pack and a compatible SQL Server instance are installed.
3. Configure the `OCPS` connection string in `Web.config` for your local SQL Server and database. The sample connection string uses `(localdb)\MSSQLLocalDB` and database name `OCPS_DB`.
4. Use an existing compatible OCPS database. This source archive does **not** contain `OCPS_DB.bak`, a full database-creation script, or all historical migrations. The included `Database/SmartAvailability_Update.sql` is only an update script for an existing database; it cannot create the complete database from scratch.
5. If applicable, run `Database/SmartAvailability_Update.sql` in SQL Server Management Studio with the intended OCPS database selected. Review the script before applying it to important data.
6. Build and run the website from Visual Studio.

## Included smart-availability migration

The available migration adds `FoodItem.AvailabilityType` (default `CategoryTiming`) and `Category.IsEnabled` (default enabled) if those columns do not exist. It sets Snacks items to `AllDay` and disables items/categories in the listed Beverages, Desserts, Healthy and Combos collections/categories. Refer to the SQL file for the exact conditions and verification query.

## Configuration

- Change the database connection string for your environment.
- `SmtpPassword` is blank in this repository. Configure an SMTP app password only in your local copy or deployment secret store; never commit it.
- `GoogleClientId` is an OAuth client identifier. Set the authorized origins and redirect URIs for your own deployment.
- Update canteen details and other app settings as required.

## Notes

- This repository is source code, not a complete database distribution. Obtain the original compatible database backup or full schema scripts separately from the project team.
- The project includes local Bootstrap and Font Awesome assets under `Content/vendor`.
- Review deployment settings separately before publishing to a live server.
