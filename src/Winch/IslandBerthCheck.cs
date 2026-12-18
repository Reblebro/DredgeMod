#if LAST_LIGHT_TERRAIN_DEV
using System.Linq;
using Winch.Core;
using Winch.Util;

namespace DrownedLedger;

// Developer acceptance check of a loaded, opted-in authored berth. Logs
// service readiness; does not force a dock, save, rest, or purchase.
internal static class IslandBerthCheck
{
    internal static bool Ready(Dock dock)
    {
        if (dock == null || dock.Data == null || !dock.gameObject.scene.isLoaded)
            return false;
        var registered = DockUtil.GetModdedDock(dock.Data.Id);
        if (registered == null || registered.dockPOI == null ||
            registered.dockPOI.dockSlots == null || registered.dockPOI.dockSlots.Length == 0)
            return false;
        bool rest = dock.GetComponentInChildren<RestDestination>(true) != null;
        bool depart = dock.GetComponentInChildren<UndockDestination>(true) != null;
        bool recoveryDock = DockUtil.GetDock("dock.outcast-isle") != null;
        bool market = dock.destinations != null && dock.destinations.OfType<MarketDestination>()
            .Any(m => !(m is ShipyardDestination) && m.SpeakerData != null &&
                      (m.ItemSubtypesBought & ItemSubtype.FISH) != 0);
        bool yard = dock.destinations != null && dock.destinations.OfType<ShipyardDestination>()
            .Any(s => s.SpeakerData != null && s.marketTabs != null && s.marketTabs.Count > 0);
        bool upgrade = dock.destinations != null && dock.destinations.OfType<UpgradeDestination>()
            .Any(x => x.SpeakerData != null);
        WinchCore.Log.Info($"[Drowned Ledger] Berth services {dock.Data.Id}: rest={rest}, depart={depart}, fish-counter={market}, shipyard={yard}, upgrades={upgrade}, stock-save-fallback={recoveryDock}. No save proof yet.");
        return rest && depart && market && yard && upgrade && recoveryDock;
    }
}
#endif
