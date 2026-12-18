using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Middleware
{
    public class McpBearerAuthMiddleware(RequestDelegate next)
    {
        public async Task InvokeAsync(
            HttpContext context,
            ApplicationDbContext db,
            SignInManager<ApplicationUser> signInManager)
        {
            if (!context.User.Identity?.IsAuthenticated == true
                && context.Request.Path.StartsWithSegments("/mcp"))
            {
                var authHeader = context.Request.Headers.Authorization
                    .FirstOrDefault();

                if (authHeader?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true)
                {
                    var rawToken = authHeader["Bearer ".Length..].Trim();
                    var hash     = Sha256Hex(rawToken);

                    var apiToken = await db.ApiTokenlar
                        .Include(t => t.Kullanici)
                        .FirstOrDefaultAsync(t => t.TokenHash == hash);

                    if (apiToken?.Kullanici != null)
                    {
                        var principal = await signInManager
                            .CreateUserPrincipalAsync(apiToken.Kullanici);
                        context.User = principal;
                    }
                }
            }

            await next(context);
        }

        public static string Sha256Hex(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}
