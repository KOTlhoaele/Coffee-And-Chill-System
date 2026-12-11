namespace CoffeeNChill.Functions.Models;

/// <summary>
/// The statuses an order moves through at the CoffeeNChill counter.
///
/// Kept as constants in one place so the queue function, the table service
/// and the GET endpoints all use exactly the same spelling.
/// </summary>
public static class OrderStatus
{
    /// <summary>The order has been taken off the queue and saved.</summary>
    public const string Received = "Received";

    /// <summary>The barista is busy making the order.</summary>
    public const string Preparing = "Preparing";

    /// <summary>The order is waiting at the counter.</summary>
    public const string Ready = "Ready";

    /// <summary>The student has picked the order up.</summary>
    public const string Collected = "Collected";

    /// <summary>
    /// The lifecycle in the order it happens:
    /// Received -> Preparing -> Ready -> Collected.
    /// </summary>
    public static readonly IReadOnlyList<string> Lifecycle = new[] { Received, Preparing, Ready, Collected };
}
