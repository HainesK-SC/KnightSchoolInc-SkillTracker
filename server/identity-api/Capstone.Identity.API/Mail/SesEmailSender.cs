using Amazon.SimpleEmailV2;
using Microsoft.Extensions.Options;
using MimeKit;
using Amazon.SimpleEmailV2;
using Microsoft.Extensions.Options;
using MimeKit;
using SesModel = Amazon.SimpleEmailV2.Model;

namespace Capstone.Identity.API.Mail
{
    public class SesEmailSender : IEmailSender
    {
        private readonly IAmazonSimpleEmailServiceV2 _ses;
        private readonly EmailOptions _options;

        public SesEmailSender(IAmazonSimpleEmailServiceV2 ses, IOptions<EmailOptions> options)
        {
            _ses = ses;
            _options = options.Value;
        }

        public async Task SendEmailAsync(string recipientEmail, string subject, string htmlBody, string textBody)
        {
            // MimeKit formats "Name <address>" correctly, quoting or encoding the name if needed
            var from = new MailboxAddress(_options.FromName, _options.FromAddress).ToString();

            var request = new SesModel.SendEmailRequest
            {
                FromEmailAddress = from,
                Destination = new SesModel.Destination
                {
                    ToAddresses = new List<string> { recipientEmail }
                },
                Content = new SesModel.EmailContent
                {
                    Simple = new SesModel.Message
                    {
                        Subject = new SesModel.Content { Data = subject, Charset = "UTF-8" },
                        Body = new SesModel.Body
                        {
                            Html = new SesModel.Content { Data = htmlBody, Charset = "UTF-8" },
                            Text = new SesModel.Content { Data = textBody, Charset = "UTF-8" }
                        }
                    }
                }
            };

            await _ses.SendEmailAsync(request);
        }
    }
}
