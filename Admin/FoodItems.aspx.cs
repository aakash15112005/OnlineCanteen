using System;
using System.Data;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class AdminFoodItems : AdminPage
{
    private const int MaxImageBytes = 2 * 1024 * 1024;
    // pictures are always stored as ~/Images/food/<32 hex chars>.<ext>; anything else is never touched on disk
    private static readonly Regex SafeImagePath = new Regex(@"^~/Images/food/[0-9a-f]{32}\.(jpg|jpeg|png|gif|webp)$", RegexOptions.Compiled);

    protected void Page_Load(object sender, EventArgs e)
    {
        // Image uploads require a real multipart postback; all other controls in the master UpdatePanel stay asynchronous.
        ScriptManager manager = ScriptManager.GetCurrent(Page);
        if (manager != null) manager.RegisterPostBackControl(btnSave);
        if (IsPostBack) return;
        BindCats();
        Bind();
    }

    private void BindCats()
    {
        ddlCat.DataSource = Db.Table("SELECT CategoryId, CategoryName FROM Category ORDER BY StartTime");
        ddlCat.DataBind();
    }

    private void Bind()
    {
        rptFood.DataSource = Db.Table(
            @"SELECT f.FoodId, f.FoodName, f.Price, f.Image, f.IsAvailable, f.IsVeg, f.IsSpecial, f.PrepMinutes, f.AvailabilityType, c.CategoryName
              FROM FoodItem f JOIN Category c ON c.CategoryId = f.CategoryId WHERE f.IsVeg = 1 ORDER BY c.StartTime, f.FoodName");
        rptFood.DataBind();
    }

    private void ResetForm()
    {
        hfId.Value = "0";
        hfImage.Value = "";
        txtName.Text = txtPrice.Text = txtDesc.Text = "";
        chkAvail.Checked = true;
        ddlAvailability.SelectedValue = "CategoryTiming";
        chkVeg.Checked = true;
        chkSpecial.Checked = false;
        txtPrep.Text = "10";
        txtRating.Text = "4.2";
        ddlCollection.SelectedValue = "";
        litMode.Text = "Add food item";
    }

    /// <summary>Checks the first bytes of the file, so a renamed .exe / .html cannot be uploaded as a "picture".</summary>
    private static bool LooksLikeImage(byte[] b, string ext)
    {
        if (b == null || b.Length < 12) return false;
        switch (ext)
        {
            case ".jpg":
            case ".jpeg": return b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
            case ".png": return b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;
            case ".gif": return b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x38;
            case ".webp": return b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 &&
                                 b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50;
            default: return false;
        }
    }

    private void DeleteImageFile(string virtualPath)
    {
        if (string.IsNullOrEmpty(virtualPath) || !SafeImagePath.IsMatch(virtualPath)) return;
        try
        {
            string p = Server.MapPath(virtualPath);
            if (File.Exists(p)) File.Delete(p);
        }
        catch { /* a locked file is not worth failing the request */ }
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        if (ddlCat.Items.Count == 0) { Msg(lblMsg, "Add a category first.", false); return; }

        decimal price;
        if (!decimal.TryParse(txtPrice.Text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out price) || price <= 0)
        {
            Msg(lblMsg, "Enter a valid price greater than zero.", false);
            return;
        }
        string name = txtName.Text.Trim();
        string desc = txtDesc.Text.Trim();
        if (name.Length == 0) { Msg(lblMsg, "Name is required.", false); return; }
        if (name.Length > 100) { Msg(lblMsg, "Name can have at most 100 characters.", false); return; }
        if (desc.Length > 500) { Msg(lblMsg, "Description can have at most 500 characters.", false); return; }

        int prep;
        if (!int.TryParse(txtPrep.Text.Trim(), out prep) || prep < 1 || prep > 240) { Msg(lblMsg, "Preparation time must be between 1 and 240 minutes.", false); return; }
        decimal rating;
        if (!decimal.TryParse(txtRating.Text.Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out rating) || rating < 0 || rating > 5)
        { Msg(lblMsg, "Rating must be a number between 0 and 5.", false); return; }
        rating = Math.Round(rating, 1);
        string collection = ddlCollection.SelectedValue == "" ? null : ddlCollection.SelectedValue;
        string availabilityType = ddlAvailability.SelectedValue == "AllDay" ? "AllDay" : "CategoryTiming";

        int id;
        if (!int.TryParse(hfId.Value, out id)) id = 0;
        int catId = int.Parse(ddlCat.SelectedValue);

        // the same dish must not be added twice to one meal slot
        object dup = Db.Scalar("SELECT TOP 1 FoodId FROM FoodItem WHERE FoodName=@n AND CategoryId=@c AND FoodId<>@f",
            Db.P("@n", name), Db.P("@c", catId), Db.P("@f", id));
        if (dup != null) { Msg(lblMsg, "This category already has an item with the same name.", false); return; }

        // the current picture is read from the database (not from a hidden form field that a user could change)
        string oldImage = null;
        if (id > 0)
        {
            object o = Db.Scalar("SELECT Image FROM FoodItem WHERE FoodId=@f", Db.P("@f", id));
            oldImage = o == null ? null : (string)o;
        }
        string image = oldImage;
        string newFile = null;

        if (fuImage.HasFile)
        {
            string ext = Path.GetExtension(fuImage.FileName).ToLower();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif" && ext != ".webp")
            {
                Msg(lblMsg, "Only jpg, png, gif or webp images are allowed.", false);
                return;
            }
            if (fuImage.PostedFile.ContentLength > MaxImageBytes)
            {
                Msg(lblMsg, "The picture is too large (maximum 2 MB).", false);
                return;
            }
            byte[] bytes = fuImage.FileBytes;
            if (!LooksLikeImage(bytes, ext))
            {
                Msg(lblMsg, "This file is not a valid picture.", false);
                return;
            }
            string folder = Server.MapPath("~/Images/food");
            Directory.CreateDirectory(folder);
            string fileName = Guid.NewGuid().ToString("N") + ext;
            File.WriteAllBytes(Path.Combine(folder, fileName), bytes);
            newFile = "~/Images/food/" + fileName;
            image = newFile;
        }

        try
        {
            if (id == 0)
                Db.Exec("INSERT INTO FoodItem (FoodName, CategoryId, Description, Price, Image, IsAvailable, IsVeg, PrepMinutes, Rating, Collection, IsSpecial, AvailabilityType) VALUES (@n, @c, @d, @p, @i, @a, @v, @pm, @rt, @col, @sp, @at)",
                    Db.P("@n", name), Db.P("@c", catId), Db.P("@d", desc),
                    Db.P("@p", price), Db.P("@i", string.IsNullOrEmpty(image) ? null : image), Db.P("@a", chkAvail.Checked),
                    Db.P("@v", chkVeg.Checked), Db.P("@pm", prep), Db.P("@rt", rating), Db.P("@col", collection), Db.P("@sp", chkSpecial.Checked), Db.P("@at", availabilityType));
            else
                Db.Exec("UPDATE FoodItem SET FoodName=@n, CategoryId=@c, Description=@d, Price=@p, Image=@i, IsAvailable=@a, IsVeg=@v, PrepMinutes=@pm, Rating=@rt, Collection=@col, IsSpecial=@sp, AvailabilityType=@at WHERE FoodId=@f",
                    Db.P("@n", name), Db.P("@c", catId), Db.P("@d", desc),
                    Db.P("@p", price), Db.P("@i", string.IsNullOrEmpty(image) ? null : image), Db.P("@a", chkAvail.Checked),
                    Db.P("@v", chkVeg.Checked), Db.P("@pm", prep), Db.P("@rt", rating), Db.P("@col", collection), Db.P("@sp", chkSpecial.Checked), Db.P("@at", availabilityType), Db.P("@f", id));
        }
        catch
        {
            DeleteImageFile(newFile);   // do not leave an orphan file behind
            throw;
        }

        if (newFile != null && oldImage != null) DeleteImageFile(oldImage);   // the replaced picture is no longer needed

        ResetForm();
        Msg(lblMsg, "Food item saved.", true);
        Bind();
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        ResetForm();
    }

    protected void rptFood_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int id = int.Parse((string)e.CommandArgument);
        if (e.CommandName == "Toggle")
        {
            Db.Exec("UPDATE FoodItem SET IsAvailable = 1 - IsAvailable WHERE FoodId=@f", Db.P("@f", id));
        }
        else if (e.CommandName == "Edit")
        {
            DataTable t = Db.Table("SELECT * FROM FoodItem WHERE FoodId=@f", Db.P("@f", id));
            if (t.Rows.Count == 0) return;
            DataRow r = t.Rows[0];
            hfId.Value = id.ToString();
            txtName.Text = (string)r["FoodName"];
            ddlCat.SelectedValue = r["CategoryId"].ToString();
            txtPrice.Text = ((decimal)r["Price"]).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            txtDesc.Text = r["Description"] == DBNull.Value ? "" : (string)r["Description"];
            hfImage.Value = r["Image"] == DBNull.Value ? "" : (string)r["Image"];
            chkAvail.Checked = (bool)r["IsAvailable"];
            ddlAvailability.SelectedValue = Convert.ToString(r["AvailabilityType"]) == "AllDay" ? "AllDay" : "CategoryTiming";
            chkVeg.Checked = (bool)r["IsVeg"];
            chkSpecial.Checked = (bool)r["IsSpecial"];
            txtPrep.Text = r["PrepMinutes"].ToString();
            txtRating.Text = ((decimal)r["Rating"]).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            ddlCollection.SelectedValue = ""; // Removed collections are no longer selectable.
            litMode.Text = "Edit food item";
            return;
        }
        else if (e.CommandName == "Del")
        {
            if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM OrderItem WHERE FoodId=@f", Db.P("@f", id))) > 0)
            {
                // keep order history intact: hide the item instead of deleting it
                Db.Exec("DELETE FROM Cart WHERE FoodId=@f", Db.P("@f", id));
                Db.Exec("UPDATE FoodItem SET IsAvailable=0 WHERE FoodId=@f", Db.P("@f", id));
                Msg(lblMsg, "This item is part of past orders, so it was marked as sold out instead of being deleted.", false);
            }
            else
            {
                object img = Db.Scalar("SELECT Image FROM FoodItem WHERE FoodId=@f", Db.P("@f", id));
                Db.Exec("DELETE FROM Cart WHERE FoodId=@f", Db.P("@f", id));
                Db.Exec("DELETE FROM FoodItem WHERE FoodId=@f", Db.P("@f", id));
                if (img != null) DeleteImageFile((string)img);
                Msg(lblMsg, "Food item deleted.", true);
            }
        }
        Bind();
    }
}
