<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Orders.aspx.cs" Inherits="AdminOrders" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Manage Orders</h2>
    <p class="page-sub">Move an order forward: Pending &rarr; Preparing &rarr; Ready &rarr; Collected (or Cancelled before it is collected). Collected also marks the payment as received. Collected and Cancelled orders are final.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div class="form-inline mb-3">
        <label class="me-2">Status</label>
        <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control me-3" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" />
        <label class="me-2">Date</label>
        <asp:TextBox ID="txtDate" runat="server" TextMode="Date" CssClass="form-control me-3" AutoPostBack="true" OnTextChanged="Filter_Changed" />
        <asp:Button ID="btnClear" runat="server" Text="Clear filters" CssClass="btn btn-outline-secondary" OnClick="btnClear_Click" />
    </div>
    <div class="card table-wrap">
        <table class="table">
            <thead class="thead-light"><tr><th>Token</th><th>Order</th><th>Employee</th><th>Date</th><th>Total</th><th>Payment</th><th>Status</th><th>Estimated Ready</th><th>Time Remaining</th><th></th></tr></thead>
            <asp:Repeater ID="rptOrders" runat="server" OnItemCommand="rptOrders_ItemCommand">
                <ItemTemplate>
                    <tr>
                        <td><strong><%#: Eval("TokenNumber") %></strong></td>
                        <td><a href='<%# ResolveUrl("~/OrderDetails.aspx?id=") %><%# Eval("OrderId") %>'>#<%# Eval("OrderId") %></a></td>
                        <td><%#: Eval("FullName") %></td>
                        <td><%# Eval("OrderDate", "{0:dd MMM HH:mm}") %></td>
                        <td>&#8377; <%# Eval("TotalAmount", "{0:0.00}") %></td>
                        <td><%#: Eval("PaymentMethod") %> <span class='badge <%# Canteen.BadgeClass((string)Eval("PaymentStatus")) %>'><%#: Eval("PaymentStatus") %></span></td>
                        <td>
                            <asp:DropDownList ID="ddlRowStatus" runat="server" CssClass="form-control form-control-sm d-inline-block" Width="130" DataSource='<%# Canteen.StatusChoices((string)Eval("OrderStatus")) %>' SelectedValue='<%# Eval("OrderStatus") %>' Enabled='<%# Canteen.NextStatuses((string)Eval("OrderStatus")).Length > 0 %>' />
                        </td>
                        <td>
                            <%# Eval("OrderStatus").ToString() == "Preparing" && Eval("EstimatedReadyAt") != DBNull.Value ? Convert.ToDateTime(Eval("EstimatedReadyAt")).ToString("hh:mm tt") : "—" %>
                        </td>
                        <td>
                            <%# Eval("OrderStatus").ToString() == "Preparing" ? "<span class='admin-prep-countdown' data-seconds='" + Eval("PrepSeconds") + "'>" + (Convert.ToInt32(Eval("PrepSeconds")) > 0 ? "Calculating..." : "Time reached") + "</span>" : (Eval("OrderStatus").ToString() == "Ready" ? "Ready" : "—") %>
                        </td>
                        <td><asp:Button ID="btnSaveOrder" runat="server" Text="Update" CssClass="btn btn-sm btn-primary" CommandName="Save" CommandArgument='<%# Eval("OrderId") %>' UseSubmitBehavior="false" Enabled='<%# Canteen.NextStatuses((string)Eval("OrderStatus")).Length > 0 %>' /></td>
                    </tr>
                </ItemTemplate>
            </asp:Repeater>
        </table>
    </div>
    <asp:Label ID="lblEmpty" runat="server" Visible="false" CssClass="d-block text-center text-muted mt-3" Text="No orders found." />
    <asp:Label ID="lblLimit" runat="server" Visible="false" CssClass="d-block text-center text-muted small mt-2" Text="Showing the latest 200 orders. Use the status or date filter to narrow the list." />
    <asp:Button ID="btnRefresh" runat="server" ClientIDMode="Static" Text="Refresh orders" CssClass="btn btn-outline-primary btn-sm mt-3" OnClick="btnRefresh_Click" />
    <input type="hidden" id="liveNewOrdersUrl" value="<%= ResolveUrl("~/NewOrders.ashx") %>" />
    <script>
        (function () {
            function updatePrepTimers() {
                var timers = document.querySelectorAll('.admin-prep-countdown');
                for (var i = 0; i < timers.length; i++) {
                    var el = timers[i];
                    var seconds = parseInt(el.getAttribute('data-seconds') || '0', 10);
                    if (seconds <= 0) {
                        el.textContent = 'Time reached';
                        continue;
                    }
                    var mins = Math.floor(seconds / 60);
                    var secs = seconds % 60;
                    el.textContent = mins + ':' + (secs < 10 ? '0' : '') + secs;
                    el.setAttribute('data-seconds', seconds - 1);
                }
            }
            updatePrepTimers();
            window.setInterval(updatePrepTimers, 1000);
        })();
    </script>
    <script src="<%= ResolveUrl("~/Content/live-admin.js") %>?v=3"></script>
</asp:Content>
