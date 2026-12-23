<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Checkout.aspx.cs" Inherits="CheckoutPage" %>

<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="page-title"><a class="ic-btn" href="<%= ResolveUrl("~/Cart.aspx") %>" aria-label="Back to cart"><i class="fa-solid fa-arrow-left"></i></a><h1>Checkout</h1></div>
    <p class="page-sub">Confirm your details and place your pre-order.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="card empty">
        <div class="em-ic"><i class="fa-solid fa-bag-shopping"></i></div>
        <h4>Nothing to check out</h4>
        <p class="text-muted">Your cart has no orderable items.</p>
        <div><a class="btn btn-primary" href="<%= ResolveUrl("~/Menu.aspx") %>">Explore Menu</a></div>
    </asp:Panel>

    <asp:Panel ID="pnlCheckout" runat="server">
        <div class="row g-4">
            <div class="col-lg-7">
                <div class="card p-4 mb-3">
                    <div class="d-flex justify-content-between align-items-center mb-3">
                        <h5 class="m-0"><i class="fa-regular fa-id-card text-muted me-2"></i>Employee details</h5>
                        <a class="btn btn-sm btn-outline-primary" href="<%= ResolveUrl("~/Profile.aspx") %>"><i class="fa-solid fa-pen"></i> Edit</a>
                    </div>
                    <div class="detail-grid"><asp:Literal ID="litDetails" runat="server" /></div>
                </div>

                <div class="card p-4 mb-3">
                    <h5 class="mb-2"><i class="fa-solid fa-bowl-food text-muted me-2"></i>Selected items</h5>
                    <asp:Literal ID="litItems" runat="server" />
                </div>

                <div class="card p-4">
                    <h5 class="mb-3"><i class="fa-regular fa-credit-card text-muted me-2"></i>Payment method</h5>
                    <label class="pay-opt">
                        <span class="ic"><i class="fa-solid fa-mobile-screen-button"></i></span>
                        <span class="lbl"><b>UPI</b><small>Pay with any UPI app. Staff confirm it at the counter.</small></span>
                        <input type="radio" name="pay" value="UPI" <%= PayMethod == "UPI" ? "checked" : "" %> />
                    </label>
                    <label class="pay-opt">
                        <span class="ic"><i class="fa-solid fa-money-bill-wave"></i></span>
                        <span class="lbl"><b>Cash at Canteen</b><small>Pay when you collect your food.</small></span>
                        <input type="radio" name="pay" value="Cash" <%= PayMethod == "Cash" ? "checked" : "" %> />
                    </label>
                    <p class="small text-muted mb-0"><i class="fa-solid fa-circle-info"></i> Your order is placed as &ldquo;payment pending&rdquo;. It is marked paid only after the canteen staff confirm the payment.</p>
                </div>
            </div>

            <div class="col-lg-5">
                <div class="card p-4 summary">
                    <h5 class="mb-3">Order summary</h5>
                    <label for="<%= txtCoupon.ClientID %>">Coupon code</label>
                    <div class="d-flex gap-2 mb-1">
                        <asp:TextBox ID="txtCoupon" runat="server" CssClass="form-control" MaxLength="30" placeholder="e.g. WELCOME10" autocomplete="off" />
                        <asp:Button ID="btnApply" runat="server" Text="Apply" CssClass="btn btn-dark" OnClick="btnApply_Click" CausesValidation="false" UseSubmitBehavior="false" />
                    </div>
                    <asp:Label ID="lblCoupon" runat="server" Visible="false" />
                    <asp:HiddenField ID="hfCoupon" runat="server" />
                    <asp:LinkButton ID="btnRemoveCoupon" runat="server" CssClass="small" OnClick="btnRemoveCoupon_Click" Visible="false"><i class="fa-solid fa-xmark"></i> Remove coupon</asp:LinkButton>
                    <div class="mt-3">
                        <div class="sum-row"><span>Subtotal</span><span>&#8377;<asp:Literal ID="litSubtotal" runat="server" /></span></div>
                        <asp:Panel ID="pnlDisc" runat="server" Visible="false" CssClass="sum-row disc"><span>Discount (<asp:Literal ID="litCode" runat="server" />)</span><span>- &#8377;<asp:Literal ID="litDiscount" runat="server" /></span></asp:Panel>
                        <div class="sum-row total"><span>Payable</span><span>&#8377;<asp:Literal ID="litTotal" runat="server" /></span></div>
                    </div>
                    <div class="eta mt-3 mb-3"><i class="fa-regular fa-clock"></i><div><b>About <asp:Literal ID="litEta" runat="server" /> minutes</b><small>Estimated preparation time</small></div></div>
                    <asp:Button ID="btnPlace" runat="server" Text="Place Order" CssClass="btn btn-primary btn-lg w-100" OnClick="btnPlace_Click"
                        OnClientClick="if (window.__placing) { return false; } window.__placing = true; return true;" />
                    <a class="btn btn-link w-100 mt-2" href="<%= ResolveUrl("~/Cart.aspx") %>">Back to cart</a>
                </div>
            </div>
        </div>
    </asp:Panel>
</asp:Content>
