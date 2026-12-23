using System;
using System.Data;
using System.Text;

public partial class AboutPage : PublicPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        litLoc.Text = Ui.E(Ui.Setting("CanteenLocation", "Ground floor, Main building"));
        litPhone.Text = Ui.E(Ui.Setting("CanteenPhone", "Ext. 100"));
        litMail.Text = Ui.E(Ui.Setting("CanteenEmail", "canteen@company.com"));
        litName.Text = Ui.E(Ui.Setting("CanteenName", "Orbit Tech Canteen"));
        StringBuilder sb = new StringBuilder();
        foreach (DataRow r in Db.Table("SELECT CategoryName, StartTime, EndTime FROM Category ORDER BY StartTime").Rows)
            sb.Append("<li><span>" + Ui.E(r["CategoryName"]) + "</span><span>" + ((TimeSpan)r["StartTime"]).ToString(@"hh\:mm") + " &ndash; " + ((TimeSpan)r["EndTime"]).ToString(@"hh\:mm") + "</span></li>");
        litSlots.Text = sb.ToString();
    }
}
