using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Auth;

public static class DemoPasswords
{
    public static async Task SeedAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("Учебные пароли задаются только в Development.");
        }

        var password = app.Configuration["DemoAuth:Password"];
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 256)
        {
            throw new InvalidOperationException("Задайте DemoAuth:Password длиной от 12 до 256 символов через user-secrets.");
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var users = await db.Users.Where(u => u.PasswordHash == null &&
            (u.Login == "petrova" || u.Login == "ivanov" || u.Login == "sabirov" || u.Login == "kuznetsova"))
            .ToListAsync();

        foreach (var user in users)
        {
            user.PasswordHash = hasher.HashPassword(user, password);
        }

        await db.SaveChangesAsync();
        Console.WriteLine($"Заполнены учебные хэши: {users.Count}.");
    }
}
