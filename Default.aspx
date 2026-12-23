<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Default.aspx.cs" Inherits="HomePage" %>

<asp:Content ContentPlaceHolderID="Body" runat="server">
    <%-- compact search (phones) --%>
    <div class="m-sub">
        <div class="search-box">
            <i class="fa-solid fa-magnifying-glass s-ic"></i>
            <input type="search" data-base="<%= ResolveUrl("~/Menu.aspx") %>" placeholder="Search food or category..." autocomplete="off" aria-label="Search food" />
            <button type="button" class="s-clear" aria-label="Clear"><i class="fa-solid fa-xmark"></i></button>
            <div class="suggest"></div>
        </div>
    </div>

    <%-- A. hero --%>
    <section class="hero">
        <div class="hero-copy">
            <span class="hello"><span class="live"></span>
                <asp:Literal ID="litHello" runat="server" /></span>
            <h1>
                <asp:Literal ID="litHeadline" runat="server" /></h1>
            <p>Pre-order your meal from the company canteen, get a token and collect it the moment it is ready. No queues, no waiting.</p>
            <div class="hero-cta">
                <a class="btn btn-primary btn-lg" href="<%= ResolveUrl("~/Menu.aspx") %>"><i class="fa-solid fa-utensils"></i>Explore Menu</a>
                <a class="btn btn-dark btn-lg" href="<%= OrderNowUrl %>"><i class="fa-solid fa-bag-shopping"></i>Order Now</a>
            </div>
            <div class="hero-meal">
                <asp:Literal ID="litMeal" runat="server" />
            </div>
        </div>
        <div class="hero-art">
            <img src="<%= ResolveUrl("~/Images/Banners/hero-plate.svg") %>" alt="A fresh canteen meal" width="340" height="340" />
        </div>
    </section>

    <%-- B. search (desktop) --%>
    <section class="section d-none d-lg-block">
        <div class="search-box">
            <i class="fa-solid fa-magnifying-glass s-ic"></i>
            <input type="search" data-base="<%= ResolveUrl("~/Menu.aspx") %>" placeholder="Search food by name or category - try 'paneer', 'coffee' or 'samosa'" autocomplete="off" aria-label="Search food" />
            <button type="button" class="s-clear" aria-label="Clear search"><i class="fa-solid fa-xmark"></i></button>
            <div class="suggest"></div>
        </div>
    </section>

    <%-- C. categories --%>
    <section class="section">
        <div class="section-head">
            <div>
                <h2>Food categories</h2>
                <p>Pick a meal time or a collection</p>
            </div>
            <a class="link-more" href="<%= ResolveUrl("~/Menu.aspx") %>">All food <i class="fa-solid fa-arrow-right"></i></a>
        </div>
        <div class="cat-row">
            <asp:Literal ID="litCats" runat="server" />
        </div>
    </section>

    <asp:Literal ID="litAgain" runat="server" />
    <asp:Literal ID="litPopular" runat="server" />
    <asp:Literal ID="litSpecial" runat="server" />
    <asp:Literal ID="litReco" runat="server" />

    <%-- G. how it works --%>
    <section class="section">
        <div class="section-head">
            <div>
                <h2>How it works</h2>
                <p>Five easy steps from desk to plate</p>
            </div>
        </div>
        <div class="steps">
            <div class="step reveal">
                <span class="n">1</span><div class="ic"><i class="fa-solid fa-compass"></i></div>
                <b>Explore Menu</b><small>Browse by meal or category</small>
            </div>
            <div class="step reveal" style="--i: 1">
                <span class="n">2</span><div class="ic"><i class="fa-solid fa-hand-pointer"></i></div>
                <b>Select Food</b><small>Add your favourites to the cart</small>
            </div>
            <div class="step reveal" style="--i: 2">
                <span class="n">3</span><div class="ic"><i class="fa-solid fa-bag-shopping"></i></div>
                <b>Place Pre-Order</b><small>Choose UPI or cash</small>
            </div>
            <div class="step reveal" style="--i: 3">
                <span class="n">4</span><div class="ic"><i class="fa-solid fa-ticket"></i></div>
                <b>Receive Token</b><small>A unique token is generated</small>
            </div>
            <div class="step reveal" style="--i: 4">
                <span class="n">5</span><div class="ic"><i class="fa-solid fa-circle-check"></i></div>
                <b>Collect Food</b><small>Show the token at the counter</small>
            </div>
        </div>
    </section>

    <%-- H. canteen information --%>
    <section class="section">
        <div class="section-head">
            <div>
                <h2>Company canteen</h2>
                <p>Everything you need to know before you visit</p>
            </div>
            <a class="link-more" href="<%= ResolveUrl("~/About.aspx") %>">More <i class="fa-solid fa-arrow-right"></i></a>
        </div>
        <div class="info-grid">
            <div class="info">
                <div class="ic"><i class="fa-regular fa-clock"></i></div>
                <div><b>Canteen timing</b><span><asp:Literal ID="litTiming" runat="server" /></span></div>
            </div>
            <div class="info">
                <div class="ic"><i class="fa-solid fa-bowl-food"></i></div>
                <div><b>Available meals</b><span><asp:Literal ID="litMeals" runat="server" /></span></div>
            </div>
            <div class="info">
                <div class="ic"><i class="fa-solid fa-location-dot"></i></div>
                <div><b>Location</b><span><asp:Literal ID="litLoc" runat="server" /></span></div>
            </div>
            <div class="info">
                <div class="ic"><i class="fa-solid fa-phone"></i></div>
                <div><b>Contact</b><span><asp:Literal ID="litContact" runat="server" /></span></div>
            </div>
        </div>
    </section>
</asp:Content>
