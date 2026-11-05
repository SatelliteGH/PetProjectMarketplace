using System.Diagnostics.Metrics;
using PetProject.API.Observability;

namespace PetProject.API.Features.Carts.Observability;

public static class CartMetrics
{
    public static readonly Dictionary<string, Histogram<double>> DurationMetrics = new()
    {
        [Create.ActivityName] = Create.CreationDuration,
    };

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
}