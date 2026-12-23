<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Dashboard.aspx.cs" Inherits="AdminDashboard" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-3">
        <div><h1 class="mb-1">Admin Dashboard</h1>
        <p class="page-sub mb-0">Live canteen operations &ndash; <%= Canteen.IstNow().ToString("dddd, dd MMM yyyy") %> (IST)</p></div>
        <div class="d-flex gap-2 flex-wrap">
            <a class="btn btn-primary" href="Orders.aspx"><i class="fa-solid fa-receipt"></i> Manage orders</a>
            <a class="btn btn-outline-primary" href="FoodItems.aspx"><i class="fa-solid fa-utensils"></i> Manage menu</a>
        </div>
    </div>

    <div class="stat-grid admin-stat-grid">
        <div class="card stat-card"><div class="stat-icon g"><i class="fa-solid fa-receipt"></i></div><div><div class="stat" data-stat="total"><asp:Literal ID="litTotal" runat="server" /></div><div class="stat-label">Total orders</div></div></div>
        <div class="card stat-card"><div class="stat-icon b"><i class="fa-solid fa-calendar-day"></i></div><div><div class="stat" data-stat="today"><asp:Literal ID="litToday" runat="server" /></div><div class="stat-label">Today&rsquo;s orders</div></div></div>
        <div class="card stat-card"><div class="stat-icon y"><i class="fa-solid fa-hourglass-half"></i></div><div><div class="stat" data-stat="pending"><asp:Literal ID="litPending" runat="server" /></div><div class="stat-label">Pending orders</div></div></div>
        <div class="card stat-card"><div class="stat-icon p"><i class="fa-solid fa-users"></i></div><div><div class="stat" data-stat="users"><asp:Literal ID="litUsers" runat="server" /></div><div class="stat-label">Total employees</div></div></div>
        <div class="card stat-card"><div class="stat-icon o"><i class="fa-solid fa-utensils"></i></div><div><div class="stat" data-stat="foods"><asp:Literal ID="litFoods" runat="server" /></div><div class="stat-label">Food items</div></div></div>
        <div class="card stat-card"><div class="stat-icon g"><i class="fa-solid fa-indian-rupee-sign"></i></div><div><div class="stat" data-stat="todayRevenue">&#8377;<asp:Literal ID="litRevenue" runat="server" /></div><div class="stat-label">Today&rsquo;s revenue</div></div></div>
        <div class="card stat-card"><div class="stat-icon y"><i class="fa-solid fa-fire-burner"></i></div><div><div class="stat" data-stat="preparing"><asp:Literal ID="litPreparing" runat="server" /></div><div class="stat-label">Preparing</div></div></div>
        <div class="card stat-card"><div class="stat-icon b"><i class="fa-solid fa-bell-concierge"></i></div><div><div class="stat" data-stat="ready"><asp:Literal ID="litReady" runat="server" /></div><div class="stat-label">Ready for pickup</div></div></div>
        <div class="card stat-card"><div class="stat-icon g"><i class="fa-solid fa-circle-check"></i></div><div><div class="stat" data-stat="completed"><asp:Literal ID="litCompleted" runat="server" /></div><div class="stat-label">Completed</div></div></div>
        <div class="card stat-card"><div class="stat-icon p"><i class="fa-solid fa-chart-line"></i></div><div><div class="stat" data-stat="monthRevenue">&#8377;<asp:Literal ID="litMonthRevenue" runat="server" /></div><div class="stat-label">This month revenue</div></div></div>
    </div>

    <div class="row g-3 mt-1">
        <div class="col-lg-7"><div class="card chart-card h-100"><h3>Revenue &ndash; last 7 days</h3><div class="sub">Confirmed payments, cancelled orders excluded</div>
            <div class="bars"><asp:Literal ID="litBars" runat="server" /></div></div></div>
        <div class="col-lg-5"><div class="card chart-card h-100"><h3>Orders by status</h3><div class="sub">All time</div><asp:Literal ID="litStatus" runat="server" /></div></div>
    </div>
    <div class="row g-3 mt-1">
        <div class="col-lg-5"><div class="card chart-card h-100"><h3>Top selling items</h3><div class="sub">Quantity ordered, all time</div><asp:Literal ID="litTop" runat="server" /></div></div>
        <div class="col-lg-7">
            <div class="card table-wrap h-100">
                <div class="card-header d-flex justify-content-between align-items-center">Recent orders <a class="btn btn-sm btn-outline-primary" href="Orders.aspx">View all</a></div>
                <table class="table">
                    <thead><tr><th>Token</th><th>Employee</th><th>Total</th><th>Status</th><th></th></tr></thead>
                    <asp:Repeater ID="rptRecent" runat="server">
                        <ItemTemplate>
                            <tr>
                                <td><strong><%# Eval("TokenNumber") == DBNull.Value ? "-" : Ui.E(Eval("TokenNumber")) %></strong><br /><small class="text-muted"><%# ((DateTime)Eval("OrderDate")).ToString("dd MMM HH:mm") %></small></td>
                                <td><%# Ui.E(Eval("FullName")) %></td>
                                <td class="text-nowrap">&#8377;<%# Ui.Money(Eval("TotalAmount")) %></td>
                                <td><%# Ui.StatusPill((string)Eval("OrderStatus")) %></td>
                                <td><a class="btn btn-sm btn-outline-primary" href="<%# ResolveUrl("~/OrderDetails.aspx?id=" + Eval("OrderId")) %>">View</a></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </table>
                <asp:Label ID="lblNone" runat="server" Text="No orders yet." CssClass="d-block p-3 text-muted" Visible="false" />
            </div>
        </div>
    </div>
    <script src="<%= ResolveUrl("~/Content/admin-dashboard.js") %>"></script>
</asp:Content>
