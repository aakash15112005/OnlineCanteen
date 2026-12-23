<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Payments.aspx.cs" Inherits="AdminPayments" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Manage Payments</h2>
    <p class="page-sub">Track payments and confirm cash or UPI received at the counter.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div class="card table-wrap">
        <table class="table">
            <thead class="thead-light"><tr><th>Payment</th><th>Order</th><th>Employee</th><th>Method</th><th>Amount</th><th>Status</th><th></th></tr></thead>
            <asp:Repeater ID="rptPay" runat="server" OnItemCommand="rptPay_ItemCommand">
                <ItemTemplate>
                    <tr>
                        <td>#<%# Eval("PaymentId") %></td>
                        <td><a href='<%# ResolveUrl("~/OrderDetails.aspx?id=") %><%# Eval("OrderId") %>'>#<%# Eval("OrderId") %></a></td>
                        <td><%#: Eval("FullName") %></td>
                        <td><%#: Eval("PaymentMethod") %></td>
                        <td>&#8377; <%# Eval("Amount", "{0:0.00}") %></td>
                        <td><span class='badge <%# Canteen.BadgeClass((string)Eval("PaymentStatus")) %>'><%#: Eval("PaymentStatus") %></span></td>
                        <td>
                            <asp:Button runat="server" Text="Confirm payment received" CommandName="Confirm" CommandArgument='<%# Eval("OrderId") %>' CssClass="btn btn-sm btn-success"
                                Visible='<%# (string)Eval("PaymentStatus") != "Success" && (string)Eval("OrderStatus") != "Cancelled" %>' />
                        </td>
                    </tr>
                </ItemTemplate>
            </asp:Repeater>
        </table>
    </div>
</asp:Content>
