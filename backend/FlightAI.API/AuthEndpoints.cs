using System.ComponentModel.DataAnnotations;
using FlightAI.Entities;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FlightAI.API;

public sealed record RegisterRequest(string? FirstName, string? LastName, string? Phone, string? Email, string? Password, bool IsAdult);
public sealed record LoginRequest(string? Email, string? Password);
public sealed record ForgotPasswordRequest(string? Email);
public sealed record ResetPasswordRequest(string? Email, string? Token, string? NewPassword);
public sealed record UpdateProfileRequest(string? FirstName, string? LastName, string? Phone);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth");
        if (app.Environment.IsDevelopment())
        {
            group.MapPost("/forgot-password", async (ForgotPasswordRequest request, HttpContext context,
                IAntiforgery antiforgery, UserManager<ApplicationUser> users) =>
            {
                if (!System.Net.IPAddress.IsLoopback(context.Connection.RemoteIpAddress ?? System.Net.IPAddress.None)) return Results.NotFound();
                context.Response.Headers.CacheControl = "no-store";
                if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
                if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 256 || !new EmailAddressAttribute().IsValid(request.Email.Trim()))
                    return Results.BadRequest(new { error = "Geçerli bir e-posta adresi girin." });
                var user = await users.FindByEmailAsync(request.Email.Trim());
                if (user is not null)
                {
                    var token = await users.GeneratePasswordResetTokenAsync(user);
                    var link = $"http://localhost:5173/#reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";
                    Console.WriteLine($"Yerel parola sıfırlama bağlantısı (1 saat geçerli): {link}");
                }
                return Results.Ok(new { message = "Hesap mevcutsa sıfırlama bağlantısı hazırlanmıştır. Yerel geliştirmede API terminalini kontrol edin." });
            }).WithSummary("Yerel test için parola sıfırlama bağlantısı oluşturur");

            group.MapPost("/reset-password", async (ResetPasswordRequest request, HttpContext context,
                IAntiforgery antiforgery, UserManager<ApplicationUser> users) =>
            {
                if (!System.Net.IPAddress.IsLoopback(context.Connection.RemoteIpAddress ?? System.Net.IPAddress.None)) return Results.NotFound();
                context.Response.Headers.CacheControl = "no-store";
                if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
                if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 256 || string.IsNullOrWhiteSpace(request.Token) || request.Token.Length > 4096 || string.IsNullOrEmpty(request.NewPassword))
                    return Results.BadRequest(new { error = "Bağlantı veya parola geçersiz." });
                var user = await users.FindByEmailAsync(request.Email.Trim());
                if (user is null) return Results.BadRequest(new { error = "Bağlantı geçersiz veya süresi dolmuş." });
                var result = await users.ResetPasswordAsync(user, request.Token, request.NewPassword);
                if (!result.Succeeded)
                {
                    if (result.Errors.Any(e => e.Code == "InvalidToken"))
                        return Results.BadRequest(new { error = "Bağlantı geçersiz veya süresi dolmuş." });
                    return Results.BadRequest(new { error = "Parola en az 8 karakter, bir büyük harf, bir küçük harf ve bir rakam içermelidir." });
                }
                return Results.Ok(new { message = "Parolan değiştirildi. Yeni parolanla giriş yapabilirsin." });
            }).WithSummary("Yerel test bağlantısıyla parolayı sıfırlar");
        }
        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken });
        });
        group.MapPost("/register", async (RegisterRequest request, [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken, HttpContext context, IAntiforgery antiforgery, UserManager<ApplicationUser> users) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            var errors = new Dictionary<string, string[]>();
            var first = request.FirstName?.Trim(); var last = request.LastName?.Trim();
            var phone = request.Phone?.Trim(); var email = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(first) || first.Length > 100) errors["firstName"] = ["Ad zorunludur ve en fazla 100 karakter olabilir."];
            if (string.IsNullOrWhiteSpace(last) || last.Length > 100) errors["lastName"] = ["Soyad zorunludur ve en fazla 100 karakter olabilir."];
            if (string.IsNullOrWhiteSpace(phone) || phone.Length > 30 || !new PhoneAttribute().IsValid(phone)) errors["phone"] = ["Geçerli bir telefon numarası zorunludur."];
            if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || !new EmailAddressAttribute().IsValid(email)) errors["email"] = ["Geçerli bir e-posta zorunludur."];
            if (string.IsNullOrEmpty(request.Password)) errors["password"] = ["Parola zorunludur."];
            if (!request.IsAdult) errors["isAdult"] = ["Kayıt olmak için 18 yaşında veya daha büyük olduğunu beyan etmelisin."];
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            var user = new ApplicationUser { FirstName = first!, LastName = last!, PhoneNumber = phone, Email = email, UserName = email };
            var result = await users.CreateAsync(user, request.Password!);
            if (!result.Succeeded) return Results.ValidationProblem(result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));
            return Results.Created("/api/auth/me", new { user.Id, user.FirstName, user.LastName, user.Email, phone = user.PhoneNumber });
        });
        group.MapPost("/login", async (LoginRequest request, [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken, HttpContext context, IAntiforgery antiforgery, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password)) return Results.BadRequest(new { error = "E-posta ve parola zorunludur." });
            var user = await users.FindByEmailAsync(request.Email.Trim());
            if (user is null) return Results.Unauthorized();
            var result = await signIn.PasswordSignInAsync(user, request.Password, false, lockoutOnFailure: true);
            return result.Succeeded ? Results.Ok(new { message = "Giriş başarılı." }) : Results.Unauthorized();
        });
        group.MapPost("/logout", async ([FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken, HttpContext context, IAntiforgery antiforgery, SignInManager<ApplicationUser> signIn) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            await signIn.SignOutAsync();
            return Results.Ok(new { message = "Çıkış yapıldı." });
        }).RequireAuthorization();
        group.MapGet("/me", async (HttpContext context, UserManager<ApplicationUser> users) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var user = await users.GetUserAsync(context.User);
            return user is null ? Results.Unauthorized() : Results.Ok(new { user.Id, user.FirstName, user.LastName, user.Email, phone = user.PhoneNumber });
        }).RequireAuthorization();
        group.MapPut("/me", async (UpdateProfileRequest request, [FromHeader(Name = "X-CSRF-TOKEN")] string? csrfToken,
            HttpContext context, IAntiforgery antiforgery, UserManager<ApplicationUser> users) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest(new { error = "Geçersiz güvenlik anahtarı." });
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            var first = request.FirstName?.Trim(); var last = request.LastName?.Trim(); var phone = request.Phone?.Trim();
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(first) || first.Length > 100) errors["firstName"] = ["Ad zorunludur ve en fazla 100 karakter olabilir."];
            if (string.IsNullOrWhiteSpace(last) || last.Length > 100) errors["lastName"] = ["Soyad zorunludur ve en fazla 100 karakter olabilir."];
            if (string.IsNullOrWhiteSpace(phone) || phone.Length > 30 || !new PhoneAttribute().IsValid(phone)) errors["phone"] = ["Geçerli bir telefon numarası zorunludur."];
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            user.FirstName = first!; user.LastName = last!;
            if (user.PhoneNumber != phone) { user.PhoneNumber = phone; user.PhoneNumberConfirmed = false; }
            var result = await users.UpdateAsync(user);
            if (!result.Succeeded) return Results.Conflict(new { error = "Bilgiler kaydedilemedi. Lütfen tekrar deneyin." });
            return Results.Ok(new { user.Id, user.FirstName, user.LastName, user.Email, phone = user.PhoneNumber });
        }).RequireAuthorization().WithSummary("Giriş yapan kullanıcının hesap bilgilerini günceller");
    }
}
