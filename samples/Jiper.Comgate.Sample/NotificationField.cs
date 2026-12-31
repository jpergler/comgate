namespace Jiper.Comgate.Sample;

/// <summary>One field of a Notification.</summary>
/// <param name="Name">The name exactly as ComGate sent it.</param>
/// <param name="Type">The JSON type; always <c>string</c> in a form.</param>
/// <param name="Value">The value, masked unless it is known to be harmless.</param>
/// <param name="IsRead">
/// Whether the library reads the field, or <see langword="null"/> when it can't read the Notification at all.
/// An empty optional field counts as not read.
/// </param>
public sealed record NotificationField(string Name, string Type, string Value, bool? IsRead);
