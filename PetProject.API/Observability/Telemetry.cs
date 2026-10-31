using System.Diagnostics;

namespace PetProject.API.Observability;

public static class Telemetry
{
    public const string SourceName = "PetProject.API";

    public static readonly ActivitySource ActivitySource = new ActivitySource(SourceName);
}