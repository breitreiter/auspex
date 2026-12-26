using System.Text;
using System.Text.Json.Nodes;
using Atif.Net;
using Auspex;

namespace Auspex.Tests;

/// <summary>A trajectory a test wrote as JSON, read the way auspex reads one from a file: through Atif.Net.</summary>
static class AtifJson
{
    public static AtifTrajectoriesDocument Document(JsonObject trajectory) =>
        AtifTrajectoriesDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(trajectory.ToJsonString())));

    public static TrajectoryWithSteps Read(JsonObject trajectory) => Document(trajectory).Trajectories[0];

    public static (CountedCore? Core, string? Unmapped) Count(JsonObject trajectory, string agent, string exitReason) =>
        Ingest.Count(Document(trajectory), agent, exitReason);

    public static Transcript Transcript(JsonObject trajectory, CountedCore? core, string? diff = null) =>
        Auspex.Transcript.FromAtif(Read(trajectory), core, diff);

    public static List<ReadStep> Steps(JsonObject trajectory, Transcript transcript) => Reading.StepsOf(Read(trajectory), transcript);
}
