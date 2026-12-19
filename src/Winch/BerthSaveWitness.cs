#if LAST_LIGHT_TERRAIN_DEV
using Winch.Core;
namespace DrownedLedger;
internal static class BerthSaveWitness
{
    internal static bool MatchesActiveGame()
    {
        var manager = GameManager.Instance?.SaveManager;
        var strategy = manager?.saveStrategy;
        return strategy != null && BerthSaveIdentity.Matches(Paths.GameRootPath, manager.numSlots, strategy.GetFilePath);
    }
}
#endif
