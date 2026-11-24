using System.Diagnostics.Metrics;
using PetProject.API.Observability;

namespace PetProject.API.Features.Orders.Observability;

public static class OrderMetrics
{
    public static readonly Dictionary<string, Histogram<double>> DurationMetrics = new()
    {
        [Create.ActivityName] = Create.CreationDuration,
        [ConfirmItem.ActivityName] = ConfirmItem.Duration,
        [CancelItem.ActivityName] = CancelItem.Duration,
    };

    public static readonly Counter<long> IdempotentReplays =
        Telemetry.Meter.CreateCounter<long>("petproject.orders.idempotent.replays",
                                            unit: "{request}",
                                            description: "Number of order creation requests answered with an already existing order.");

    public static readonly Counter<long> RacesRecovered =
        Telemetry.Meter.CreateCounter<long>("petproject.orders.races.recovered",
                                            unit: "{request}",
                                            description: "Number of concurrent order creations recovered after a unique index violation.");

    public static readonly Counter<long> ItemsConfirmed =
        Telemetry.Meter.CreateCounter<long>("petproject.orders.items.confirmed",
                                            unit: "{item}",
                                            description: "Number of order items confirmed by sellers.");

    public static readonly Counter<long> ItemsCancelled =
        Telemetry.Meter.CreateCounter<long>("petproject.orders.items.cancelled",
                                            unit: "{item}",
                                            description: "Number of order items cancelled by buyers or sellers.");

    public static readonly Counter<long> OperationsFailed =
        Telemetry.Meter.CreateCounter<long>("petproject.orders.operations.failed",
                                            unit: "{operation}",
                                            description: "Number of failed order operations.");

    public static readonly Histogram<long> ItemsCount =
        Telemetry.Meter.CreateHistogram<long>("petproject.orders.items.count",
                                              unit: "{item}",
                                              description: "Number of item positions in a created order.");

    public static readonly Histogram<double> TotalValue =
        Telemetry.Meter.CreateHistogram<double>("petproject.orders.total.value",
                                                description: "Total price of a created order.");


    public static void RecordOperationFailed(string reason)
    {
        OperationsFailed.Add(1, new KeyValuePair<string, object?>(Tags.Reason, reason));
    }


    public static void RecordOrderStats(long itemsCount, decimal totalValue)
    {
        ItemsCount.Record(itemsCount);
        TotalValue.Record((double)totalValue);
    }


    public static class Tags
    {
        public const string Reason = "reason";
        public const string PaymentWay = "payment_way";
        public const string Status = "status";
    }


    public static class FailureReasons
    {
        public const string CartNotFound = "cart_not_found";
        public const string CartItemNotFound = "cart_item_not_found";
        public const string ProductNotFound = "product_not_found";
        public const string InsufficientStock = "insufficient_stock";
        public const string CartModifiedConcurrently = "cart_modified_concurrently";
        public const string OrderNotFound = "order_not_found";
        public const string OrderItemNotFound = "order_item_not_found";
        public const string InvalidStatusTransition = "invalid_status_transition";
        public const string SellerProfileNotFound = "seller_profile_not_found";
        public const string NotificationFailed = "notification_failed";
    }


    public static class Create
    {
        public const string ActivityName = "Order.Create";

        public static readonly Counter<long> Created =
            Telemetry.Meter.CreateCounter<long>("petproject.orders.created",
                                                unit: "{order}",
                                                description: "Number of successfully created orders.");

        public static readonly Histogram<double> CreationDuration =
            Telemetry.Meter.CreateHistogram<double>("petproject.orders.creation.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful order creation.");
    }


    public static class ConfirmItem
    {
        public const string ActivityName = "Order.ConfirmItem";

        public static readonly Histogram<double> Duration =
            Telemetry.Meter.CreateHistogram<double>("petproject.orders.item.confirm.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful order item confirmation.");
    }


    public static class CancelItem
    {
        public const string ActivityName = "Order.CancelItem";

        public static readonly Histogram<double> Duration =
            Telemetry.Meter.CreateHistogram<double>("petproject.orders.item.cancel.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful order item cancellation.");
    }
}
