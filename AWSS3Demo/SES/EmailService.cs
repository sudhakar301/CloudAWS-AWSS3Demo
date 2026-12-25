using Amazon.SimpleEmailV2;
using Amazon.SimpleEmailV2.Model;

namespace S3Consumer.Services;

public class EmailService(
    IAmazonSimpleEmailServiceV2 ses, IConfiguration config, ILogger<EmailService> logger)
{
    public async Task SendAsync(string subject, string body, CancellationToken ct)
    {
        try
        {
            var response = await ses.SendEmailAsync(new SendEmailRequest
            {
                FromEmailAddress = config["Ses:From"],
                Destination = new Destination { ToAddresses = [config["Ses:To"]!] },
                Content = new EmailContent
                {
                    Simple = new Message
                    {
                        Subject = new Content { Data = subject },
                        Body = new Body { Text = new Content { Data = body } }
                    }
                }
            }, ct);
            logger.LogInformation("Email sent: {Id}", response.MessageId);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // An email problem must not cause the file to be processed again.
            logger.LogError(ex, "Could not send email: {Subject}", subject);
        }
    }
}
