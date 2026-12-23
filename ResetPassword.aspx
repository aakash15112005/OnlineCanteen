<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="ResetPassword.aspx.cs" Inherits="ResetPasswordPage" %>
<asp:Content ContentPlaceHolderID="Head" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/auth.css") %>" />
    <script src="<%= ResolveUrl("~/Content/auth.js") %>" defer></script>
</asp:Content>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="auth-wrap"><div class="card auth-card">
        <div class="auth-side">
            <h3>New password</h3>
            <p class="mb-0">Choose a password you have not used here before.</p>
        </div>
        <div class="auth-form">
            <h3 class="mb-1">Set a new password</h3>
            <p class="page-sub">At least 8 characters with a letter and a number</p>
            <asp:Label ID="lblMsg" runat="server" Visible="false" />
            <asp:PlaceHolder ID="phForm" runat="server">
                <div class="form-group">
                    <label>New password</label>
                    <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control js-strength" TextMode="Password" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPassword" ErrorMessage="Password is required." CssClass="text-danger small" Display="Dynamic" />
                    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtPassword" ValidationExpression="^(?=.*[A-Za-z])(?=.*\d).{8,100}$" ErrorMessage="At least 8 characters with a letter and a number." CssClass="text-danger small" Display="Dynamic" />
                </div>
                <div class="form-group">
                    <label>Confirm new password</label>
                    <asp:TextBox ID="txtConfirm" runat="server" CssClass="form-control" TextMode="Password" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtConfirm" ErrorMessage="Please confirm your password." CssClass="text-danger small" Display="Dynamic" />
                    <asp:CompareValidator runat="server" ControlToValidate="txtConfirm" ControlToCompare="txtPassword" ErrorMessage="Passwords do not match." CssClass="text-danger small" Display="Dynamic" />
                </div>
                <asp:Button ID="btnReset" runat="server" Text="Change password" CssClass="btn btn-primary w-100 btn-lg" OnClick="btnReset_Click" data-no-loading="true" />
            </asp:PlaceHolder>
            <asp:HyperLink ID="lnkAgain" runat="server" NavigateUrl="~/ForgotPassword.aspx" Visible="false" CssClass="btn btn-primary w-100">Request a new link</asp:HyperLink>
            <p class="mt-3 mb-0 text-center text-muted"><a href="Login.aspx">Back to Login</a></p>
        </div>
    </div></div>
</asp:Content>
