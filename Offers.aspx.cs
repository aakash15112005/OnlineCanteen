using System;
using System.Data;
using System.Text;

public partial class OffersPage : PublicPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (Session["UserId"] != null && (string)Session["UserType"] == "Admin") Response.Redirect("~/Admin/Offers.aspx");
        int uid = Session["UserId"] == null ? 0 : (int)Session["UserId"];

        DataTable c = Db.Table(
            @"SELECT Code, Description, DiscountType, DiscountValue, MinOrder, MaxDiscount, ValidTo FROM Coupon
              WHERE IsActive=1 AND (ValidFrom IS NULL OR ValidFrom <= CAST(GETDATE() AS DATE)) AND (ValidTo IS NULL OR ValidTo >= CAST(GETDATE() AS DATE))
              ORDER BY DiscountValue DESC");
        StringBuilder sb = new StringBuilder();
        foreach (DataRow r in c.Rows)
        {
            bool pct = (string)r["DiscountType"] == "Percent";
            string big = pct ? ((decimal)r["DiscountValue"]).ToString("0.##") + "%" : "\u20B9" + ((decimal)r["DiscountValue"]).ToString("0.##");
            string fine = "Min. order \u20B9" + ((decimal)r["MinOrder"]).ToString("0.##");
            if (r["ValidTo"] != DBNull.Value) fine += " &middot; valid till " + ((DateTime)r["ValidTo"]).ToString("dd MMM");
            sb.Append("<div class='coupon reveal'><div class='c-left'><b>" + big + "</b><small>OFF</small></div><div class='c-right'><code>" + Ui.E(r["Code"]) + "</code>" +
                      "<p>" + Ui.E(r["Description"]) + "<br /><small>" + fine + "</small></p>" +
                      "<button type='button' class='btn btn-sm btn-outline-primary js-copy' data-code='" + Ui.E(r["Code"]) + "'><i class='fa-regular fa-copy'></i> Copy code</button></div></div>");
        }
        litCoupons.Text = sb.ToString();
        pnlNoCoupons.Visible = c.Rows.Count == 0;

        DataTable t = Db.Table(
            "SELECT " + Ui.FoodCols + @", CASE WHEN fv.UserId IS NULL THEN 0 ELSE 1 END AS IsFav
             FROM FoodItem f JOIN Category c ON c.CategoryId = f.CategoryId
             LEFT JOIN Favourite fv ON fv.FoodId = f.FoodId AND fv.UserId = @u
             WHERE f.IsVeg = 1 AND f.IsSpecial = 1 ORDER BY f.IsAvailable DESC, f.FoodName", Db.P("@u", uid));
        StringBuilder g = new StringBuilder();
        for (int i = 0; i < t.Rows.Count; i++) g.Append(Ui.FoodCard(t.Rows[i], uid > 0, i));
        litSpecials.Text = g.ToString();
        pnlNoSpecial.Visible = t.Rows.Count == 0;
    }
}
