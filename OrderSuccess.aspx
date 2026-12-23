<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="OrderSuccess.aspx.cs" Inherits="OrderSuccessPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="ticket">
        <div class="ticket-top">
            <div class="tick"><i class="fa-solid fa-check"></i></div>
            <h1>Order placed!</h1>
            <p>Show this token at the canteen counter</p>
        </div>
        <div class="ticket-body">
            <div class="cut"></div>
            <div class="tk-label">Your collection token</div>
            <span class="token-box"><asp:Literal ID="litToken" runat="server" /></span>
            <div class="tk-meta">
                <div><small>Order</small><b>#<asp:Literal ID="litOrder" runat="server" /></b></div>
                <div><small>Total</small><b>&#8377;<asp:Literal ID="litTotal" runat="server" /></b></div>
                <div><small>Payment</small><b><asp:Literal ID="litPay" runat="server" /></b></div>
            </div>
            <asp:Literal ID="litSaved" runat="server" />
            <asp:Literal ID="litEta" runat="server" />
            <asp:Literal ID="litProgress" runat="server" />
            <div class="mt-3"><asp:Literal ID="litPayAction" runat="server" /></div>
            <div class="d-grid gap-2 mt-3">
                <a class="btn btn-primary" href="<%= ResolveUrl("~/OrderDetails.aspx?id=") + OrderId %>"><i class="fa-solid fa-receipt"></i> View order</a>
                <a class="btn btn-outline-primary" href="<%= ResolveUrl("~/Menu.aspx") %>"><i class="fa-solid fa-utensils"></i> Order more</a>
                <asp:Button ID="btnCancelOrder" runat="server" Text="Cancel order" CssClass="btn btn-outline-danger" Visible="false"
                    CausesValidation="false" OnClick="btnCancelOrder_Click" OnClientClick="return OCPS.confirmAndLoad(this, 'Cancel this order?', 'Processing...');" />
            </div>
        </div>
    </div>
    <%-- reloads by itself when the canteen changes the order status (and hides Cancel once preparation starts) --%>
    <input type="hidden" id="liveStatusUrl" value="<%= ResolveUrl("~/OrderStatus.ashx") %>" />
    <script src="<%= ResolveUrl("~/Content/live.js") %>?v=2"></script>
</asp:Content>
