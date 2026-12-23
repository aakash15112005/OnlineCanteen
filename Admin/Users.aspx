<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Users.aspx.cs" Inherits="AdminUsers" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Manage Users</h2>
    <p class="page-sub">View employee accounts, activate or deactivate them, and reset a forgotten password.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div class="card table-wrap">
        <table class="table">
            <thead class="thead-light"><tr><th>Name</th><th>Email</th><th>Phone</th><th>Type</th><th>Registered</th><th>Last login</th><th>Status</th><th></th></tr></thead>
            <asp:Repeater ID="rptUsers" runat="server" OnItemCommand="rptUsers_ItemCommand">
                <ItemTemplate>
                    <tr>
                        <td><%#: Eval("FullName") %></td>
                        <td><%#: Eval("Email") %></td>
                        <td><%#: Eval("PhoneNumber") %></td>
                        <td><%#: Eval("UserType") %></td>
                        <td><%# Eval("RegistrationDate", "{0:dd MMM yyyy}") %></td>
                        <td><%# Eval("LastLoginDate", "{0:dd MMM yyyy HH:mm}") %></td>
                        <td><span class='badge <%# (bool)Eval("IsActive") ? "badge-success" : "badge-secondary" %>'><%# (bool)Eval("IsActive") ? "Active" : "Deactivated" %></span></td>
                        <td>
                            <asp:Button runat="server" Visible='<%# (string)Eval("UserType") == "Employee" %>'
                                Text='<%# (bool)Eval("IsActive") ? "Deactivate" : "Activate" %>' CommandName="Toggle" CommandArgument='<%# Eval("UserId") %>'
                                CssClass="btn btn-sm btn-outline-secondary" />
                            <asp:Button runat="server" Visible='<%# (string)Eval("UserType") == "Employee" %>'
                                Text="Reset password" CommandName="Reset" CommandArgument='<%# Eval("UserId") %>'
                                CssClass="btn btn-sm btn-outline-danger" OnClientClick="return OCPS.confirmAndLoad(this, 'Create a temporary password for this employee?', 'Processing...');" />
                        </td>
                    </tr>
                </ItemTemplate>
            </asp:Repeater>
        </table>
    </div>
</asp:Content>
