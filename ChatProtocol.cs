using System.Text.Json.Serialization;

namespace YMH219.ChatApp;

internal sealed record ClientPacket(
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("userName")] string? UserName = null,
    [property: JsonPropertyName("text")] string? Text = null);

internal sealed record ChatMessage(
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("sender")] string Sender,
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("sentAt")] DateTimeOffset SentAt)
{
    public string DisplayText => $"{SentAt:HH:mm:ss}  {Sender}: {Text}";
}
