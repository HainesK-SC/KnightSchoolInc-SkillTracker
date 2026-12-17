namespace Capstone.Identity.API.Mail
{
    public class EmailTemplates
    {
        public EmailContent ConfirmEmailTemplate(string firstName, string confirmationLink)
        {
            var firstNameHtml = System.Net.WebUtility.HtmlEncode(firstName);

            var subject = "Confirm Email Address";
            var htmlBody = $"<p>Greetings, {firstNameHtml}!</p>" +
                "<p>Thank you for registering for an account. We are excited to have you embark on this journey with us. " +
                "But first, please confirm your email address using the link below!</p>" +
                "<p>The link is valid for 15 minutes, but the email can be resent from the login page. " +
                $"If you did not request this, please ignore this email.</p><p>Sincerely,<br>Knight School Inc.</p> <p><a href={confirmationLink}>Confirm Email</a></p>";
            var textBody = $"Greetings, {firstName}!\n\nWe are excited to have you embark on this journey with us.\n\nBut first, please confirm your email address" + 
                $" using the link below! The link if valid for 15 minutes, but the email can be resent from the login page.\n\n" +
                $"If you did not request this, please ignore this email.\n\nSincerely,\nKnight School Inc.\n\n\n\n{confirmationLink}";

            var emailContent = SetAndReturnEmailContent(subject, htmlBody, textBody);

            return emailContent;
        }

        public EmailContent PasswordResetTemplate(string firstName, string passwordResetLink)
        {
            var firstNameHtml = System.Net.WebUtility.HtmlEncode(firstName);

            var subject = "Confirm Password Reset";
            var htmlBody = $"<p>Greetings, {firstNameHtml}!</p>" +
                "<p>A password reset request has been made for this account. The link below will be valid for 15 minutes. Please follow it to reset your password.</p>" +
                $"<p>If you did not request this, please ignore this email.</p><p>Sincerely,<br>Knight School Inc.</p><p><a href={passwordResetLink}>Reset Password</a></p>";
            var textBody = $"Greetings, {firstName}!\n\n" +
                $"A password reset request has been made. The link below will be valid for 15 minutes. Please follow it to reset your password.\n\n" +
                $"If you did not request this, please ignore this email.\n\nSincerely,\nKnight School Inc.\n\n\n\n{passwordResetLink}";

            var emailContent = SetAndReturnEmailContent(subject, htmlBody, textBody);

            return emailContent;
        }

        public EmailContent AccountActivationTemplate(string firstName, string activationLink)
        {
            var firstNameHtml = System.Net.WebUtility.HtmlEncode(firstName);

            var subject = "Activate Your Knightly Account";
            var htmlBody = $"<p>Greetings, {firstNameHtml}!</p>" +
                "<p>We love that you've participated in an event of ours, but did you know that you can track your progress by creating an account in our app?</p>" +
                "<p>Before you can login and track your knightly progress, you need to activate your account.</p>" +
                "<p>Please follow the link below to activate your account. " +
                "The link is good for 15 minutes, but it can be resent using Forgot Password - from the login page." +
                " Just be sure to use the same email address the activation email was sent to. Otherwise, you will lose your previously earned progress!</p>" +
                "<p>Sincerely,<br>Knight School Inc.</p>" +
                $"<p><a href={activationLink}>Activate Account</a></p>";
            var textBody = $"Greetings, {firstNameHtml}!\n\n" +
                "Before you can login and track your knightly progress, you need to activate your account.\n\n" +
                "Please follow the link below to activate your account. The link is good for 15 minutes and will need " +
                "to be resent with a subsequent registration attempt beyond that time period.\n\n" +
                "If you did not initiate this action, please ignore this email.\n\n" +
                "Sincerely,\nKnight School Inc.\n\n" +
                $"{activationLink}";

            var emailContent = SetAndReturnEmailContent(subject, htmlBody, textBody);

            return emailContent;
        }

        public EmailContent RegisterForAccountTemplate(string firstName, string registrationLink, string participantEmailAddress)
        {
            var firstNameHtml = System.Net.WebUtility.HtmlEncode(firstName);

            var subject = "Track Your Knightly Progress";
            var htmlBody = $"<p>Greetings, {firstNameHtml}!</p>" +
                $"<p>It appears you have recently registered for an event with Knight School Inc. using this email address: {participantEmailAddress}</p>" +
                "<p>Did you know you can track your skill progress from our application? Neat huh? Follow the link below to register for an account now!</p>" +
                "<p>Sincerely,<br>Knight School Inc.</p>" +
                $"<p><a href={registrationLink}>Register Now</a></p>";
            var textBody = $"Greetings, {firstName}!\n\nIt appears you have recently registered for an event with Knight School Inc usin this email address: {participantEmailAddress}" + 
                " Did you know you can track your skill progress from our application? Neat huh?\n\nFollow the link below to register for an account now!\n\n" +
                $"Sincerely,\nKnight School Inc.\n\n\n\n{registrationLink}";

            var emailContent = SetAndReturnEmailContent(subject, htmlBody, textBody);

            return emailContent;
        }

        // Helper methods
        public EmailContent SetAndReturnEmailContent(string subject, string htmlBody, string textBody)
        {
            var emailContent = new EmailContent();
            emailContent.Subject += subject;
            emailContent.HtmlBody += htmlBody;
            emailContent.TextBody += textBody;

            return emailContent;
        }
    }
}
