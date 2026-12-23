<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Offers.aspx.cs" Inherits="AdminOffers" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h1>Offers &amp; Coupons</h1>
    <p class="page-sub">Create discount codes employees can apply at checkout. Today&rsquo;s specials are set on the Food Items page.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div class="row g-3">
        <div class="col-xl-4">
            <div class="card p-4">
                <h5><asp:Literal ID="litMode" runat="server" Text="Add coupon" /></h5>
                <asp:HiddenField ID="hfId" runat="server" Value="0" />
                <div class="form-group"><label>Code</label><asp:TextBox ID="txtCode" runat="server" CssClass="form-control" MaxLength="30" placeholder="e.g. LUNCH10" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCode" ErrorMessage="Code is required." CssClass="text-danger small" Display="Dynamic" /></div>
                <div class="form-group"><label>Description</label><asp:TextBox ID="txtDesc" runat="server" CssClass="form-control" MaxLength="200" /></div>
                <div class="row g-2">
                    <div class="col-6 form-group"><label>Type</label><asp:DropDownList ID="ddlType" runat="server" CssClass="form-select"><asp:ListItem Value="Percent" Text="Percent (%)" /><asp:ListItem Value="Flat" Text="Flat amount (&#8377;)" /></asp:DropDownList></div>
                    <div class="col-6 form-group"><label>Value</label><asp:TextBox ID="txtValue" runat="server" CssClass="form-control" placeholder="10" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtValue" ErrorMessage="Value is required." CssClass="text-danger small" Display="Dynamic" /></div>
                    <div class="col-6 form-group"><label>Minimum order (&#8377;)</label><asp:TextBox ID="txtMin" runat="server" CssClass="form-control" Text="0" /></div>
                    <div class="col-6 form-group"><label>Max discount (&#8377;)</label><asp:TextBox ID="txtMax" runat="server" CssClass="form-control" placeholder="optional" /></div>
                    <div class="col-6 form-group"><label>Valid from</label><asp:TextBox ID="txtFrom" runat="server" CssClass="form-control" TextMode="Date" /></div>
                    <div class="col-6 form-group"><label>Valid until</label><asp:TextBox ID="txtTo" runat="server" CssClass="form-control" TextMode="Date" /></div>
                </div>
                <div class="form-group"><asp:CheckBox ID="chkOnce" runat="server" Text=" One use per employee" /></div>
                <div class="form-group"><asp:CheckBox ID="chkActive" runat="server" Checked="true" Text=" Active" /></div>
                <div><asp:Button ID="btnSave" runat="server" Text="Save" CssClass="btn btn-primary" OnClick="btnSave_Click" />
                    <asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn btn-link" OnClick="btnCancel_Click" CausesValidation="false" /></div>
            </div>
        </div>
        <div class="col-xl-8">
            <div class="card table-wrap">
                <table class="table">
                    <thead><tr><th>Code</th><th>Discount</th><th>Rules</th><th>Status</th><th></th></tr></thead>
                    <asp:Repeater ID="rptCoupons" runat="server" OnItemCommand="rptCoupons_ItemCommand">
                        <ItemTemplate>
                            <tr>
                                <td><strong><%# Ui.E(Eval("Code")) %></strong><br /><small class="text-muted"><%# Ui.E(Eval("Description")) %></small></td>
                                <td class="text-nowrap"><%# (string)Eval("DiscountType") == "Percent" ? Ui.Money(Eval("DiscountValue")) + "%" : "&#8377;" + Ui.Money(Eval("DiscountValue")) %></td>
                                <td class="small">Min &#8377;<%# Ui.Money(Eval("MinOrder")) %><%# Eval("MaxDiscount") == DBNull.Value ? "" : " &middot; max &#8377;" + Ui.Money(Eval("MaxDiscount")) %><%# (bool)Eval("OncePerUser") ? " &middot; once per employee" : "" %><br />
                                    <%# Eval("ValidFrom") == DBNull.Value ? "" : "from " + ((DateTime)Eval("ValidFrom")).ToString("dd MMM yyyy") + " " %><%# Eval("ValidTo") == DBNull.Value ? "" : "until " + ((DateTime)Eval("ValidTo")).ToString("dd MMM yyyy") %></td>
                                <td><span class='badge <%# (bool)Eval("IsActive") ? "badge-success" : "badge-secondary" %>'><%# (bool)Eval("IsActive") ? "Active" : "Off" %></span></td>
                                <td><div class="act">
                                    <asp:Button runat="server" Text='<%# (bool)Eval("IsActive") ? "Turn off" : "Turn on" %>' CommandName="Toggle" CommandArgument='<%# Eval("CouponId") %>' CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" />
                                    <asp:Button runat="server" Text="Edit" CommandName="Edit" CommandArgument='<%# Eval("CouponId") %>' CssClass="btn btn-sm btn-outline-primary" CausesValidation="false" />
                                    <asp:Button runat="server" Text="Delete" CommandName="Del" CommandArgument='<%# Eval("CouponId") %>' CssClass="btn btn-sm btn-outline-danger" CausesValidation="false" OnClientClick="return OCPS.confirmAndLoad(this, 'Delete this coupon?', 'Deleting...');" />
                                </div></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </table>
                <asp:Label ID="lblNone" runat="server" Text="No coupons yet." CssClass="d-block p-3 text-muted" Visible="false" />
            </div>
        </div>
    </div>
</asp:Content>
