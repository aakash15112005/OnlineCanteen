<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="OrderDetails.aspx.cs" Inherits="OrderDetailsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div id="liveOrderDetails" data-order-id="<%= CurrentOrderId %>">
    <div class="page-title"><a class="ic-btn" href="<%= BackUrl %>" aria-label="Back"><i class="fa-solid fa-arrow-left"></i></a><h1>Order #<asp:Literal ID="litId" runat="server" /></h1></div>
    <p class="page-sub">Placed on <asp:Literal ID="litDate" runat="server" /></p>
    <div class="card p-4 mb-3" id="liveProgress"><asp:Literal ID="litProgress" runat="server" /></div>
    <asp:Panel ID="pnlPrepTime" runat="server" ClientIDMode="Static" CssClass="card p-3 mb-3">
        <div class="d-flex flex-wrap justify-content-between align-items-center gap-2">
            <div>
                <div class="text-muted small">ESTIMATED READY TIME</div>
                <strong><span id="liveEstimatedReady"><asp:Literal ID="litEstimatedReady" runat="server" /></span></strong>
            </div>
            <div class="text-md-end">
                <div class="text-muted small">TIME REMAINING</div>
                <strong id="prepCountdown" class="fs-4 text-success"
                    data-seconds="<%= PrepSeconds %>">--:--</strong>
                <div id="prepCountdownMessage" class="small text-muted">Your order is being prepared.</div>
            </div>
        </div>
    </asp:Panel>
    <div class="row g-3">
        <div class="col-md-4">
            <div class="card p-4 h-100">
                <div class="tk-label">Token</div>
                <div class="mb-3" style="font-size:1.4rem;font-weight:800;letter-spacing:.04em"><asp:Literal ID="litToken" runat="server" /></div>
                <p class="mb-2"><span class="text-muted">Customer</span><br /><asp:Literal ID="litUser" runat="server" /></p>
                <p class="mb-2"><span class="text-muted">Status</span><br /><span id="liveOrderStatus"><asp:Literal ID="litStatus" runat="server" /></span></p>
                <p class="mb-2"><span class="text-muted">Payment</span><br /><span id="liveOrderPayment"><asp:Literal ID="litPay" runat="server" /></span></p>
                <p class="mb-0"><span class="text-muted">Collected at</span><br /><asp:Literal ID="litCollected" runat="server" /></p>
            </div>
        </div>
        <div class="col-md-8">
            <div class="card table-wrap">
                <table class="table">
                    <thead><tr><th>Item</th><th>Qty</th><th>Price</th><th class="text-end">Amount</th></tr></thead>
                    <asp:Repeater ID="rptItems" runat="server">
                        <ItemTemplate>
                            <tr><td><%#: Eval("FoodName") %></td><td><%# Eval("Quantity") %></td><td>&#8377;<%# Eval("Price", "{0:0.00}") %></td><td class="text-end">&#8377;<%# Eval("Amount", "{0:0.00}") %></td></tr>
                        </ItemTemplate>
                    </asp:Repeater>
                    <tfoot>
                        <tr><td colspan="3" class="text-end text-muted">Subtotal</td><td class="text-end">&#8377;<asp:Literal ID="litSubtotal" runat="server" /></td></tr>
                        <asp:PlaceHolder ID="phDisc" runat="server" Visible="false"><tr><td colspan="3" class="text-end text-muted">Discount (<asp:Literal ID="litCode" runat="server" />)</td><td class="text-end text-success">- &#8377;<asp:Literal ID="litDiscount" runat="server" /></td></tr></asp:PlaceHolder>
                        <tr><td colspan="3" class="text-end fw-bold">Total</td><td class="text-end fw-bold">&#8377;<asp:Literal ID="litTotal" runat="server" /></td></tr>
                    </tfoot>
                </table>
            </div>
        </div>
    </div>
    <div class="d-flex gap-2 flex-wrap mt-3">
        <a href="<%= BackUrl %>" class="btn btn-outline-primary"><i class="fa-solid fa-arrow-left"></i> Back</a>
        <asp:LinkButton ID="btnReorder" runat="server" CssClass="btn btn-primary" Visible="false" CausesValidation="false" OnClick="btnReorder_Click"><i class="fa-solid fa-rotate-right"></i> Reorder</asp:LinkButton>
        <asp:Button ID="btnCancelOrder" runat="server" Text="Cancel order" CssClass="btn btn-outline-danger" Visible="false"
            CausesValidation="false" OnClick="btnCancelOrder_Click" OnClientClick="return OCPS.confirmAndLoad(this, 'Cancel this order?', 'Processing...');" />
    </div>
    </div>
    <input type="hidden" id="liveStatusUrl" value="<%= ResolveUrl("~/OrderStatus.ashx") %>" />
    <script>
        (function () {
            var timer = document.getElementById('prepCountdown');
            if (!timer) return;
            var remaining = parseInt(timer.getAttribute('data-seconds') || '0', 10);
            var message = document.getElementById('prepCountdownMessage');
            function render() {
                if (remaining <= 0) {
                    timer.textContent = '00:00';
                    if (message) message.textContent = 'Estimated preparation time reached. Please wait for the canteen to mark your order Ready.';
                    return;
                }
                var mins = Math.floor(remaining / 60);
                var secs = remaining % 60;
                timer.textContent = ((mins < 10 ? '0' : '') + mins) + ':' + ((secs < 10 ? '0' : '') + secs);
                remaining--;
                window.setTimeout(render, 1000);
            }
            render();
        })();
    </script>
    <script src="<%= ResolveUrl("~/Content/live.js") %>?v=2"></script>
</asp:Content>
