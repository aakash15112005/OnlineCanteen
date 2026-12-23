<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeFile="Categories.aspx.cs" Inherits="AdminCategories" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Manage Categories (meal-time slots)</h2>
    <p class="page-sub">Meal-time slots that group the food items.</p>
    <asp:Label ID="lblMsg" runat="server" Visible="false" />
    <div class="row">
        <div class="col-xl-4 col-lg-5 col-md-12 mb-3">
            <div class="card p-4 admin-form-card">
                <h5><asp:Literal ID="litMode" runat="server" Text="Add category" /></h5>
                <asp:HiddenField ID="hfId" runat="server" Value="0" />
                <div class="form-group"><label>Name</label><asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName" ErrorMessage="Name is required." CssClass="text-danger small" Display="Dynamic" /></div>
                <div class="row category-time-row">
                    <div class="form-group col-md-6 col-12"><label>Start time</label><asp:TextBox ID="txtStart" runat="server" CssClass="form-control" TextMode="Time" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtStart" ErrorMessage="Required." CssClass="text-danger small" Display="Dynamic" /></div>
                    <div class="form-group col-md-6 col-12"><label>End time</label><asp:TextBox ID="txtEnd" runat="server" CssClass="form-control" TextMode="Time" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEnd" ErrorMessage="Required." CssClass="text-danger small" Display="Dynamic" /></div>
                </div>
                <div class="form-group"><label>Description</label><asp:TextBox ID="txtDesc" runat="server" CssClass="form-control" MaxLength="255" /></div>
                <div class="form-group"><asp:CheckBox ID="chkEnabled" runat="server" Checked="true" Text=" Enable this category for ordering" /></div>
                <asp:Button ID="btnSave" runat="server" Text="Save" CssClass="btn btn-primary" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn btn-link" OnClick="btnCancel_Click" CausesValidation="false" />
            </div>
        </div>
        <div class="col-md-7 col-lg-8">
            <div class="card admin-category-grid">
                <table class="table admin-data-table">
                    <thead class="thead-light"><tr><th>Name</th><th>Time</th><th>Description</th><th>Items</th><th>Status</th><th></th></tr></thead>
                    <asp:Repeater ID="rptCats" runat="server" OnItemCommand="rptCats_ItemCommand">
                        <ItemTemplate>
                            <tr>
                                <td><strong><%#: Eval("CategoryName") %></strong></td>
                                <td><%# ((TimeSpan)Eval("StartTime")).ToString(@"hh\:mm") %> - <%# ((TimeSpan)Eval("EndTime")).ToString(@"hh\:mm") %></td>
                                <td><%#: Eval("Description") %></td>
                                <td><%# Eval("ItemCount") %></td>
                                <td><span class="badge <%# (bool)Eval("IsEnabled") ? "badge-success" : "badge-secondary" %>"><%# (bool)Eval("IsEnabled") ? "Enabled" : "Disabled" %></span></td>
                                <td>
                                    <asp:Button runat="server" Text='<%# (bool)Eval("IsEnabled") ? "Disable" : "Enable" %>' CommandName="Toggle" CommandArgument='<%# Eval("CategoryId") %>' CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" />
                                    <asp:Button runat="server" Text="Edit" CommandName="Edit" CommandArgument='<%# Eval("CategoryId") %>' CssClass="btn btn-sm btn-outline-primary" CausesValidation="false" />
                                    <asp:Button runat="server" Text="Delete" CommandName="Del" CommandArgument='<%# Eval("CategoryId") %>' CssClass="btn btn-sm btn-outline-danger" CausesValidation="false"
                                        OnClientClick="return OCPS.confirmAndLoad(this, 'Delete this category?', 'Deleting...');" />
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </table>
            </div>
        </div>
    </div>
</asp:Content>
