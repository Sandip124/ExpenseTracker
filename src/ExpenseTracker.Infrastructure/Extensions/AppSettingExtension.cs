using System;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace ExpenseTracker.Infrastructure.Extensions
{
    
    public static class AppSettingExtension
    {
        private const string AppSettingSection = "AppSettings";
        private const string Secret = "Secret";
        private const int MinSecretBytes = 32;

        
        public static string GetConnection(this IConfiguration configuration,string key = "Default")
        {
            var connection = configuration.GetConnectionString(key);
            if (string.IsNullOrWhiteSpace(connection))
                throw new InvalidOperationException(
                    $"Connection string '{key}' is not configured. Set the ConnectionStrings__{key} environment variable.");
            return connection;
        }
        public static IConfigurationSection GetAppSettingSection(this IConfiguration configuration)
        {
            return configuration.GetSection(AppSettingSection);
        }

        public static string GetSecret(this IConfiguration configuration)
        {
            var secret = configuration.GetAppSettingSection().GetValue<string>(Secret);
            if (string.IsNullOrWhiteSpace(secret))
                throw new InvalidOperationException("AppSettings:Secret is not configured. Set the AppSettings__Secret environment variable.");
            // HMAC-SHA256 signing requires a key of at least 256 bits.
            if (Encoding.UTF8.GetByteCount(secret) < MinSecretBytes)
                throw new InvalidOperationException($"AppSettings:Secret must be at least {MinSecretBytes} bytes long.");
            return secret;
        }
    }
}