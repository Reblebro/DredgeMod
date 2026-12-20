using System;
using System.Collections.Generic;
using System.Linq;

namespace DrownedLedger;

internal enum EngineSwapResult { Unchanged, Swapped, Restored, RestoreFailed }

internal static class EngineStorageSwap
{
    // A retail grid lends out a scratch list, including when checking fit.
    internal static (T[] Primary, T[] Donor) CaptureFootprints<T>(
        Func<IReadOnlyList<T>> primary, Func<IReadOnlyList<T>> donor) =>
        (primary()?.ToArray(), donor()?.ToArray());

    // Placement is attempted only after a preflight of the unchanged storage.
    // A callback may throw after changing storage; rollback inspects actual
    // membership rather than inferring it from which calls returned.
    internal static EngineSwapResult Run<T>(T primary,T donor,T output,Func<bool> preflight,
        Func<T,bool> present,Action<T> remove,Action<T> placePrimary,
        Action<T> placeDonor,Action<T> placeOutput,Func<bool> matchesOriginal,
        Func<bool> matchesSwap,Action charge) where T:class
    {
        if (primary==null || donor==null || output==null || ReferenceEquals(primary,donor) ||
            ReferenceEquals(primary,output) || ReferenceEquals(donor,output)) return EngineSwapResult.Unchanged;
        try
        {
            if (!preflight() || !matchesOriginal() || !present(primary) ||
                !present(donor) || present(output)) return EngineSwapResult.Unchanged;
        }
        catch { return EngineSwapResult.Unchanged; }
        try
        {
            remove(primary);
            remove(donor);
            placeOutput(output);
            if (!matchesSwap()) throw new InvalidOperationException("Unexpected storage after placing the engine.");
            // This is a final, non-throwing debit internal to the merge ledger.
            charge();
            return EngineSwapResult.Swapped;
        }
        catch
        {
            // Try every leg even if a callback faults. Only the final
            // snapshot can say whether recovery really succeeded.
            Attempt(()=>{if (present(output)) remove(output);});
            Attempt(()=>{if (!present(primary)) placePrimary(primary);});
            Attempt(()=>{if (!present(donor)) placeDonor(donor);});
            try { return matchesOriginal() ? EngineSwapResult.Restored : EngineSwapResult.RestoreFailed; }
            catch { return EngineSwapResult.RestoreFailed; }
            static void Attempt(Action restore) { try { restore(); } catch { } }
        }
    }
}
