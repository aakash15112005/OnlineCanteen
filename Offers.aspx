<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Offers.aspx.cs" Inherits="OffersPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="page-title"><h1>Offers</h1></div>
    <p class="page-sub">Coupons you can apply at checkout and today&rsquo;s specials.</p>

    <section>
        <div class="section-head"><div><h2>Discount coupons</h2><p>Copy a code and paste it at checkout</p></div></div>
        <div class="coupon-grid"><asp:Literal ID="litCoupons" runat="server" /></div>
        <asp:Panel ID="pnlNoCoupons" runat="server" Visible="false" CssClass="card empty"><div class="em-ic"><i class="fa-solid fa-tags"></i></div><h5>No coupons right now</h5><p class="text-muted mb-0">Check back soon.</p></asp:Panel>
    </section>

    <section class="section">
        <div class="section-head"><div><h2>Today&rsquo;s specials</h2><p>Chef&rsquo;s picks of the day</p></div>
            <a class="link-more" href="<%= ResolveUrl("~/Menu.aspx") %>">Full menu <i class="fa-solid fa-arrow-right"></i></a></div>
        <div class="food-grid"><asp:Literal ID="litSpecials" runat="server" /></div>
        <asp:Panel ID="pnlNoSpecial" runat="server" Visible="false" CssClass="card empty"><div class="em-ic"><i class="fa-solid fa-fire"></i></div><h5>No specials today</h5><p class="text-muted mb-0">Explore the full menu instead.</p></asp:Panel>
    </section>
</asp:Content>
