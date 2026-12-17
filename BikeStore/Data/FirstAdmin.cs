using System.Text;
using BikeStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BikeStore.Data;

internal static class FirstAdmin
{
    internal static async Task ConfigureAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        if ((await users.GetUsersInRoleAsync("Admin")).Count != 0)
        {
            Console.WriteLine("Вече има администратор. Влез със съществуващия профил.");
            return;
        }

        const string email = "admin@bikestore.bg";
        if (await users.FindByEmailAsync(email) != null || await users.FindByNameAsync(email) != null)
        {
            Console.WriteLine("Този имейл вече е зает. Правата на съществуващия профил не са променени.");
            return;
        }
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            Console.WriteLine("За настройка стартирай профила Admin в интерактивна конзола.");
            return;
        }

        Console.WriteLine($"Първи администратор за база {db.Database.GetDbConnection().Database} — {email}");
        Console.WriteLine("Избери нова парола с поне 8 знака, главна и малка латинска буква, цифра и специален знак.");
        Console.WriteLine("Въвеждането е скрито. За отказ натисни Esc.");
        while (true)
        {
            var password = ReadPassword("Нова парола: ");
            if (password == null) return;
            if (password.Length < 8 || !password.Any(char.IsAsciiLetterLower) ||
                !password.Any(char.IsAsciiLetterUpper) || !password.Any(char.IsAsciiDigit) ||
                password.All(char.IsLetterOrDigit))
            {
                Console.WriteLine("Паролата не отговаря на условията. Опитай отново.");
                continue;
            }
            var confirmation = ReadPassword("Повтори паролата: ");
            if (confirmation == null) return;
            if (password != confirmation)
            {
                Console.WriteLine("Паролите не съвпадат.");
                continue;
            }

            await using var tx = await db.Database.BeginTransactionAsync();
            var account = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await users.CreateAsync(account, password);
            if (result.Succeeded) result = await users.AddToRoleAsync(account, "Admin");
            if (!result.Succeeded)
            {
                Console.WriteLine("Администраторът не е създаден. Провери имейла и изискванията за парола.");
                return;
            }
            await tx.CommitAsync();
            Console.WriteLine($"Администраторът е създаден. Влез с {email} и избраната парола.");
            return;
        }
    }

    private static string? ReadPassword(string prompt)
    {
        Console.Write(prompt);
        var value = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key is ConsoleKey.Enter or ConsoleKey.Escape)
            {
                Console.WriteLine();
                return key.Key == ConsoleKey.Escape ? null : value.ToString();
            }
            if (key.Key == ConsoleKey.Backspace && value.Length > 0) value.Length--;
            else if (!char.IsControl(key.KeyChar) && value.Length < 256) value.Append(key.KeyChar);
        }
    }
}
