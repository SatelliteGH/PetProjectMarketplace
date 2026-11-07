using System.Diagnostics.Metrics;
using PetProject.API.Observability;

namespace PetProject.API.Features.Carts.Observability;

public static class CartMetrics
{
    public static readonly Dictionary<string, Histogram<double>> DurationMetrics = new()
    {
        [Create.ActivityName] = Create.CreationDuration,
        [AddItem.ActivityName] = AddItem.Duration,
        [RemoveItem.ActivityName] = RemoveItem.Duration,
        [UpdateItem.ActivityName] = UpdateItem.Duration,
        [Clear.ActivityName] = Clear.Duration,
    };

    public static readonly Counter<long> ItemsAdded =
        Telemetry.Meter.CreateCounter<long>("petproject.carts.items.added",
                                            unit: "{item}",
                                            description: "Number of cart item units added to carts.");

    public static readonly Counter<long> ItemsRemoved =
        Telemetry.Meter.CreateCounter<long>("petproject.carts.items.removed",
                                            unit: "{item}",
                                            description: "Number of cart item units removed from carts.");

    public static readonly Counter<long> ItemsUpdated =
        Telemetry.Meter.CreateCounter<long>("petproject.carts.items.updated",
                                            unit: "{item}",
                                            description: "Number of updated cart item positions.");

    public static readonly Counter<long> ItemsCleared =
        Telemetry.Meter.CreateCounter<long>("petproject.carts.items.cleared",
                                            unit: "{item}",
                                            description: "Number of cart item positions removed by clearing carts.");

    public static readonly Counter<long> OperationsFailed =
        Telemetry.Meter.CreateCounter<long>("petproject.carts.operations.failed",
                                            unit: "{operation}",
                                            description: "Number of failed cart operations.");

    public static readonly Histogram<long> ItemsCount =
        Telemetry.Meter.CreateHistogram<long>("petproject.carts.items.count",
                                              unit: "{item}",
                                              description: "Number of item positions in a cart.");

    public static readonly Histogram<double> TotalValue =
        Telemetry.Meter.CreateHistogram<double>("petproject.carts.total.value",
                                                description: "Total price of items in a cart.");


    public static void RecordOperationFailed(string reason)
    {
        OperationsFailed.Add(1, new KeyValuePair<string, object?>(Tags.Reason, reason));
    }


    public static void RecordCartStats(long itemsCount, decimal totalValue)
    {
        ItemsCount.Record(itemsCount);
        TotalValue.Record((double)totalValue);
    }


    public static class Tags
    {
        public const string Reason = "reason";
    }


    public static class FailureReasons
    {
        public const string ProductNotFound = "product_not_found";
        public const string InsufficientStock = "insufficient_stock";
        public const string CartNotFound = "cart_not_found";
        public const string CartItemNotFound = "cart_item_not_found";
        public const string CartItemAlreadyExists = "cart_item_already_exists";
        public const string Forbidden = "forbidden";
    }


    public static class Create
    {
        public const string ActivityName = "Cart.Create";

        public static readonly Counter<long> Created =
            Telemetry.Meter.CreateCounter<long>("petproject.carts.created",
                                                unit: "{cart}",
                                                description: "Number of successfully created carts.");

        public static readonly Histogram<double> CreationDuration =
            Telemetry.Meter.CreateHistogram<double>("petproject.carts.creation.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful cart creation.");
    }


    public static class AddItem
    {
        public const string ActivityName = "Cart.AddItem";

        public static readonly Histogram<double> Duration =
            Telemetry.Meter.CreateHistogram<double>("petproject.carts.item.add.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful cart item addition.");
    }


    public static class RemoveItem
    {
        public const string ActivityName = "Cart.RemoveItem";

        public static readonly Histogram<double> Duration =
            Telemetry.Meter.CreateHistogram<double>("petproject.carts.item.remove.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful cart item removal.");
    }


    public static class UpdateItem
    {
        public const string ActivityName = "Cart.UpdateItem";

        public static readonly Histogram<double> Duration =
            Telemetry.Meter.CreateHistogram<double>("petproject.carts.item.update.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful cart item update.");
    }


    public static class Clear
    {
        public const string ActivityName = "Cart.Clear";

        public static readonly Histogram<double> Duration =
            Telemetry.Meter.CreateHistogram<double>("petproject.carts.clear.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful cart clearing.");
    }
}
