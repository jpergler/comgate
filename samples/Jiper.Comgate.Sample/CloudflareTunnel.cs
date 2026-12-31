using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Jiper.Comgate.Sample;

internal enum TunnelState
{
    Stopped,
    Starting,
    Running,
    Failed,
}

/// <summary>
/// Runs <c>cloudflared</c> with a quick tunnel to this app: a temporary public HTTPS address, new on every start,
/// without a Cloudflare account. It ends with the app.
/// </summary>
internal sealed partial class CloudflareTunnel(LocalAddress local) : IHostedService, IDisposable
{
    private readonly Lock _lock = new();
    private Process? _process;

    public TunnelState State { get; private set; }

    /// <summary>The public address, without a trailing slash, while the tunnel runs.</summary>
    public string? PublicUrl { get; private set; }

    /// <summary>Why the tunnel failed or, before it connects, the last problem <c>cloudflared</c> reported.</summary>
    public string? Error { get; private set; }

    public void Start()
    {
        lock (_lock)
        {
            if (_process is not null)
            {
                return;
            }

            ProcessStartInfo startInfo = new("cloudflared", ["tunnel", "--no-autoupdate", "--url", local.Url])
            {
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            Process process = new() { StartInfo = startInfo, EnableRaisingEvents = true };
            string? lastError = null;
            bool isConnected = false;
            process.OutputDataReceived += static (_, _) => { };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data is null)
                {
                    return;
                }

                if (e.Data.Contains(" ERR ", StringComparison.Ordinal) || e.Data.StartsWith("failed", StringComparison.Ordinal))
                {
                    lock (_lock)
                    {
                        lastError = e.Data;
                        if (_process == process && !isConnected)
                        {
                            Error = lastError;
                        }
                    }
                }
                else if (e.Data.Contains("Registered tunnel connection", StringComparison.Ordinal))
                {
                    lock (_lock)
                    {
                        isConnected = true;
                        if (_process == process)
                        {
                            Error = null;
                        }
                    }
                }
                else if (QuickTunnelUrl().Match(e.Data) is { Success: true } match)
                {
                    lock (_lock)
                    {
                        if (_process == process)
                        {
                            PublicUrl = match.Value;
                            State = TunnelState.Running;
                        }
                    }
                }
            };
            process.Exited += (_, _) =>
            {
                process.WaitForExit(); // Reads the rest of the output, so lastError is complete.
                lock (_lock)
                {
                    if (_process == process)
                    {
                        Reset(TunnelState.Failed, lastError ?? $"cloudflared ended with code {process.ExitCode}.");
                    }
                }
            };

            Error = null;
            try
            {
                process.Start();
            }
            catch (Win32Exception)
            {
                process.Dispose();
                Reset(TunnelState.Failed, "cloudflared was not found. Install it (macOS: brew install cloudflared) and try again.");
                return;
            }

            _process = process;
            State = TunnelState.Starting;
            process.BeginErrorReadLine();
            process.BeginOutputReadLine();
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            Process? process = _process;
            Reset(TunnelState.Stopped, error: null);
            if (process is { HasExited: false })
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    public void Dispose()
    {
        Stop();
    }

    Task IHostedService.StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    Task IHostedService.StopAsync(CancellationToken cancellationToken)
    {
        Stop();
        return Task.CompletedTask;
    }

    private void Reset(TunnelState state, string? error)
    {
        _process = null;
        PublicUrl = null;
        State = state;
        Error = error;
    }

    // api.trycloudflare.com is the service cloudflared asks for a tunnel; it shows up in its error messages.
    [GeneratedRegex(@"https://(?!api\.)[a-z0-9-]+\.trycloudflare\.com")]
    private static partial Regex QuickTunnelUrl();
}
