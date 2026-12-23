<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="ForgotPassword.aspx.cs" Inherits="ForgotPasswordPage" %>
<asp:Content ContentPlaceHolderID="Head" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/auth.css") %>" />
    <script src="<%= ResolveUrl("~/Content/auth.js") %>" defer></script>
</asp:Content>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="auth-wrap"><div class="card auth-card">
        <div class="auth-side">
            <h3>Forgot password?</h3>
            <p class="mb-0">We will e-mail you a link to set a new one.</p>
        </div>
        <div class="auth-form">
            <h3 class="mb-1">Reset your password</h3>
            <p class="page-sub">Enter your registered email</p>
            <asp:Label ID="lblMsg" runat="server" Visible="false" />
            <div class="form-group">
                <label>Email</label>
                <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" TextMode="Email" MaxLength="100" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEmail" ErrorMessage="Email is required." CssClass="text-danger small" Display="Dynamic" />
                <asp:RegularExpressionValidator runat="server" ControlToValidate="txtEmail" ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="Enter a valid email address." CssClass="text-danger small" Display="Dynamic" />
            </div>
            <asp:Button ID="btnSend" runat="server" Text="Send reset link" CssClass="btn btn-primary w-100 btn-lg" OnClick="btnSend_Click" data-no-loading="true" />
            <p class="mt-3 mb-0 text-center text-muted"><a href="Login.aspx">Back to Login</a></p>
        </div>
    </div></div>
</asp:Content>
