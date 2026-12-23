<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Tokens.aspx.cs" Inherits="AdminTokens" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Manage Tokens</h2>
    <p class="page-sub">Look up tokens and record when an order is collected (only orders that are Ready). This also marks the cash as received.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div class="form-inline mb-3">
        <label class="me-2">Find token</label>
        <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control me-2" placeholder="e.g. T-20261202-001" />
        <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn btn-primary me-2" OnClick="btnSearch_Click" />
        <asp:Button ID="btnAll" runat="server" Text="Show recent" CssClass="btn btn-outline-secondary" OnClick="btnAll_Click" />
    </div>
    <div class="card table-wrap">
        <table class="table">
            <thead class="thead-light"><tr><th>Token</th><th>Order</th><th>Employee</th><th>Generated</th><th>Collected</th><th>Order status</th><th></th></tr></thead>
            <asp:Repeater ID="rptTokens" runat="server" OnItemCommand="rptTokens_ItemCommand">
                <ItemTemplate>
                    <tr>
                        <td><strong><%#: Eval("TokenNumber") %></strong></td>
                        <td><a href='<%# ResolveUrl("~/OrderDetails.aspx?id=") %><%# Eval("OrderId") %>'>#<%# Eval("OrderId") %></a></td>
                        <td><%#: Eval("FullName") %></td>
                        <td><%# Eval("GeneratedDate", "{0:dd MMM HH:mm}") %></td>
                        <td><%# Eval("CollectionTime", "{0:dd MMM HH:mm}") %></td>
                        <td><span class='badge <%# Canteen.BadgeClass((string)Eval("OrderStatus")) %>'><%#: Eval("OrderStatus") %></span></td>
                        <td><asp:Button runat="server" Text="Mark collected" CommandName="Collect" CommandArgument='<%# Eval("OrderId") %>' CssClass="btn btn-sm btn-success" OnClientClick="return OCPS.confirmAndLoad(this, 'Order collected and cash received?', 'Processing...');"
                                Visible='<%# Eval("CollectionTime") == DBNull.Value && (string)Eval("OrderStatus") == "Ready" %>' /></td>
                    </tr>
                </ItemTemplate>
            </asp:Repeater>
        </table>
    </div>
</asp:Content>
