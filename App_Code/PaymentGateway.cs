using System;
using System.Configuration;
using System.Web;

/// <summary>
/// Payment structure. Today the canteen takes payment at the counter (Cash) or by UPI scan / UPI app, and the
/// canteen staff press "Confirm payment received" (Admin > Payments) - the website never claims a payment is done by itself.
///
/// To add a real online gateway (for example PhonePe): implement IPaymentGateway (create the payment request, return the
/// redirect URL), add a callback page that verifies the gateway signature and then calls Canteen.MarkPaymentSuccess(orderId),
/// and register it in Payments.Gateway. Nothing else in the site has to change.
/// </summary>
public interface IPaymentGateway
{
    string Name { get; }
    /// <summary>Link that opens the customer's UPI app with the amount filled in, or null when no UPI id is configured.</summary>
    string BuildPayLink(int orderId, string token, decimal amount);
}

public class ManualUpiGateway : IPaymentGateway
{
    public string Name { get { return "UPI"; } }

    public string BuildPayLink(int orderId, string token, decimal amount)
    {
        string upi = ConfigurationManager.AppSettings["UpiId"];
        if (string.IsNullOrEmpty(upi)) return null;
        string payee = Ui.Setting("UpiPayeeName", Ui.Setting("CanteenName", "Canteen"));
        return "upi://pay?pa=" + HttpUtility.UrlEncode(upi) +
               "&pn=" + HttpUtility.UrlEncode(payee) +
               "&am=" + amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
               "&cu=INR&tn=" + HttpUtility.UrlEncode("Canteen order " + token);
    }
}

public static class Payments
{
    public static IPaymentGateway Gateway = new ManualUpiGateway();
}
