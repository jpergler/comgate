using System.Net;

namespace Jiper.Comgate;

/// <summary>
/// Thrown when ComGate answers with a non-zero result code or a non-success HTTP status,
/// or when its response can't be read.
/// </summary>
/// <remarks>The message never contains the merchant's secret.</remarks>
public sealed class ComgateException : Exception
{
    /// <summary>Creates an exception with a message.</summary>
    /// <param name="message">The message.</param>
    public ComgateException(string message)
        : base(message)
    {
    }

    /// <summary>Creates an exception with a message and the exception that caused it.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public ComgateException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// The result code exactly as ComGate returned it, or <see langword="null"/> when the response had none.
    /// </summary>
    public int? RawCode { get; init; }

    /// <summary>
    /// The result code as a documented value, <see cref="ComgateErrorCode.Unknown"/> for an undocumented one,
    /// or <see langword="null"/> when the response had no code.
    /// </summary>
    public ComgateErrorCode? Code => RawCode is { } raw
        ? Enum.IsDefined((ComgateErrorCode)raw) ? (ComgateErrorCode)raw : ComgateErrorCode.Unknown
        : null;

    /// <summary>
    /// ComGate's message describing the error (the API's <c>message</c>), if the response had one.
    /// </summary>
    public string? ComgateMessage { get; init; }

    /// <summary>
    /// The HTTP status of the response, or <see langword="null"/> when no response was received.
    /// </summary>
    public HttpStatusCode? StatusCode { get; init; }
}