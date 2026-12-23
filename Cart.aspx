<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Cart.aspx.cs" Inherits="CartPage" %>

<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="page-title"><h1>My Cart</h1></div>
    <p class="page-sub">Review your items, then continue to checkout.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="card empty">
        <div class="em-ic"><i class="fa-solid fa-bag-shopping"></i></div>
        <h4>Your cart is empty</h4>
        <p class="text-muted">Add something tasty from the menu and it will show up here.</p>
        <div><a class="btn btn-primary" href="<%= ResolveUrl("~/Menu.aspx") %>"><i class="fa-solid fa-utensils"></i> Explore Menu</a></div>
    </asp:Panel>

    <asp:Panel ID="pnlCart" runat="server" ClientIDMode="Static" Visible="false">
        <div class="row g-4">
            <div class="col-lg-8">
                <div class="card">
                    <asp:Repeater ID="rptCart" runat="server">
                        <ItemTemplate>
                            <div class="cart-line js-cart-line" data-cart-id="<%# Eval("CartId") %>">
                                <div class="thumb sk"><img class="sk-img" src="<%# Ui.U(Canteen.FoodImage(Eval("Image"))) %>" alt="<%# Ui.E(Eval("FoodName")) %>" /></div>
                                <div class="name"><%# Ui.E(Eval("FoodName")) %>
                                    <small>&#8377;<%# Ui.Money(Eval("Price")) %> each<%# (bool)Eval("CanOrder") ? "" : " &middot; <span class='text-danger'>Unavailable at this time</span>" %></small></div>
                                <div class="ctl">
                                    <span class="stepper">
                                        <button type="button" class="sb js-cart-change" data-op="dec" <%# (bool)Eval("CanOrder") ? "" : "disabled" %> aria-label="Decrease quantity">-</button>
                                        <span class="q js-cart-qty"><%# Eval("Quantity") %></span>
                                        <button type="button" class="sb js-cart-change" data-op="inc" <%# (bool)Eval("CanOrder") ? "" : "disabled" %> aria-label="Increase quantity">+</button>
                                    </span>
                                </div>
                                <div class="amt">&#8377;<%# Ui.Money(Eval("Amount")) %></div>
                                <button type="button" class="rm js-cart-remove" title="Remove"><i class="fa-regular fa-trash-can"></i></button>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
                <a class="btn btn-outline-primary mt-3" href="<%= ResolveUrl("~/Menu.aspx") %>"><i class="fa-solid fa-arrow-left"></i> Continue shopping</a>
            </div>
            <div class="col-lg-4">
                <div class="card p-4 summary">
                    <h5 class="mb-3">Order summary</h5>
                    <div class="sum-row"><span>Items</span><span id="cartItemCount"><asp:Literal ID="litCount" runat="server" /></span></div>
                    <div class="sum-row"><span>Subtotal</span><span>&#8377;<span id="cartSubtotal"><asp:Literal ID="litSubtotal" runat="server" /></span></span></div>
                    <div class="sum-row total"><span>Total</span><span>&#8377;<span id="cartTotal"><asp:Literal ID="litTotal" runat="server" /></span></span></div>
                    <p class="small text-muted mt-2 mb-3"><i class="fa-solid fa-tag"></i> Have a coupon? You can apply it at checkout.</p>
                    <asp:HyperLink ID="lnkCheckout" runat="server" NavigateUrl="~/Checkout.aspx" CssClass="btn btn-primary btn-lg w-100"><i class="fa-solid fa-lock"></i>&nbsp;Proceed to Checkout</asp:HyperLink>
                </div>
            </div>
        </div>
    </asp:Panel>
    <div id="cartAjaxEmpty" class="card empty" hidden>
        <div class="em-ic"><i class="fa-solid fa-bag-shopping"></i></div>
        <h4>Your cart is empty</h4>
        <p class="text-muted">Add something tasty from the menu and it will show up here.</p>
        <a class="btn btn-primary" href="<%= ResolveUrl("~/Menu.aspx") %>"><i class="fa-solid fa-utensils"></i> Explore Menu</a>
    </div>
</asp:Content>
