namespace Auspex;

/// <summary>
/// The Configurations a run is making Tries of, each held by a lock under .auspex/running/&lt;exam&gt;/ for as long as the
/// run lasts. A Try's number is the Configuration's highest plus one, read from the Bank when the run starts, so two runs
/// of one Configuration at once would make the same numbers twice; and a run reads another's Tries in progress as lost and
/// makes them again. So a second run refuses a Configuration another run is still making. The lock is the operating
/// system's (FileShare.None is flock on Linux), so it goes with the process however that ends: nothing to clean up.
/// </summary>
sealed class Making : IDisposable
{
    readonly List<FileStream> held;

    Making(List<FileStream> held) => this.held = held;

    /// <summary>Every one of the keys held, or none and why: some other run is making Tries of the ones named.</summary>
    public static Making Claim(string root, Exam exam, IEnumerable<string> keys)
    {
        var (held, busy) = (new List<FileStream>(), new List<string>());
        foreach (var key in keys.Distinct())
        {
            var file = Layout.Running(root, exam.Id, key);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            try { held.Add(new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)); }
            catch (IOException) { busy.Add(key); }
        }
        if (busy.Count == 0) return new(held);
        foreach (var file in held) file.Dispose();
        throw new AuspexException($"{exam.Id}: another `auspex run` is making tries of {string.Join(", ", busy.Select(Scenarios.Said))} now, "
            + "and two runs of one configuration would make the same tries twice. Nothing was made. Wait for it to finish, "
            + "or leave those out (--configuration, --label, --scenario)");
    }

    public void Dispose()
    {
        foreach (var file in held) file.Dispose();
    }
}
