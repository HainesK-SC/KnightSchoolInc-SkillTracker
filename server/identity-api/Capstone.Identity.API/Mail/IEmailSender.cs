namespace Capstone.Identity.API.Mail
{
    public interface IEmailSender
    {
        public Task SendEmailAsync(string recipientEmail, string subject, string htmlBody, string textBody);
    }
}
