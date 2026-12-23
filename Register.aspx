<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Register.aspx.cs" Inherits="RegisterForm" %>
<asp:Content ContentPlaceHolderID="Head" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/auth.css") %>" />
    <script src="<%= ResolveUrl("~/Content/auth.js") %>" defer></script>
</asp:Content>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="auth-wrap"><div class="card auth-card">
        <div class="auth-side">
            <h3>Join the canteen</h3>
            <p class="mb-0" >Create your employee account in a minute.</p>
            <ul>
                <li><i class="fa-solid fa-circle-check"></i>Browse the full menu</li>
                <li><i class="fa-solid fa-circle-check"></i>Save time at lunch</li>
                <li><i class="fa-solid fa-circle-check"></i>See your order history</li>
            </ul>
        </div>
        <div class="auth-form">
            <h3 class="mb-1">Employee registration</h3>
            <p class="page-sub">Fill in your details</p>
            <asp:Label ID="lblMsg" runat="server" Visible="false" />
            <div class="row g-3">
                <div class="form-group col-md-6">
                    <label>Full name</label>
                    <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName" ErrorMessage="Full name is required." CssClass="text-danger small" Display="Dynamic" />
                </div>
                <div class="form-group col-md-6">
                    <label>Phone number</label>
                    <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control" MaxLength="15" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPhone" ErrorMessage="Phone number is required." CssClass="text-danger small" Display="Dynamic" />
                    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtPhone" ValidationExpression="^[0-9+ \-]{7,15}$" ErrorMessage="Enter a valid phone number." CssClass="text-danger small" Display="Dynamic" />
                </div>
            </div>
            <div class="form-group">
                <label>Email</label>
                <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" TextMode="Email" MaxLength="100" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEmail" ErrorMessage="Email is required." CssClass="text-danger small" Display="Dynamic" />
                <asp:RegularExpressionValidator runat="server" ControlToValidate="txtEmail" ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="Enter a valid email address." CssClass="text-danger small" Display="Dynamic" />
            </div>
            <div class="row g-3">
                <div class="form-group col-md-6">
                    <label>Password</label>
                    <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control js-strength" TextMode="Password" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPassword" ErrorMessage="Password is required." CssClass="text-danger small" Display="Dynamic" />
                    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtPassword" ValidationExpression="^(?=.*[A-Za-z])(?=.*\d).{8,100}$" ErrorMessage="At least 8 characters with a letter and a number." CssClass="text-danger small" Display="Dynamic" />
                </div>
                <div class="form-group col-md-6">
                    <label>Confirm password</label>
                    <asp:TextBox ID="txtConfirm" runat="server" CssClass="form-control" TextMode="Password" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtConfirm" ErrorMessage="Please confirm your password." CssClass="text-danger small" Display="Dynamic" />
                    <asp:CompareValidator runat="server" ControlToValidate="txtConfirm" ControlToCompare="txtPassword" ErrorMessage="Passwords do not match." CssClass="text-danger small" Display="Dynamic" />
                </div>
            </div>
            <asp:Button ID="btnRegister" runat="server" Text="Create account" CssClass="btn btn-primary w-100 btn-lg" OnClick="btnRegister_Click" data-no-loading="true" />
            <asp:PlaceHolder ID="phGoogle" runat="server">
                <div class="auth-or"><span>or</span></div>
                <div id="googleBtn" class="google-btn" data-client="<%= Server.HtmlEncode(GoogleAuth.ClientId) %>" data-nonce="<%= GoogleAuth.Nonce(Context) %>" data-text="signup_with"></div>
                <asp:HiddenField ID="hidCredential" runat="server" />
                <asp:Button ID="btnGoogle" runat="server" CssClass="d-none js-google-submit" OnClick="btnGoogle_Click" CausesValidation="false" UseSubmitBehavior="false" />
                <script src="https://accounts.google.com/gsi/client" async defer></script>
            </asp:PlaceHolder>
            <asp:Label ID="lblGoogleHint" runat="server" Visible="false" CssClass="d-block small text-muted text-center mt-3"
                Text="Google sign-in appears here after GoogleClientId is set in Web.config." />
            <p class="mt-3 mb-0 text-center text-muted">Already registered? <a href="Login.aspx">Login</a></p>
        </div>
    </div></div>
</asp:Content>
