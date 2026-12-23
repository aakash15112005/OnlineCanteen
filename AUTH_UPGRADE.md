# Login / Sign up upgrade

## 1. Run it
1. Close Visual Studio, keep a copy of your old folder, and extract this ZIP to a new folder.
2. Visual Studio > File > Open > Web Site > choose the inner `OnlineCanteen` folder.
3. Start the site with Ctrl+F5. The new columns are added automatically on start.
   If `App_Data\errors.log` shows "database not ready", run `Database\Upgrade_v4_auth.sql` in SSMS.
4. If you use your own connection string or changed Web.config, copy your values into the new Web.config.

## 2. Google sign-in
1. https://console.cloud.google.com > create/select a project.
2. Google Auth Platform (OAuth consent screen): app name, support e-mail, audience External; add test users while in Testing.
3. Clients > Create client > Web application.
4. Authorized JavaScript origins: `http://localhost` and the exact address Visual Studio opens (e.g. `http://localhost:50731`).
   For a live site add its https address. No redirect URI and no client secret are needed.
5. Web.config: `<add key="GoogleClientId" value="....apps.googleusercontent.com"/>`
The server needs internet access to fetch Google's public keys.

## 3. Password reset e-mail
Testing on your own PC: leave SmtpHost empty. Open the newest `.eml` file in `App_Data\mail`
(if the link is broken into lines with `=`, open it in a mail program such as Outlook, not Notepad).

Real e-mail (Gmail example): turn on 2-Step Verification, create an App Password, then set
SmtpHost=smtp.gmail.com, SmtpPort=587, SmtpSsl=true, SmtpUser=your Gmail, SmtpPassword=app password,
SmtpFrom=your Gmail, SiteUrl=the site address (required when SMTP is on).
Do not publish Web.config with the password to GitHub.

## 4. Behaviour to know
* Remember me lasts 30 days, ends on Logout or password change. The idle/absolute session limits still apply without it.
* A Google-only account has no password; "Forgot password" sets one. Its phone number is empty until filled in on Profile.
* Google links to an existing account only for Gmail / Google Workspace addresses; others must use their password.
* Normal registration does not verify e-mail ownership. Someone could register another person's address first;
  if that matters, add e-mail verification.
* A password reset does not end sessions already open on other devices (they expire as before).

## 5. Test checklist
| # | Test | Expected |
|---|------|----------|
| 1 | Submit empty Login / Register | Field errors, no spinner |
| 2 | Eye icon on each password box | Shows / hides |
| 3 | Type `abc`, `abcd1234`, `Abcd1234!xyz` on Register | Weak, Medium, Strong |
| 4 | Different confirm password | "Passwords do not match" |
| 5 | Register new e-mail, then the same again | Success, then "already registered" |
| 6 | Correct / wrong password | Menu / error message; lock after 5 wrong |
| 7 | Remember me, close browser, reopen Login | Already signed in |
| 8 | Logout, open Login | Not signed in |
| 9 | Forgot password, open link, set password | Login with new password |
| 10 | Open the same link again, or after 30 minutes | Invalid / expired |
| 11 | Google sign up with a new Gmail | Account created, Menu opens |
| 12 | Google login with an existing Gmail account | Same account, no duplicate |
| 13 | Phone widths 360-430 | No sideways scroll |
| 14 | Menu, Cart, Checkout, Orders, Admin | Work as before |
