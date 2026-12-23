<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Menu.aspx.cs" Inherits="MenuPage" %>

<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="page-title"><h1>Explore Menu</h1></div>
    <p class="page-sub">Everything the canteen cooks today. Pre-order any meal in advance.</p>

    <div class="search-box mb-3">
        <i class="fa-solid fa-magnifying-glass s-ic"></i>
        <input type="search" value="<%= Ui.E(Q) %>" data-base="<%= SearchBase %>" placeholder="Search food, e.g. dosa, paneer, coffee..." autocomplete="off" aria-label="Search food" />
        <button type="button" class="s-clear" aria-label="Clear search"><i class="fa-solid fa-xmark"></i></button>
        <div class="suggest"></div>
    </div>

    <div class="chips" role="navigation" aria-label="Categories"><asp:Literal ID="litChips" runat="server" /></div>
    <div class="chips" aria-label="Filters"><asp:Literal ID="litFilters" runat="server" /></div>

    <div class="menu-bar"><span class="slot-note"><asp:Literal ID="litSummary" runat="server" /></span></div>

    <div class="food-grid mt-3"><asp:Literal ID="litGrid" runat="server" /></div>

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="empty">
        <div class="em-ic"><i class="fa-solid fa-magnifying-glass"></i></div>
        <h5>Nothing found</h5>
        <p class="text-muted">Try another word or clear the filters.</p>
        <a class="btn btn-primary" href="<%= ResolveUrl("~/Menu.aspx") %>">Show all food</a>
    </asp:Panel>
</asp:Content>
