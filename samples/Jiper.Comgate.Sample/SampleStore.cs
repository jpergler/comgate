using Jiper.Comgate.Models;

namespace Jiper.Comgate.Sample;

/// <summary>A Payment created in this run.</summary>
internal sealed record SamplePayment(string TransId, string RefId, Uri Redirect, DateTimeOffset CreatedAt);

/// <summary>The Payment status ComGate gave when asked.</summary>
internal sealed record CheckedStatus(PaymentStatus Status, DateTimeOffset CheckedAt);

/// <summary>A request to the Webhook and the answer to it.</summary>
internal sealed record ReceivedNotification(
    DateTimeOffset ReceivedAt, InspectedNotification Notification, int ResponseStatusCode, string? Error);

/// <summary>What happened in this run, in memory only.</summary>
internal sealed class SampleStore
{
    // The Webhook is public while the tunnel runs, so what it stores is limited.
    private const int MaxNotifications = 50;

    private readonly Lock _lock = new();
    private readonly List<SamplePayment> _payments = [];
    private readonly List<ReceivedNotification> _notifications = [];
    private readonly Dictionary<string, CheckedStatus> _statuses = [];

    public void Add(SamplePayment payment)
    {
        lock (_lock)
        {
            _payments.Insert(0, payment);
        }
    }

    public void Add(ReceivedNotification notification)
    {
        lock (_lock)
        {
            _notifications.Insert(0, notification);
            if (_notifications.Count > MaxNotifications)
            {
                _notifications.RemoveAt(MaxNotifications);
            }
        }
    }

    public void SetStatus(PaymentStatusResult result)
    {
        lock (_lock)
        {
            _statuses[result.TransId] = new CheckedStatus(result.Status, DateTimeOffset.Now);
        }
    }

    public IReadOnlyList<(SamplePayment Payment, CheckedStatus? Status)> GetPayments()
    {
        lock (_lock)
        {
            return [.. _payments.Select(payment => (payment, _statuses.GetValueOrDefault(payment.TransId)))];
        }
    }

    public IReadOnlyList<ReceivedNotification> GetNotifications()
    {
        lock (_lock)
        {
            return [.. _notifications];
        }
    }
}
