# What was fixed in this version

Every item from the code review is fixed. "Where" shows the file to open if your teacher asks.

## Security
| # | Problem | Fix | Where |
|---|---------|-----|-------|
| 1 | Open redirect: `ReturnUrl=/\evil.com` passed the check | Only real local paths accepted (no `//`, no `/\`, no control characters) | Login.aspx.cs |
| 2 | Back button showed protected pages after logout | No-cache headers on every page | BasePages.cs |
| 3 | Open tab kept the session alive forever (polling every 4 s) | Polling no longer counts as activity; idle timeout 30 min, absolute timeout 8 h; polling stops when the tab is hidden and a 401 sends the user to login | Auth.cs, live.js, live-admin.js, *.ashx |
| 4 | Session fixation (same session id before and after login) | Second random HttpOnly cookie must match the session | Auth.cs |
| 5 | Deactivated employee could keep ordering | Account is re-checked on every request | BasePages.cs, Auth.cs |
| 6 | Hard-coded admin password never had to be changed | Forced change at first login (`ForceAdminPasswordChange`) | Bootstrap.cs, Profile.aspx.cs |
| 7 | Weak password hashing (10,000 x SHA-1) | PBKDF2-SHA256, 100,000 rounds; old hashes still work and are upgraded at login | Security.cs |
| 8 | No brute-force protection, user enumeration by timing | Lock 15 min after 5 wrong passwords; same response time and message for unknown email / wrong password | Login.aspx.cs |
| 9 | Weak passwords (6 characters) | 8+ characters with a letter and a number, checked on the server too | Security.cs, Register, Profile |
| 10 | Cross-site request forgery on postbacks | `ViewStateUserKey` = session id; expired page state sends the user to login | BasePages.cs, Global.asax |
| 11 | Picture upload checked only the file name | Extension + size (2 MB) + file signature; random names; upload folder cannot execute scripts; no path trick possible when deleting | FoodItems.aspx.cs, Images/food/Web.config |
| 12 | Missing security headers / version header | nosniff, frame protection, referrer policy, no X-Powered-By, HttpOnly cookies | Web.config |

## Orders, payments, data
| # | Problem | Fix | Where |
|---|---------|-----|-------|
| 13 | Double click on Place Order could create an order with a total but no items | Cart rows locked first; total calculated from the saved items; button ignores a second click; a late duplicate request shows the first order | Canteen.cs, Cart.aspx(.cs) |
| 14 | Placing an order silently deleted sold-out cart items | Only ordered items leave the cart; sold-out items stay and are marked | Canteen.cs, Cart.aspx.cs |
| 15 | Order status could go backwards or be cancelled after collection | Life-cycle Pending -> Preparing -> Ready -> Collected (+ Cancelled before Collected); only valid choices are shown; all steps in one transaction | Canteen.cs, Orders.aspx, Tokens.aspx |
| 16 | Dashboard revenue counted cancelled orders | Cancelled orders excluded (same as Reports) | Dashboard.aspx.cs |
| 17 | Token number broke after 999 orders a day; web-server clock vs database clock | Number grows past 999; date taken from the database | Canteen.cs |
| 18 | Duplicate e-mail at the same moment gave an error page; double click on Add to cart too | Duplicate-key errors handled; cart add is atomic | Register.aspx.cs, Canteen.cs |
| 19 | Category time slots could overlap; slot boundary (15:00) matched two slots | Overlap check; end time exclusive | Categories.aspx.cs, Canteen.cs |
| 20 | Two food items with the same name in one category; old pictures never deleted | Duplicate check; replaced/deleted pictures are removed from disk | FoodItems.aspx.cs |
| 21 | Admin lists loaded every order ever; `%` `_` in token search | Latest 200 + filters; wildcard characters escaped | Orders, Payments, Tokens |
| 22 | Admin list did not refresh when an employee cancelled | Signature of statuses is polled, not only the order count | NewOrders.ashx |
| 23 | Menu with an unknown `?cat=` showed an empty page | Falls back to the current meal slot | Menu.aspx.cs |
| 24 | Profile phone check weaker than Register; no e-mail format check | Same rules everywhere | Profile.aspx, Register.aspx |
| 25 | Database: no unique payment per order, no indexes on foreign keys, no value checks | Unique index, 5 indexes, 6 CHECK constraints (script is re-runnable) | OCPS_Database.sql |
| 26 | Seeding admin failed silently when the database was missing at start | Retried automatically on the Login page; problems go to the log | Bootstrap.cs, Global.asax, Log.cs |

## Reliability and quality
- Unhandled errors are logged to `App_Data\errors.log` and users see `Error.aspx` (404 too).
- Site works without internet (Bootstrap, jQuery, icons bundled in `Content/vendor`).
- Fixed the Release build setting in `OnlineCanteen.sln` (it was building Debug).
- Culture fixed to en-IN so prices always print as `12.50`.

## New features added while fixing
- Admin can reset an employee's password (temporary password, must be changed at next login).
- Reports: download orders as CSV (spreadsheet-formula safe).
- 14 new test cases (TC26-TC39) in `Test_Checklist.md`.

## Cancel button (added later)
- Employees can cancel from **My Orders, Order Details and Order Success**.
- The button shows only while the order is **Pending** and the cash is not confirmed. As soon as the admin starts preparing, it disappears (the pages refresh by themselves), and the database refuses a late click on an old page.

## Not changed on purpose
- The `Admin` table is still filled (the report lists 10 tables) but the application uses `UserLogin.UserType` for roles.
- Payment is still cash only (online payment stays in Future Scope).
- `debug="true"` stays in `Web.config` for Visual Studio; switch it off when you publish.

## How this version was checked
All C# code was compiled with a C# 5 compiler (the level Web Forms "Web Site" projects use) and the new SQL was parsed.
It could **not** be run in Visual Studio / SQL Server in this environment, so please run the test checklist once on your PC.
