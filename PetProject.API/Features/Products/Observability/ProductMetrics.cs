using System.Diagnostics.Metrics;
using PetProject.API.Observability;

namespace PetProject.API.Features.Products.Observability;

public static class ProductMetrics
{
    public static readonly Dictionary<string, Histogram<double>> DurationMetrics = new()
    {
        [Create.ActivityName] = Create.CreationDuration,
    };

    public static class Create
    {
        public const string ActivityName = "Products.Create";

        public static readonly Counter<long> Created =
            Telemetry.Meter.CreateCounter<long>("petproject.products.created",
                                                unit: "{product}",
                                                description: "Number of successfully created products.");

        public static readonly Histogram<double> CreationDuration =
            Telemetry.Meter.CreateHistogram<double>("petproject.product.creation.duration",
                                                    unit: "ms",
                                                    description: "Duration of successful product creation.");
    }
}