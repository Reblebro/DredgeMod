#if LAST_LIGHT_TERRAIN_DEV
using System.Reflection;
using Winch.Core;

namespace DrownedLedger;
internal static class BerthSaveWitness
{
    private static readonly FieldInfo Slots = typeof(SaveManager).GetField("numSlots",
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

    internal static bool MatchesActiveGame()
    {
        var manager = GameManager.Instance?.SaveManager;
        var strategy = manager?.SaveStrategy;
        return strategy != null && Slots?.GetValue(manager) is int count &&
            BerthSaveIdentity.Matches(Paths.GameRootPath, count, strategy.GetFilePath);
    }
}
#endif
