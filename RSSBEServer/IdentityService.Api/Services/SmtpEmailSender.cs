namespace RainShineStore.IdentityService.Api.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
        {
            //var message = new MimeMessage();
            //message.From.Add(MailboxAddress.Parse(config["Email:From"] ?? "noreply@rsmitscloud.it"));
            //message.To.Add(MailboxAddress.Parse(to));
            //message.Subject = subject;
            //message.Body = new TextPart("html") { Text = htmlBody };

            //try
            //{
            //    using var client = new SmtpClient();
            //    await client.ConnectAsync(
            //        config["Email:Host"] ?? "localhost",
            //        int.Parse(config["Email:Port"] ?? "25"),
            //        SecureSocketOptions.None, ct);
            //    await client.SendAsync(message, ct);
            //    await client.DisconnectAsync(true, ct);
            //}
            //catch (Exception ex)
            //{
            //    logger.LogError(ex, "Failed to send email to {To}", to);
            //}
            return Task.CompletedTask;
        }
    }
}
