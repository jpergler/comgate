namespace Jiper.Comgate.Models;

/// <summary>
/// A file downloaded from ComGate, such as a Transfer statement or a daily archive.
/// </summary>
/// <param name="FileName">The file name, without any directory, e.g. <c>vypis-2026-10-21.csv</c>.</param>
/// <param name="Content">The file content exactly as ComGate created it.</param>
public sealed record ComgateFile(string FileName, byte[] Content);