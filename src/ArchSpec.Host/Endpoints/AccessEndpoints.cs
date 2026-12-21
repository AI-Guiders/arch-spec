using System.Net;
using System.Text;
using ArchSpec.Host.Configuration;
using ArchSpec.Host.Security;
using Microsoft.AspNetCore.Mvc;

namespace ArchSpec.Host.Endpoints;

internal static class AccessEndpoints
{
    public static void MapAccessEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Json(new
        {
            status = "ok",
            service = "archspec-host",
        }));

        app.MapGet("/access", (HttpContext ctx, [FromQuery] string? returnUrl, [FromQuery] string? error) =>
        {
            var safeReturn = SanitizeReturnUrl(returnUrl);
            return Results.Content(BuildLoginHtml(safeReturn, error), "text/html; charset=utf-8");
        });

        app.MapPost("/access", (
            HttpContext ctx,
            ArchSpecAccessValidator validator,
            [FromForm] string? api_key,
            [FromForm] string? returnUrl) =>
        {
            if (!validator.IsRequired)
            {
                ctx.Response.Redirect(SanitizeReturnUrl(returnUrl));
                return;
            }

            if (!validator.Validate(api_key))
            {
                var err = Uri.EscapeDataString("Неверный ключ доступа.");
                var ret = Uri.EscapeDataString(SanitizeReturnUrl(returnUrl));
                ctx.Response.Redirect($"/access?error={err}&returnUrl={ret}");
                return;
            }

            ctx.Response.Cookies.Append(
                ArchSpecAccessOptions.CookieName,
                api_key!,
                new CookieOptions
                {
                    HttpOnly = true,
                    // Secure only when request is HTTPS — Production over HTTP (пилот :5295) must keep cookie.
                    Secure = ctx.Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    MaxAge = TimeSpan.FromDays(30),
                    Path = "/",
                    IsEssential = true,
                });

            ctx.Response.Redirect(SanitizeReturnUrl(returnUrl));
        }).DisableAntiforgery();
    }

    private static string SanitizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/";
        }

        if (!returnUrl.StartsWith('/') || returnUrl.StartsWith("//", StringComparison.Ordinal))
        {
            return "/";
        }

        return returnUrl;
    }

    private static readonly Lazy<string> AccessTemplate = new(() =>
    {
        using var stream = typeof(AccessEndpoints).Assembly
            .GetManifestResourceStream("ArchSpec.Host.Resources.access.html")
            ?? throw new InvalidOperationException("Embedded resource 'ArchSpec.Host.Resources.access.html' not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    });

    private static string BuildLoginHtml(string returnUrl, string? error)
    {
        var encodedReturn = WebUtility.HtmlEncode(returnUrl);
        var errorBlock = string.IsNullOrWhiteSpace(error)
            ? string.Empty
            : $"<p class=\"error\" role=\"alert\">{WebUtility.HtmlEncode(error)}</p>";

        return AccessTemplate.Value
            .Replace("{{ERROR_BLOCK}}", errorBlock, StringComparison.Ordinal)
            .Replace("{{RETURN_URL}}", encodedReturn, StringComparison.Ordinal);
    }
}
