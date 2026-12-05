using System;
using System.Linq;
using System.Text;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Services.Interface;
using ExpenseTracker.Infrastructure.Data;
using ExpenseTracker.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace ExpenseTracker.Web
{
    /// <summary>
    /// One-off admin commands, run against the configured database:
    ///   seed                    create the first user + default workspace (only if there are no users)
    ///   set-password username   reset a user's password
    ///   hash-passwords          one-time: hash every password still stored as plain text (safe to re-run)
    /// Passwords come from configuration (Seed__AdminPassword / Password env vars) or a hidden prompt,
    /// never from a positional argument, so they don't end up in shell history.
    /// </summary>
    public static class CliCommands
    {
        public static bool TryRun(string[] args)
        {
            if (args.Length == 0) return false;

            switch (args[0])
            {
                case "seed":
                    Seed(args.Skip(1).ToArray());
                    return true;
                case "set-password":
                    if (args.Length < 2) throw new ArgumentException("Usage: set-password <username>");
                    SetPassword(args[1], args.Skip(2).ToArray());
                    return true;
                case "hash-passwords":
                    HashPasswords(args.Skip(1).ToArray());
                    return true;
                default:
                    return false;
            }
        }

        private static void Seed(string[] args)
        {
            using var host = Program.CreateHostBuilder(args).Build();
            using var scope = host.Services.CreateScope();
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (context.Set<User>().Any())
            {
                Log.Information("Database already has users, skipping seed");
                return;
            }

            var username = configuration["Seed:AdminUsername"] ?? "admin@gmail.com";
            var password = configuration["Seed:AdminPassword"] ?? ReadPassword($"Password for {username}: ");

            scope.ServiceProvider.GetRequiredService<ISeedingService>()
                .InitialSeed(context, username, password).GetAwaiter().GetResult();
            Log.Information("Seeded initial user {Username} and workspace", username);
        }

        private static void SetPassword(string username, string[] args)
        {
            using var host = Program.CreateHostBuilder(args).Build();
            using var scope = host.Services.CreateScope();
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

            var password = configuration["Password"] ?? ReadPassword($"New password for {username}: ");
            scope.ServiceProvider.GetRequiredService<IUserService>()
                .SetPassword(username, password).GetAwaiter().GetResult();
            Log.Information("Password updated for {Username}", username);
        }

        private static void HashPasswords(string[] args)
        {
            using var host = Program.CreateHostBuilder(args).Build();
            using var scope = host.Services.CreateScope();

            var converted = scope.ServiceProvider.GetRequiredService<IUserService>()
                .HashPlainTextPasswords().GetAwaiter().GetResult();
            Log.Information("Hashed {Count} plain-text password(s)", converted);
        }

        private static string ReadPassword(string prompt)
        {
            if (Console.IsInputRedirected) return Console.In.ReadLine() ?? string.Empty;

            Console.Write(prompt);
            var password = new StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter) break;
                if (key.Key == ConsoleKey.Backspace) { if (password.Length > 0) password.Length--; continue; }
                password.Append(key.KeyChar);
            }
            Console.WriteLine();
            return password.ToString();
        }
    }
}
