<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Login.aspx.cs" Inherits="LoginForm" %>
<asp:Content ContentPlaceHolderID="Head" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/auth.css") %>" />
    <script src="<%= ResolveUrl("~/Content/auth.js") %>" defer></script>
</asp:Content>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="auth-wrap"><div class="card auth-card">
        <div class="auth-side">
            <h3>Welcome back</h3>
            <p class="mb-0" >Sign in to order your meal in advance.</p>
            <ul>
                <li><i class="fa-solid fa-circle-check"></i>No more long queues</li>
                <li><i class="fa-solid fa-circle-check"></i>Pay by UPI or cash at the counter</li>
                <li><i class="fa-solid fa-circle-check"></i>Collect with your token number</li>
            </ul>
        </div>
        <div class="auth-form">
            <h3 class="mb-1">Login</h3>
            <p class="page-sub">Enter your account details</p>
            <asp:Label ID="lblMsg" runat="server" Visible="false" />
            <div class="form-group">
                <label>Email</label>
                <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" TextMode="Email" MaxLength="100" placeholder="you@company.com" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEmail" ErrorMessage="Email is required." CssClass="text-danger small" Display="Dynamic" />
                <asp:RegularExpressionValidator runat="server" ControlToValidate="txtEmail" ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="Enter a valid email address." CssClass="text-danger small" Display="Dynamic" />
            </div>
            <div class="form-group">
                <label>Password</label>
                <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" TextMode="Password" MaxLength="100" placeholder="Your password" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPassword" ErrorMessage="Password is required." CssClass="text-danger small" Display="Dynamic" />
            </div>
            <div class="auth-row">
                <label class="auth-check"><input type="checkbox" id="chkRemember" runat="server" /> Remember me</label>
                <a href="ForgotPassword.aspx">Forgot password?</a>
            </div>
            <asp:Button ID="btnLogin" runat="server" Text="Login" CssClass="btn btn-primary w-100 btn-lg" OnClick="btnLogin_Click" data-no-loading="true" />
            <asp:PlaceHolder ID="phGoogle" runat="server">
                <div class="auth-or"><span>or</span></div>
                <div id="googleBtn" class="google-btn" data-client="<%= Server.HtmlEncode(GoogleAuth.ClientId) %>" data-nonce="<%= GoogleAuth.Nonce(Context) %>" data-text="signin_with"></div>
                <asp:HiddenField ID="hidCredential" runat="server" />
                <asp:Button ID="btnGoogle" runat="server" CssClass="d-none js-google-submit" OnClick="btnGoogle_Click" CausesValidation="false" UseSubmitBehavior="false" />
                <script src="https://accounts.google.com/gsi/client" async defer></script>
            </asp:PlaceHolder>
            <asp:Label ID="lblGoogleHint" runat="server" Visible="false" CssClass="d-block small text-muted text-center mt-3"
                Text="Google sign-in appears here after GoogleClientId is set in Web.config." />
            <p class="mt-3 mb-0 text-center text-muted">New employee? <a href="Register.aspx">Create an account</a></p>
        </div>
    </div></div>
</asp:Content>
