using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

public partial class AdminCategories : AdminPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    private void Bind()
    {
        rptCats.DataSource = Db.Table(
            @"SELECT c.CategoryId, c.CategoryName, c.StartTime, c.EndTime, c.Description, c.IsEnabled,
                     (SELECT COUNT(*) FROM FoodItem f WHERE f.CategoryId = c.CategoryId) AS ItemCount
              FROM Category c ORDER BY c.StartTime");
        rptCats.DataBind();
    }

    private void ResetForm()
    {
        hfId.Value = "0";
        txtName.Text = txtStart.Text = txtEnd.Text = txtDesc.Text = "";
        chkEnabled.Checked = true;
        litMode.Text = "Add category";
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;
        TimeSpan start, end;
        if (!TimeSpan.TryParse(txtStart.Text, out start) || !TimeSpan.TryParse(txtEnd.Text, out end) ||
            start < TimeSpan.Zero || start >= TimeSpan.FromDays(1) || end < TimeSpan.Zero || end >= TimeSpan.FromDays(1) || end <= start)
        {
            Msg(lblMsg, "End time must be after the start time (same day).", false);
            return;
        }
        int id;
        if (!int.TryParse(hfId.Value, out id)) id = 0;

        // two meal slots must not overlap (a slot may start exactly when the previous one ends)
        object clash = Db.Scalar(
            "SELECT TOP 1 CategoryName FROM Category WHERE CategoryId<>@i AND StartTime < @e AND EndTime > @s",
            Db.P("@i", id), Db.P("@s", start), Db.P("@e", end));
        if (clash != null)
        {
            Msg(lblMsg, "This time overlaps with the slot \"" + Server.HtmlEncode((string)clash) + "\".", false);
            return;
        }

        try
        {
            if (id == 0)
                Db.Exec("INSERT INTO Category (CategoryName, StartTime, EndTime, Description, IsEnabled) VALUES (@n, @s, @e, @d, @en)",
                    Db.P("@n", txtName.Text.Trim()), Db.P("@s", start), Db.P("@e", end), Db.P("@d", txtDesc.Text.Trim()), Db.P("@en", chkEnabled.Checked));
            else
                Db.Exec("UPDATE Category SET CategoryName=@n, StartTime=@s, EndTime=@e, Description=@d, IsEnabled=@en WHERE CategoryId=@i",
                    Db.P("@n", txtName.Text.Trim()), Db.P("@s", start), Db.P("@e", end), Db.P("@d", txtDesc.Text.Trim()), Db.P("@en", chkEnabled.Checked), Db.P("@i", id));
        }
        catch (SqlException ex)
        {
            if (!Db.IsDuplicate(ex)) throw;
            Msg(lblMsg, "A category with this name already exists.", false);
            return;
        }
        ResetForm();
        Msg(lblMsg, "Category saved.", true);
        Bind();
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        ResetForm();
    }

    protected void rptCats_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int id = int.Parse((string)e.CommandArgument);
        if (e.CommandName == "Edit")
        {
            DataTable t = Db.Table("SELECT * FROM Category WHERE CategoryId=@i", Db.P("@i", id));
            if (t.Rows.Count == 0) return;
            DataRow r = t.Rows[0];
            hfId.Value = id.ToString();
            txtName.Text = (string)r["CategoryName"];
            txtStart.Text = ((TimeSpan)r["StartTime"]).ToString(@"hh\:mm");
            txtEnd.Text = ((TimeSpan)r["EndTime"]).ToString(@"hh\:mm");
            txtDesc.Text = r["Description"] == DBNull.Value ? "" : (string)r["Description"];
            chkEnabled.Checked = Convert.ToBoolean(r["IsEnabled"]);
            litMode.Text = "Edit category";
        }
        else if (e.CommandName == "Toggle")
        {
            Db.Exec("UPDATE Category SET IsEnabled=CASE WHEN IsEnabled=1 THEN 0 ELSE 1 END WHERE CategoryId=@i", Db.P("@i", id));
            Msg(lblMsg, "Category availability updated.", true);
            Bind();
        }
        else if (e.CommandName == "Del")
        {
            if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM FoodItem WHERE CategoryId=@i", Db.P("@i", id))) > 0)
                Msg(lblMsg, "This category still has food items. Move or delete them first.", false);
            else
            {
                Db.Exec("DELETE FROM Category WHERE CategoryId=@i", Db.P("@i", id));
                Msg(lblMsg, "Category deleted.", true);
                Bind();
            }
        }
    }
}
