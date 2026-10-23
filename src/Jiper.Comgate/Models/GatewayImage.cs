using System.Diagnostics.CodeAnalysis;

namespace Jiper.Comgate.Models;

/// <summary>
/// An image shown on the payment gateway, such as the logo or the background. It is sent as a base64 data URI,
/// e.g. <c>data:image/png;base64,iVBORw0KGgo…</c>.
/// </summary>
/// <remarks>
/// Two images are equal when their media types and contents are equal.
/// </remarks>
public sealed record GatewayImage
{
    private const string Base64Marker = ";base64,";

    /// <summary>
    /// Creates an image from its content.
    /// </summary>
    /// <param name="mediaType">The image's media type, e.g. <c>image/png</c> or <c>image/svg+xml</c>.</param>
    /// <param name="content">The image file's bytes.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="mediaType"/> is null, empty or white space, or contains a character that can't be part of a data URI's media type.
    /// </exception>
    public GatewayImage(string mediaType, ReadOnlyMemory<byte> content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        if (mediaType.AsSpan().IndexOfAny(";,") >= 0)
        {
            throw new ArgumentException($"The media type '{mediaType}' contains ';' or ','.", nameof(mediaType));
        }

        MediaType = mediaType;
        Content = content;
    }

    /// <summary>The image's media type, e.g. <c>image/png</c>.</summary>
    public string MediaType { get; }

    /// <summary>The image file's bytes.</summary>
    public ReadOnlyMemory<byte> Content { get; }

    /// <summary>
    /// Reads an image from a base64 data URI such as <c>data:image/png;base64,iVBORw0KGgo…</c>.
    /// </summary>
    /// <param name="dataUri">The data URI.</param>
    /// <returns>The image.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dataUri"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="dataUri"/> is not a base64 data URI with a media type.</exception>
    public static GatewayImage FromDataUri(string dataUri)
    {
        ArgumentNullException.ThrowIfNull(dataUri);
        return TryFromDataUri(dataUri, out GatewayImage? image)
            ? image
            : throw new FormatException("The value is not a base64 data URI with a media type.");
    }

    /// <summary>
    /// Formats the image as a base64 data URI, the way it is sent to ComGate.
    /// </summary>
    /// <returns>The data URI, e.g. <c>data:image/png;base64,iVBORw0KGgo…</c>.</returns>
    public string ToDataUri()
    {
        return $"data:{MediaType}{Base64Marker}{Convert.ToBase64String(Content.Span)}";
    }

    /// <inheritdoc/>
    public bool Equals(GatewayImage? other)
    {
        return other is not null
            && string.Equals(MediaType, other.MediaType, StringComparison.OrdinalIgnoreCase)
            && Content.Span.SequenceEqual(other.Content.Span);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        HashCode hash = new();
        hash.Add(MediaType, StringComparer.OrdinalIgnoreCase);
        hash.AddBytes(Content.Span);
        return hash.ToHashCode();
    }

    internal static bool TryFromDataUri(string dataUri, [NotNullWhen(true)] out GatewayImage? image)
    {
        image = null;
        if (!dataUri.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int marker = dataUri.IndexOf(Base64Marker, StringComparison.OrdinalIgnoreCase);
        if (marker <= "data:".Length)
        {
            return false;
        }

        string mediaType = dataUri["data:".Length..marker];
        if (string.IsNullOrWhiteSpace(mediaType) || mediaType.AsSpan().IndexOfAny(";,") >= 0)
        {
            return false;
        }

        byte[] content;
        try
        {
            content = Convert.FromBase64String(dataUri[(marker + Base64Marker.Length)..]);
        }
        catch (FormatException)
        {
            return false;
        }

        image = new GatewayImage(mediaType, content);
        return true;
    }

    private bool PrintMembers(System.Text.StringBuilder builder)
    {
        builder.Append("MediaType = ").Append(MediaType).Append(", Content = ").Append(Content.Length).Append(" bytes");
        return true;
    }
}
