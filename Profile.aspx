<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Profile.aspx.cs" Inherits="ProfilePage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="row justify-content-center">
        <div class="col-lg-8">
            <div class="profile-head mb-3">
                <div class="avatar lg"><asp:Literal ID="litInitial" runat="server" /></div>
                <div><h1><asp:Literal ID="litHeadName" runat="server" /></h1><p><asp:Literal ID="litHeadMail" runat="server" /></p></div>
            </div>

            <asp:Panel ID="pnlLinks" runat="server" CssClass="quick-links">
                <a href="<%= ResolveUrl("~/MyOrders.aspx") %>"><i class="fa-solid fa-receipt"></i> My orders</a>
                <a href="<%= ResolveUrl("~/Menu.aspx?fav=1") %>"><i class="fa-solid fa-heart"></i> Favourite foods <span class="badge badge-primary"><asp:Literal ID="litFavCount" runat="server" /></span></a>
                <a class="danger" href="<%= ResolveUrl("~/Logout.aspx") %>" data-no-fade><i class="fa-solid fa-right-from-bracket"></i> Logout</a>
            </asp:Panel>

            <div class="card p-4 mb-3">
                <h5 class="mb-3">Profile details</h5>
                <asp:Label ID="lblMsg" runat="server" Visible="false" />
                <div class="row g-3">
                    <div class="col-12"><label>Email</label><asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" ReadOnly="true" /></div>
                    <div class="col-md-6"><label>Full name</label>
                        <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="100" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName" ValidationGroup="p" ErrorMessage="Full name is required." CssClass="text-danger small" Display="Dynamic" /></div>
                    <div class="col-md-6"><label>Phone number</label>
                        <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control" MaxLength="15" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPhone" ValidationGroup="p" ErrorMessage="Phone number is required." CssClass="text-danger small" Display="Dynamic" />
                        <asp:RegularExpressionValidator runat="server" ControlToValidate="txtPhone" ValidationGroup="p" ValidationExpression="^[0-9+ \-]{7,15}$" ErrorMessage="Enter a valid phone number." CssClass="text-danger small" Display="Dynamic" /></div>
                    <asp:Panel ID="pnlEmp" runat="server" CssClass="col-12">
                        <div class="row g-3">
                            <div class="col-md-6"><label>Department</label><asp:TextBox ID="txtDept" runat="server" CssClass="form-control" MaxLength="80" placeholder="e.g. Engineering" /></div>
                            <div class="col-md-6"><label>Building</label><asp:TextBox ID="txtBuilding" runat="server" CssClass="form-control" MaxLength="80" placeholder="e.g. Tower A" /></div>
                            <div class="col-md-6"><label>Floor</label><asp:TextBox ID="txtFloor" runat="server" CssClass="form-control" MaxLength="20" placeholder="e.g. 3rd" /></div>
                            <div class="col-md-6"><label>Office / table number</label><asp:TextBox ID="txtDesk" runat="server" CssClass="form-control" MaxLength="30" placeholder="e.g. B-214" /></div>
                        </div>
                    </asp:Panel>
                </div>
                <div class="mt-3"><asp:Button ID="btnSave" runat="server" Text="Save changes" ValidationGroup="p" CssClass="btn btn-primary" OnClick="btnSave_Click" /></div>
            </div>

            <div class="card p-4">
                <h5 class="mb-3">Change password</h5>
                <asp:Label ID="lblPwd" runat="server" Visible="false" />
                <div class="form-group"><asp:TextBox ID="txtOld" runat="server" CssClass="form-control" TextMode="Password" placeholder="Current password" /></div>
                <div class="form-group"><asp:TextBox ID="txtNew" runat="server" CssClass="form-control" TextMode="Password" placeholder="New password (min 8 characters, letter + number)" /></div>
                <div class="form-group"><asp:TextBox ID="txtConfirm" runat="server" CssClass="form-control" TextMode="Password" placeholder="Confirm new password" /></div>
                <asp:Button ID="btnPwd" runat="server" Text="Change password" CssClass="btn btn-outline-primary" OnClick="btnPwd_Click" CausesValidation="false" />
            </div>
        </div>
    </div>
</asp:Content>
