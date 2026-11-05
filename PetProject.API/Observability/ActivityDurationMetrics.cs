using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace PetProject.API.Observability;

public static class ActivityDurationMetrics
{
    private static readonly Dictionary<string, Histogram<double>> _metrics = new()
    {
    };
    private static bool _initialized;

    private static readonly ActivityListener _listener = new()
    {
        ShouldListenTo = source => source.Name == Telemetry.SourceName,
        Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
        ActivityStopped = activity =>
        {
            // Handlers mark failed activities with the Error status, so only successful
            // executions end up in the duration histograms.
            if (activity.Status == ActivityStatusCode.Error)
                return;

            if (_metrics.TryGetValue(activity.DisplayName, out Histogram<double>? metric))
                metric.Record(activity.Duration.TotalMilliseconds);
        }
    };


    public static void Initialize(params Dictionary<string, Histogram<double>>[] metrics)
    {
        if (_initialized)
            throw new InvalidOperationException("Activity duration metrics are already initialized.");

        foreach (Dictionary<string, Histogram<double>> dictionary in metrics)
        {
            foreach (KeyValuePair<string, Histogram<double>> entry in dictionary)
            {
                if (!_metrics.TryAdd(entry.Key, entry.Value))
                    throw new InvalidOperationException($"Activity '{entry.Key}' is already registered.");
            }
        }

        _initialized = true;
        ActivitySource.AddActivityListener(_listener);
    }
}