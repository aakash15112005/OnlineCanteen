<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="FoodItems.aspx.cs" Inherits="AdminFoodItems" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h1>Manage Food Items</h1>
    <p class="page-sub">Add food items, set prices and mark items as sold out.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div class="row g-3">
        <div class="col-12 col-lg-3">
            <div class="card p-3 admin-food-form-card">
                <h5><asp:Literal ID="litMode" runat="server" Text="Add food item" /></h5>
                <asp:HiddenField ID="hfId" runat="server" Value="0" />
                <asp:HiddenField ID="hfImage" runat="server" />
                <div class="form-group"><label>Name</label><asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName" ErrorMessage="Name is required." CssClass="text-danger small" Display="Dynamic" /></div>
                <div class="form-group"><label>Category</label><asp:DropDownList ID="ddlCat" runat="server" CssClass="form-control" DataTextField="CategoryName" DataValueField="CategoryId" /></div>
                <div class="form-group"><label>Price (&#8377;)</label><asp:TextBox ID="txtPrice" runat="server" CssClass="form-control" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPrice" ErrorMessage="Price is required." CssClass="text-danger small" Display="Dynamic" />
                    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtPrice" ValidationExpression="^\d{1,8}(\.\d{1,2})?$" ErrorMessage="Enter a valid price." CssClass="text-danger small" Display="Dynamic" /></div>
                <div class="form-group"><label>Description</label><asp:TextBox ID="txtDesc" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="500" /></div>
                <div class="form-group"><label>Image (optional)</label><asp:FileUpload ID="fuImage" runat="server" CssClass="form-control" /></div>
                <div class="row g-2">
                    <div class="col-6 form-group"><label>Collection</label><asp:DropDownList ID="ddlCollection" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="None (normal meal)" /></asp:DropDownList></div>
                    <div class="col-3 form-group"><label>Prep (min)</label><asp:TextBox ID="txtPrep" runat="server" CssClass="form-control" Text="10" MaxLength="3" /></div>
                    <div class="col-3 form-group"><label>Rating</label><asp:TextBox ID="txtRating" runat="server" CssClass="form-control" Text="4.2" MaxLength="3" /></div>
                </div>
                <div class="form-group"><label>Ordering availability</label><asp:DropDownList ID="ddlAvailability" runat="server" CssClass="form-control">
                    <asp:ListItem Value="CategoryTiming" Text="Category timing (Breakfast / Lunch / Dinner)" />
                    <asp:ListItem Value="AllDay" Text="All day (Tea, Coffee, Cold Drinks, etc.)" />
                </asp:DropDownList><small class="text-muted">All-Day items ignore meal-category hours, but still respect manual availability.</small></div>
                <div class="form-group"><asp:CheckBox ID="chkAvail" runat="server" Checked="true" Text=" Available for ordering (manual switch)" /></div>
                <div class="form-group"><asp:CheckBox ID="chkVeg" runat="server" Visible="false" Checked="true" Text=" Vegetarian" /></div>
                <div class="form-group"><asp:CheckBox ID="chkSpecial" runat="server" Text=" Today's special (shown on the home page)" /></div>
                <asp:Button ID="btnSave" runat="server" Text="Save" CssClass="btn btn-primary" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn btn-link" OnClick="btnCancel_Click" CausesValidation="false" />
            </div>
        </div>
        <div class="col-12 col-lg-9">
            <div class="card admin-food-grid">
                <table class="table admin-items-table">
                    <thead class="thead-light"><tr><th class="col-food-image">Food image</th><th>Item name</th><th>Category</th><th>Price</th><th>Food information</th><th>Availability</th><th>Status</th><th>Enable / Disable</th><th>Edit</th><th>Delete</th></tr></thead>
                    <asp:Repeater ID="rptFood" runat="server" OnItemCommand="rptFood_ItemCommand">
                        <ItemTemplate>
                            <tr>
                                <td><img src='<%# ResolveUrl(Canteen.FoodImage(Eval("Image"))) %>' alt="" class="food-thumb" /></td>
                                <td><strong><%#: Eval("FoodName") %></strong></td>
                                <td><%#: Eval("CategoryName") %></td>
                                <td class="text-nowrap">&#8377;<%# Eval("Price", "{0:0.00}") %></td>
                                <td class="text-nowrap small"><%# (bool)Eval("IsVeg") ? "<span class='badge badge-success'>Veg</span>" : "<span class='badge badge-danger'>Non-veg</span>" %> <%# Eval("PrepMinutes") %> min<%# (bool)Eval("IsSpecial") ? " &middot; <i class='fa-solid fa-fire text-warning' title='Special'></i>" : "" %></td>
                                <td><span class="badge badge-info"><%# Eval("AvailabilityType").ToString() == "AllDay" ? "All Day" : "Category time" %></span></td>
                                <td><span class='badge <%# (bool)Eval("IsAvailable") ? "badge-success" : "badge-secondary" %>'><%# (bool)Eval("IsAvailable") ? "Enabled" : "Disabled" %></span></td>
                                <td><asp:Button runat="server" Text='<%# (bool)Eval("IsAvailable") ? "Disable" : "Enable" %>' CommandName="Toggle" CommandArgument='<%# Eval("FoodId") %>' CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" /></td>
                                <td><asp:Button runat="server" Text="Edit" CommandName="Edit" CommandArgument='<%# Eval("FoodId") %>' CssClass="btn btn-sm btn-outline-primary" CausesValidation="false" /></td>
                                <td><asp:Button runat="server" Text="Delete" CommandName="Del" CommandArgument='<%# Eval("FoodId") %>' CssClass="btn btn-sm btn-outline-danger" CausesValidation="false" OnClientClick="return OCPS.confirmAndLoad(this, 'Delete this item?', 'Deleting...');" /></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </table>
            </div>
        </div>
    </div>
</asp:Content>
