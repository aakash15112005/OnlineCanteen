<%@ Page Language="C#" %>
<script runat="server">
    protected void Page_Load(object sender, EventArgs e)
    {
        Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
    }
</script>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Orbit Tech Canteen - Error</title>
    <style>
        body { font-family: Segoe UI, Arial, sans-serif; background: #FFFDF3; color: #263326; margin: 0; display: flex; min-height: 100vh; align-items: center; justify-content: center; }
        .box { background: #fff; padding: 40px 48px; border-radius: 28px; box-shadow: 0 6px 30px rgba(0,0,0,.08); text-align: center; max-width: 440px; }
        h1 { margin: 0 0 8px; font-size: 1.5rem; }
        p { color: #666; }
        a { display: inline-block; margin-top: 12px; padding: 10px 22px; background: #A3D977; color: #263326; font-weight: 700; border-radius: 99px; text-decoration: none; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div class="box">
            <div style="font-size:3rem">&#127869;</div>
            <h1><%= Request.QueryString["c"] == "404" ? "Page not found" : "Something went wrong" %></h1>
            <p><%= Request.QueryString["c"] == "404" ? "The page you are looking for does not exist." : "Sorry, an unexpected error occurred. The problem has been recorded. Please try again." %></p>
            <a href="Default.aspx">Go to home page</a>
        </div>
    </form>
</body>
</html>
