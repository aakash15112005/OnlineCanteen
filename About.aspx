<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="About.aspx.cs" Inherits="AboutPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="page-title"><h1>About us</h1></div>
    <p class="page-sub">The Online Pre-Order Canteen System (OCPS) lets employees order food before visiting the company canteen.</p>

    <div class="row g-4">
        <div class="col-lg-7">
            <div class="card p-4 mb-3">
                <h5 class="mb-3">Why pre-order?</h5>
                <p class="mb-2"><i class="fa-solid fa-check text-success me-2"></i>Skip the queue &ndash; your food is prepared before you arrive.</p>
                <p class="mb-2"><i class="fa-solid fa-check text-success me-2"></i>Every order gets a unique token. Show it at the counter to collect.</p>
                <p class="mb-2"><i class="fa-solid fa-check text-success me-2"></i>Pay by UPI or cash. The canteen staff confirm your payment.</p>
                <p class="mb-0"><i class="fa-solid fa-check text-success me-2"></i>You get a notification when your order is being prepared and when it is ready.</p>
            </div>
            <div class="info-grid" style="grid-template-columns:1fr 1fr">
                <div class="info"><div class="ic"><i class="fa-solid fa-location-dot"></i></div><div><b>Location</b><span><asp:Literal ID="litLoc" runat="server" /></span></div></div>
                <div class="info"><div class="ic"><i class="fa-solid fa-phone"></i></div><div><b>Phone</b><span><asp:Literal ID="litPhone" runat="server" /></span></div></div>
                <div class="info"><div class="ic"><i class="fa-solid fa-envelope"></i></div><div><b>Email</b><span><asp:Literal ID="litMail" runat="server" /></span></div></div>
                <div class="info"><div class="ic"><i class="fa-solid fa-utensils"></i></div><div><b>Canteen</b><span><asp:Literal ID="litName" runat="server" /></span></div></div>
            </div>
        </div>
        <div class="col-lg-5">
            <div class="card p-4">
                <h5 class="mb-2">Meal timings</h5>
                <ul class="slots-list"><asp:Literal ID="litSlots" runat="server" /></ul>
                <p class="small text-muted mt-3 mb-0">You can pre-order Breakfast, Lunch, Dinner and Snacks. Snacks are available throughout canteen operating hours.</p>
            </div>
        </div>
    </div>
</asp:Content>
