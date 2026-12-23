<%@ Application Language="C#" %>
<script runat="server">
    // Adds new DB columns (for older databases) and creates the default admin account when the database is ready.
    // Default admin: admin@canteen.com / Admin@123 - the password must be changed at the first login.
    // If the database does not exist yet, nothing breaks: it is retried automatically when the Login page is opened.
    void Application_Start(object sender, EventArgs e)
    {
        Bootstrap.EnsureReady();
    }

    // Logs every unhandled error to App_Data\errors.log. Users see Error.aspx (see customErrors in Web.config).
    void Application_Error(object sender, EventArgs e)
    {
        Exception ex = Server.GetLastError();
        if (ex == null) return;

        // An old/foreign page state (for example the session expired while a form was open) -> back to login.
        for (Exception x = ex; x != null; x = x.InnerException)
        {
            if (x is System.Web.UI.ViewStateException)
            {
                Server.ClearError();
                Response.Redirect("~/Login.aspx?expired=1", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
        }

        System.Web.HttpException he = ex as System.Web.HttpException;
        if (he != null && he.GetHttpCode() == 404) return;   // not worth logging
        Log.Write(ex);
    }
</script>
