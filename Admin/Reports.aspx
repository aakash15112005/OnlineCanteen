<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Reports.aspx.cs" Inherits="AdminReports" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Reports</h2>
    <p class="page-sub">Orders, revenue and top selling items for a date range.</p>
    <div class="form-inline mb-3">
        <label class="me-2">From</label><asp:TextBox ID="txtFrom" runat="server" TextMode="Date" CssClass="form-control me-3" />
        <label class="me-2">To</label><asp:TextBox ID="txtTo" runat="server" TextMode="Date" CssClass="form-control me-3" />
        <asp:Button ID="btnShow" runat="server" Text="Show report" CssClass="btn btn-primary me-2" OnClick="btnShow_Click" />
        <asp:Button ID="btnCsv" runat="server" Text="Download orders (CSV)" CssClass="btn btn-outline-secondary" OnClick="btnCsv_Click" />
    </div>
    <asp:Label ID="lblRange" runat="server" CssClass="text-muted d-block mb-3" />
    <div class="row text-center mb-3">
        <div class="col-6 col-md-3 mb-2"><div class="card p-3"><div class="stat"><asp:Literal ID="litOrders" runat="server" /></div>Orders</div></div>
        <div class="col-6 col-md-3 mb-2"><div class="card p-3"><div class="stat">&#8377; <asp:Literal ID="litRevenue" runat="server" /></div>Revenue (payments received)</div></div>
        <div class="col-6 col-md-3 mb-2"><div class="card p-3"><div class="stat">&#8377; <asp:Literal ID="litPending" runat="server" /></div>Payments pending</div></div>
        <div class="col-6 col-md-3 mb-2"><div class="card p-3"><div class="stat"><asp:Literal ID="litItems" runat="server" /></div>Items sold</div></div>
    </div>
    <div class="row">
        <div class="col-md-6 mb-3">
            <div class="card"><div class="card-header">Orders by status</div>
                <table class="table"><asp:Repeater ID="rptStatus" runat="server"><ItemTemplate>
                    <tr><td><%#: Eval("OrderStatus") %></td><td class="text-end"><%# Eval("Cnt") %></td></tr></ItemTemplate></asp:Repeater></table></div>
            <div class="card mt-3"><div class="card-header">Payments by method</div>
                <table class="table"><asp:Repeater ID="rptMethod" runat="server"><ItemTemplate>
                    <tr><td><%#: Eval("PaymentMethod") %> (<%#: Eval("PaymentStatus") %>)</td><td class="text-end"><%# Eval("Cnt") %> &middot; &#8377; <%# Eval("Total", "{0:0.00}") %></td></tr></ItemTemplate></asp:Repeater></table></div>
        </div>
        <div class="col-md-6 mb-3">
            <div class="card"><div class="card-header">Top selling items</div>
                <table class="table"><thead class="thead-light"><tr><th>Item</th><th>Qty</th><th class="text-end">Amount</th></tr></thead>
                    <asp:Repeater ID="rptTop" runat="server"><ItemTemplate>
                        <tr><td><%#: Eval("FoodName") %></td><td><%# Eval("Qty") %></td><td class="text-end">&#8377; <%# Eval("Total", "{0:0.00}") %></td></tr></ItemTemplate></asp:Repeater></table></div>
        </div>
    </div>
</asp:Content>
