# OCPS Two-Device Test Checklist

Host PC: runs Visual Studio + LocalDB. Admin device = host browser (http://localhost:50731).
Employee device = phone/PC at http://<host-PC-IP>:50731 (same Wi-Fi/hotspot; find the IP with `ipconfig`).
Admin login: admin@canteen.com / Admin@123  (the first login asks for a new password - use the new one afterwards)

| ID | Device | Test case | Steps | Expected result | Pass/Fail |
|----|--------|-----------|-------|-----------------|-----------|
| TC01 | Employee | Registration | Register with new name, email, password | "Account created" message on the login page | |
| TC02 | Employee | Duplicate email | Register again with same email | Error message, no second account | |
| TC03 | Employee | Login valid | Log in with correct credentials | Employee dashboard/menu shown | |
| TC04 | Employee | Login invalid | Wrong password | Error shown, not logged in | |
| TC05 | Admin | Admin login | Log in with admin credentials | First login: forced to Profile to set a new password, then admin panel shown | |
| TC06 | Employee | Access control | While logged in as employee, open an admin page URL | Access denied / redirected to login | |
| TC07 | Admin | Add menu item | Add item with price, category | Item appears in menu list | |
| TC08 | Admin | Edit menu item | Change price/name | Change reflected on employee menu after refresh | |
| TC09 | Admin | Mark item unavailable | Toggle availability off | Employee cannot add that item to cart | |
| TC10 | Employee | Add to cart | Add 2 items, change quantity | Cart total is correct | |
| TC11 | Employee | Remove from cart | Remove one item | Cart and total update | |
| TC12 | Employee | Place order | Checkout (cash) | Order created, token `T-YYYYMMDD-NNN` shown, status Pending | |
| TC13 | Admin | Order visible | Refresh admin orders | New order with same token and items appears | |
| TC14 | Admin | Status: Preparing | Set Preparing | Employee sees Preparing within ~10 seconds | |
| TC15 | Admin | Status: Ready | Set Ready | Employee sees Ready | |
| TC16 | Admin | Confirm cash | Click Confirm cash received | Payment status becomes Success | |
| TC17 | Admin | Status: Collected | Set Collected on a Ready order whose cash is not yet confirmed | Order Collected, collection time saved, payment set to Success | |
| TC18 | Employee | Cancel Pending order | Place order, cancel before admin acts (use the button on My Orders, Order Details or Order Success) | Status Cancelled | |
| TC19 | Employee | Cancel blocked | Admin sets the order to Preparing (or confirms the cash) | Cancel button disappears on My Orders, Order Details and Order Success; a late click on an old page is refused with a message | |
| TC20 | Admin | Final statuses | Open a Cancelled or Collected order | Status list is disabled, no change possible | |
| TC21 | Both | Unique tokens | Two employees (two devices) order at the same time | Different consecutive tokens | |
| TC22 | Employee | Order history | Open order history | All own orders listed with correct status | |
| TC23 | Both | Change password | Change password on Profile, log out, log in with new one | Old password rejected, new accepted | |
| TC24 | Both | Logout | Log out, press browser Back | Protected pages are not shown (login page appears) | |
| TC25 | Employee | Phone layout | Open on phone (internet not needed) | Pages readable, CSS and icons loaded | |
| TC26 | Employee | Double click | Double-click **Place Order** quickly | Exactly one order and one token; the success page is shown | |
| TC27 | Employee | Sold-out item in cart | Add item, admin marks it unavailable, employee opens cart | Item shown as sold out, not in the total; other items can still be ordered; sold-out item stays in cart | |
| TC28 | Employee | Wrong password lock | Enter a wrong password 5 times, then the correct one | Account locked about 15 minutes; message does not say whether the email exists | |
| TC29 | Admin | Deactivate while logged in | Employee is logged in; admin deactivates the account; employee clicks any link | Employee is sent to the login page | |
| TC30 | Admin | Status order rules | Try to reach Collected from Pending (drop-down / Tokens page) | Not offered: only the next status and Cancelled are listed; Mark collected appears only for Ready orders | |
| TC31 | Admin | Revenue after cancel | Confirm cash, then cancel that order | Dashboard and Reports revenue no longer include it | |
| TC32 | Employee | Weak password | Register / change password with `abc123` or `password` | Rejected (needs 8+ characters with a letter and a number) | |
| TC33 | Admin | Reset password | Users -> Reset password for an employee | Temporary password shown; employee must set a new one at the next login | |
| TC34 | Admin | Picture upload check | Upload a renamed `.exe`/`.txt` as `.jpg`, and a 3 MB picture | Both rejected with a message; a real small jpg/png is accepted | |
| TC35 | Admin | Category overlap | Create a slot that overlaps Lunch (12:00-15:00) | Rejected; a slot starting exactly at 15:00 is accepted | |
| TC36 | Both | Safe redirect | Open `Login.aspx?ReturnUrl=/\evil.com` and log in | Lands on the menu / dashboard, never on another site | |
| TC37 | Admin | CSV export | Reports -> Download orders (CSV) | File opens in Excel with all orders of the range | |
| TC38 | Employee | Idle timeout | Log in, leave the page open 31 minutes (the page keeps polling) | Next click or the next refresh shows the login page ("session expired") | |
| TC39 | Both | Error page | Stop LocalDB or break the connection string, open any page from a second device | Friendly error page; details appear in App_Data\errors.log | |
| TC40 | Employee | Cancel on stale page | Place an order, keep the Order Success page open; admin sets Preparing; click **Cancel order** before the page refreshes | Order stays Preparing; message says it can no longer be cancelled | |
| TC41 | Admin | Admin cannot cancel as employee | Open an order on Order Details as admin | No employee Cancel button (admin changes status on the Orders page) | |

## Before testing
1. Back up OCPS_DB (or use a copy); test orders will be added to it.
2. Run once as Administrator in an elevated PowerShell:
   `netsh http add urlacl url=http://*:50731/ user=Everyone`
   `netsh advfirewall firewall add rule name="OCPS 50731" dir=in action=allow protocol=TCP localport=50731`
3. Close and reopen Visual Studio **as Administrator**, then run the site.
4. On the second device open http://<host-PC-IP>:50731

## v3 (new design) additions
- [ ] Phone width (390px): bottom tabs visible, active tab highlighted, no sideways scrolling, content not hidden behind tabs
- [ ] Home: greeting, "now serving", categories scroll, popular items, today's special (if any item is marked special in Admin > Food Items)
- [ ] Menu: search "paneer" shows suggestions; filters Beverages / Desserts / Healthy Food / Special Combos / Veg only / Favourites work
- [ ] Add to cart: animation + toast, bell/cart badges update without reload; heart toggles favourite and survives reload
- [ ] Cart: + / - / remove; sold-out item stays but is not counted
- [ ] Checkout: apply WELCOME10 (min 80) discount shown; second use of WELCOME10 by same employee is refused; UPI and Cash both place an order
- [ ] Order success: token shown big, estimated time, status steps; double-clicking Place Order creates only one order
- [ ] Admin changes status -> employee bell shows a notification and the order page updates by itself
- [ ] My Orders: filter chips, Reorder adds items to cart, Cancel works only while Pending
- [ ] Profile: save department/building/floor/desk; reminder banner disappears once department is saved
- [ ] Admin: dashboard stats + charts, Offers & Coupons add/edit/turn off/delete, Food Items new fields (veg, prep, rating, collection, special)
