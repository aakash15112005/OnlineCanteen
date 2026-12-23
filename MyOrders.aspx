<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="MyOrders.aspx.cs" Inherits="MyOrdersPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="page-title"><h1>My Orders</h1></div>
    <p class="page-sub">Track your orders, reorder a favourite or cancel before preparation starts.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />

    <div class="chips"><asp:Literal ID="litChips" runat="server" /></div>

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="card empty">
        <div class="em-ic"><i class="fa-solid fa-receipt"></i></div>
        <h4>No orders here yet</h4>
        <p class="text-muted">Your pre-orders will appear here.</p>
        <div><a class="btn btn-primary" href="<%= ResolveUrl("~/Menu.aspx") %>">Explore Menu</a></div>
    </asp:Panel>

    <asp:Repeater ID="rptOrders" runat="server" OnItemCommand="rptOrders_ItemCommand">
        <ItemTemplate>
            <div class="order-card" data-order-id="<%# Eval("OrderId") %>">
                <div class="oc-top">
                    <div>
                        <div class="oc-token"><i class="fa-solid fa-ticket text-muted"></i> <%# Eval("TokenNumber") == DBNull.Value ? "No token" : Ui.E(Eval("TokenNumber")) %></div>
                        <div class="oc-sub">Order #<%# Eval("OrderId") %> &middot; <%# ((DateTime)Eval("OrderDate")).ToString("dd MMM, HH:mm") %> &middot; <%# Ui.E(Eval("PaymentMethod")) %> <%# (string)Eval("PaymentStatus") == "Success" ? "(paid)" : "" %></div>
                    </div>
                    <span class="oc-status"><%# Ui.StatusPill((string)Eval("OrderStatus")) %></span>
                </div>
                <div class="oc-items"><%# Ui.E(Eval("Items")) %></div>
                <div class="oc-foot">
                    <span class="oc-total">&#8377;<%# Ui.Money(Eval("TotalAmount")) %></span>
                    <div class="oc-actions">
                        <a class="btn btn-sm btn-outline-primary" href="<%# ResolveUrl("~/OrderDetails.aspx?id=" + Eval("OrderId")) %>"><i class="fa-solid fa-eye"></i> Details</a>
                        <asp:LinkButton ID="btnReorder" runat="server" CssClass="btn btn-sm btn-primary" CommandName="Reorder" CommandArgument='<%# Eval("OrderId") %>'><i class="fa-solid fa-rotate-right"></i> Reorder</asp:LinkButton>
                        <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-sm btn-outline-danger js-order-cancel" CommandName="Cancel" CommandArgument='<%# Eval("OrderId") %>'
                            Visible='<%# (string)Eval("OrderStatus") == "Pending" && (string)Eval("PaymentStatus") != "Success" %>'
                            OnClientClick="return OCPS.confirmAndLoad(this, 'Cancel this order?', 'Processing...');"><i class="fa-solid fa-xmark"></i> Cancel</asp:LinkButton>
                    </div>
                </div>
            </div>
        </ItemTemplate>
    </asp:Repeater>

    <input type="hidden" id="liveStatusUrl" value="<%= ResolveUrl("~/OrderStatus.ashx") %>" />
    <script src="<%= ResolveUrl("~/Content/live.js") %>?v=2"></script>
</asp:Content>
