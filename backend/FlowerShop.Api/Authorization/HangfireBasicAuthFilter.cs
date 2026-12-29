using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Hangfire.Dashboard;

namespace FlowerShop.Api.Authorization;

public sealed class HangfireBasicAuthFilter(
    IConfiguration configuration,
    IWebHostEnvironment environment) : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        var username = configuration["Hangfire:Dashboard:Username"];
        var password = configuration["Hangfire:Dashboard:Password"];

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return environment.IsDevelopment() &&
                   httpContext.User.Identity?.IsAuthenticated == true &&
                   httpContext.User.IsInRole("Admin");
        }

        var header = httpContext.Request.Headers.Authorization.ToString();
        if (!AuthenticationHeaderValue.TryParse(header, out var authHeader) ||
            !string.Equals(authHeader.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authHeader.Parameter))
        {
            Challenge(httpContext);
            return false;
        }

        byte[] credentialBytes;
        try
        {
            credentialBytes = Convert.FromBase64String(authHeader.Parameter);
        }
        catch (FormatException)
        {
            Challenge(httpContext);
            return false;
        }

        var credentials = Encoding.UTF8.GetString(credentialBytes).Split(':', 2);
        if (credentials.Length == 2 &&
            string.Equals(credentials[0], username, StringComparison.Ordinal) &&
            string.Equals(credentials[1], password, StringComparison.Ordinal))
        {
            var identity = new ClaimsIdentity("HangfireBasic");
            identity.AddClaim(new Claim(ClaimTypes.Name, username));
            httpContext.User = new ClaimsPrincipal(identity);
            return true;
        }

        Challenge(httpContext);
        return false;
    }

    private static void Challenge(HttpContext httpContext)
    {
        httpContext.Response.Headers.WWWAuthenticate = "Basic realm=\"Hangfire Dashboard\"";
        httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }
}
