using System.Runtime.InteropServices;

namespace Auspex;

/// <summary>The run was interrupted while a try was being made through Harbor; what was left in the engine is removed. Exit 130.</summary>
sealed class AuspexInterrupted(string message) : Exception(message);

/// <summary>
/// While one of these lives, Ctrl-C (or a SIGTERM) does not end Auspex: it cancels `Token`, and whoever holds it ends
/// what it started, cleans up and throws `AuspexInterrupted`. A second one ends Auspex at once. Held only around a
/// Harbor trial, which leaves containers behind when interrupted; everywhere else an interrupt ends Auspex as before.
/// </summary>
sealed class Interrupt : IDisposable
{
    readonly CancellationTokenSource source = new();
    readonly PosixSignalRegistration[] signals;
    int count;

    public Interrupt() => signals = [PosixSignalRegistration.Create(PosixSignal.SIGINT, On), PosixSignalRegistration.Create(PosixSignal.SIGTERM, On)];

    public CancellationToken Token => source.Token;

    void On(PosixSignalContext context)
    {
        context.Cancel = true;
        if (Interlocked.Increment(ref count) > 1) Environment.Exit(130);
        Console.Error.WriteLine("interrupted: ending Harbor and removing what its trial left in the engine (again to leave at once)");
        // Off this thread: cancelling waits for Harbor, and a second signal must still be heard.
        Task.Run(source.Cancel);
    }

    public void Dispose()
    {
        foreach (var signal in signals) signal.Dispose();
        source.Dispose();
    }
}
