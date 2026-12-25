using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using S3Consumer.Models;
using System.Text.Json;
using System.Xml.Linq;

namespace S3Consumer.Services;

public class SqsConsumerService(
    IAmazonSQS sqs, FileProcessor processor, IConfiguration config,
    ILogger<SqsConsumerService> logger,EmailService emailService) : BackgroundService
{
    private const int VisibilitySeconds = 120;
    private readonly string _queueUrl = config["Sqs:QueueUrl"]
        ?? throw new InvalidOperationException("Sqs:QueueUrl is missing");

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var response = await sqs.ReceiveMessageAsync(new ReceiveMessageRequest
                {
                    QueueUrl = _queueUrl,
                    MaxNumberOfMessages = 1,
                    WaitTimeSeconds = 20,            // long polling
                    VisibilityTimeout = VisibilitySeconds
                }, ct);

                foreach (var message in response.Messages ?? [])
                    await HandleAsync(message, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Polling failed");
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }

    private async Task HandleAsync(Message message, CancellationToken ct)
    {
        using var heartbeatCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var heartbeat = ExtendVisibilityAsync(message.ReceiptHandle, heartbeatCts.Token);
        try
        {
            
            var evt = JsonSerializer.Deserialize<S3Event>(message.Body);
            if (evt is not { Source: "aws.s3", DetailType: "Object Created", Detail: not null })
                throw new InvalidDataException("Not an S3 Object Created event");

            await processor.ProcessAsync(evt.Detail, ct);

            // Delete only after the database commit succeeded.
            await sqs.DeleteMessageAsync(_queueUrl, message.ReceiptHandle, ct);
            await emailService.SendAsync("File processed", $"{evt.Detail.Object.Key} was processed successfully.", ct);
            logger.LogInformation("Processed {Key}", evt.Detail.Object.Key);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Not deleted: SQS redelivers it, then moves it to the DLQ.
            logger.LogError(ex, "Failed message {Id}", message.MessageId);
        }
        finally
        {
            heartbeatCts.Cancel();
            await heartbeat;
        }
    }

    // Keeps a large file from being redelivered while still in progress.
    private async Task ExtendVisibilityAsync(string receipt, CancellationToken ct)
    {
        try
        {
            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(VisibilitySeconds / 2), ct);
                await sqs.ChangeMessageVisibilityAsync(_queueUrl, receipt, VisibilitySeconds, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { logger.LogWarning(ex, "Could not extend visibility"); }
    }
}
