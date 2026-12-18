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
            if (context.Request.Path.StartsWithSegments("/mcp"))
            {
                var kullanici = await TokenSahibiniBul(context, db);
                if (kullanici == null)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.Headers.WWWAuthenticate = "Bearer";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        hata = "Geçerli bir Bearer token gerekli. Token eksik, hatalı veya süresi dolmuş."
                    });
                    return;
                }

                context.User = await signInManager.CreateUserPrincipalAsync(kullanici);
            }

            await next(context);
        }

        private static async Task<ApplicationUser?> TokenSahibiniBul(
            HttpContext context, ApplicationDbContext db)
        {
            var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
            if (authHeader?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) != true)
                return null;

            var hash  = Sha256Hex(authHeader["Bearer ".Length..].Trim());
            var simdi = DateTime.Now;

            var apiToken = await db.ApiTokenlar
                .Include(t => t.Kullanici)
                .FirstOrDefaultAsync(t =>
                    t.TokenHash == hash &&
                    (t.SonKullanmaTarihi == null || t.SonKullanmaTarihi > simdi));

            return apiToken?.Kullanici;
        }

        public static string Sha256Hex(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}
