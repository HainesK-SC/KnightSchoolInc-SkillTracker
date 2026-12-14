using MailKit.Security;
using System.ComponentModel.DataAnnotations;

namespace Capstone.Identity.API.Mail
{
    public enum EmailProvider
    {
        Smtp,
        Ses
    }

    public class EmailOptions
    {
        public const string SectionName = "Email"; // name to refer to in config
        public EmailProvider Provider { get; set; } = EmailProvider.Smtp;

        public string? Host { get; init; } = string.Empty;

        [Range(1, 65535)]
        public int Port { get; init; }

        [Required]
        public SecureSocketOptions SecurityType { get; init; }

        [Required, EmailAddress]
        public string FromAddress { get; init; } = string.Empty;

        [Required]
        public string FromName { get; init; } = string.Empty;

        // Not required for mailpit - login for actual email provider for smpt
        public string? Username { get; init;  } = string.Empty;
        public string? Password { get; set; } = string.Empty;
    }
}
