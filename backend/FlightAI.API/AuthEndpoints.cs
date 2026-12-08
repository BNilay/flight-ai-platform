using System.ComponentModel.DataAnnotations;
using FlightAI.Entities;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FlightAI.API;

public sealed record RegisterRequest(string? FirstName, string? LastName, string? Phone, string? Email, string? Password);
public sealed record LoginRequest(string? Email, string? Password);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth");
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
            var user = await users.GetUserAsync(context.User);
            return user is null ? Results.Unauthorized() : Results.Ok(new { user.Id, user.FirstName, user.LastName, user.Email, phone = user.PhoneNumber });
        }).RequireAuthorization();
    }
}
