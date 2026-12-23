using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.UI.WebControls;

/// <summary>Admin: discount coupons used at checkout.</summary>
public partial class AdminOffers : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    private void Bind()
    {
        DataTable t = Db.Table("SELECT * FROM Coupon ORDER BY IsActive DESC, CouponId DESC");
        rptCoupons.DataSource = t;
        rptCoupons.DataBind();
        lblNone.Visible = t.Rows.Count == 0;
    }

    private void ResetForm()
    {
        hfId.Value = "0";
        txtCode.Text = txtDesc.Text = txtValue.Text = txtMax.Text = txtFrom.Text = txtTo.Text = "";
        txtMin.Text = "0";
        ddlType.SelectedValue = "Percent";
        chkOnce.Checked = false;
        chkActive.Checked = true;
        litMode.Text = "Add coupon";
    }

    private static bool Money(string s, out decimal v)
    {
        return decimal.TryParse(s.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out v);
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        string code = txtCode.Text.Trim().ToUpper();
        if (!Regex.IsMatch(code, @"^[A-Z0-9_-]{3,30}$")) { Msg(lblMsg, "Code: 3-30 letters, numbers, - or _ (no spaces).", false); return; }
        decimal value, min, max = 0;
        if (!Money(txtValue.Text, out value) || value <= 0) { Msg(lblMsg, "Enter a discount value greater than zero.", false); return; }
        if (ddlType.SelectedValue == "Percent" && value > 100) { Msg(lblMsg, "A percentage cannot be more than 100.", false); return; }
        if (!Money(txtMin.Text == "" ? "0" : txtMin.Text, out min) || min < 0) { Msg(lblMsg, "Minimum order must be zero or more.", false); return; }
        bool hasMax = txtMax.Text.Trim() != "";
        if (hasMax && (!Money(txtMax.Text, out max) || max <= 0)) { Msg(lblMsg, "Max discount must be greater than zero (or empty).", false); return; }

        DateTime dFrom = DateTime.MinValue, dTo = DateTime.MinValue;
        bool hasFrom = txtFrom.Text.Trim() != "", hasTo = txtTo.Text.Trim() != "";
        if (hasFrom && !DateTime.TryParse(txtFrom.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out dFrom)) { Msg(lblMsg, "Invalid start date.", false); return; }
        if (hasTo && !DateTime.TryParse(txtTo.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out dTo)) { Msg(lblMsg, "Invalid end date.", false); return; }
        if (hasFrom && hasTo && dTo < dFrom) { Msg(lblMsg, "The end date is before the start date.", false); return; }

        int id;
        if (!int.TryParse(hfId.Value, out id)) id = 0;
        SqlParameter[] p = new SqlParameter[] {
            Db.P("@c", code), Db.P("@d", txtDesc.Text.Trim()), Db.P("@t", ddlType.SelectedValue), Db.P("@v", value), Db.P("@m", min),
            Db.P("@x", hasMax ? (object)max : null), Db.P("@f", hasFrom ? (object)dFrom.Date : null), Db.P("@to", hasTo ? (object)dTo.Date : null),
            Db.P("@o", chkOnce.Checked), Db.P("@a", chkActive.Checked), Db.P("@id", id) };
        try
        {
            if (id == 0)
                Db.Exec(@"INSERT INTO Coupon (Code, Description, DiscountType, DiscountValue, MinOrder, MaxDiscount, ValidFrom, ValidTo, OncePerUser, IsActive)
                          VALUES (@c, @d, @t, @v, @m, @x, @f, @to, @o, @a)", p);
            else
                Db.Exec(@"UPDATE Coupon SET Code=@c, Description=@d, DiscountType=@t, DiscountValue=@v, MinOrder=@m, MaxDiscount=@x,
                                 ValidFrom=@f, ValidTo=@to, OncePerUser=@o, IsActive=@a WHERE CouponId=@id", p);
        }
        catch (SqlException ex)
        {
            if (!Db.IsDuplicate(ex)) throw;
            Msg(lblMsg, "A coupon with this code already exists.", false);
            return;
        }
        ResetForm();
        Msg(lblMsg, "Coupon saved.", true);
        Bind();
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        ResetForm();
    }

    protected void rptCoupons_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int id;
        if (!int.TryParse((string)e.CommandArgument, out id)) return;
        if (e.CommandName == "Toggle")
            Db.Exec("UPDATE Coupon SET IsActive = 1 - IsActive WHERE CouponId=@i", Db.P("@i", id));
        else if (e.CommandName == "Del")
        {
            Db.Exec("DELETE FROM Coupon WHERE CouponId=@i", Db.P("@i", id));
            Msg(lblMsg, "Coupon deleted. Past orders keep their discount.", true);
        }
        else if (e.CommandName == "Edit")
        {
            DataTable t = Db.Table("SELECT * FROM Coupon WHERE CouponId=@i", Db.P("@i", id));
            if (t.Rows.Count == 0) return;
            DataRow r = t.Rows[0];
            hfId.Value = id.ToString();
            txtCode.Text = (string)r["Code"];
            txtDesc.Text = r["Description"] == DBNull.Value ? "" : (string)r["Description"];
            ddlType.SelectedValue = (string)r["DiscountType"];
            txtValue.Text = ((decimal)r["DiscountValue"]).ToString("0.##", CultureInfo.InvariantCulture);
            txtMin.Text = ((decimal)r["MinOrder"]).ToString("0.##", CultureInfo.InvariantCulture);
            txtMax.Text = r["MaxDiscount"] == DBNull.Value ? "" : ((decimal)r["MaxDiscount"]).ToString("0.##", CultureInfo.InvariantCulture);
            txtFrom.Text = r["ValidFrom"] == DBNull.Value ? "" : ((DateTime)r["ValidFrom"]).ToString("yyyy-MM-dd");
            txtTo.Text = r["ValidTo"] == DBNull.Value ? "" : ((DateTime)r["ValidTo"]).ToString("yyyy-MM-dd");
            chkOnce.Checked = (bool)r["OncePerUser"];
            chkActive.Checked = (bool)r["IsActive"];
            litMode.Text = "Edit coupon";
            return;
        }
        Bind();
    }
}
