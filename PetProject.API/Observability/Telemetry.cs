using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace PetProject.API.Observability;

public static class Telemetry
{
    public const string SourceName = "PetProject.API";
    public static readonly ActivitySource ActivitySource = new ActivitySource(SourceName);

    public const string MeterName = "PetProject.API";
    public static readonly Meter Meter = new Meter(MeterName);
}