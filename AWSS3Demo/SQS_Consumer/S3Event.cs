using System.Text.Json.Serialization;

namespace S3Consumer.Models;

// Shape of the EventBridge "Object Created" event delivered to SQS.
public record S3Event(
    [property: JsonPropertyName("source")] string? Source,
    [property: JsonPropertyName("detail-type")] string? DetailType,
    [property: JsonPropertyName("detail")] S3Detail? Detail);

public record S3Detail(
    [property: JsonPropertyName("bucket")] S3Bucket Bucket,
    [property: JsonPropertyName("object")] S3Object Object);

public record S3Bucket([property: JsonPropertyName("name")] string Name);

public record S3Object(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("sequencer")] string Sequencer);
