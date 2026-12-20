#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using UnityEngine;
using Winch.Core;
using Winch.Util;

namespace DrownedLedger;

// Developer acceptance check of a loaded, opted-in authored berth. Logs
// service readiness; does not force a dock, save, rest, or purchase.
internal static class IslandBerthCheck
{
    internal const string LastLightDock = "omnivareth.drownedledger.lastlight.berth";

    internal static void HideUnavailableBerth()
    {
        var dock = DockUtil.GetModdedDock(LastLightDock);
        if (dock != null)
        {
            if (dock.dockPOI != null) dock.dockPOI.gameObject.SetActive(false);
            dock.gameObject.SetActive(false);
        }
        if (RankedFishingGround.TryFindShoal(LoadedHarvestSpots.Snapshot(),out var shoal,out _))
            shoal.gameObject.SetActive(false);
    }

    internal static bool AtLastLight(GameManager game)
    {
        var player = game?.Player;
        if (player == null || !player.IsDocked) return false;
        var dock = DockUtil.GetModdedDock(LastLightDock);
        if (dock == null || player.CurrentDock != dock || !dock.gameObject.activeInHierarchy ||
            !dock.gameObject.scene.isLoaded) return false;
        var slots = dock.dockPOI?.dockSlots;
        if (slots == null || slots.Length != 1 || slots[0] == null) return false;
        return Vector3.Distance(player.transform.position, slots[0].position) <= 4;
    }

    internal static bool Ready(Dock dock, SpeakerData originalMerchant)
    {
        if (originalMerchant == null || dock == null || dock.Data == null || !dock.gameObject.scene.isLoaded)
            return false;
        var registered = DockUtil.GetModdedDock(dock.Data.Id);
        if (registered == null || registered.dockPOI == null ||
            registered.dockPOI.dockSlots == null || registered.dockPOI.dockSlots.Length == 0)
            return false;
        bool rest = dock.GetComponentInChildren<RestDestination>(true) != null;
        bool depart = dock.GetComponentInChildren<UndockDestination>(true) != null;
        bool recoveryDock = DockUtil.GetDock("dock.outcast-isle") != null;
        var markets = dock.GetDestinations()?.OfType<MarketDestination>()
            .Where(m => !(m is ShipyardDestination)).ToArray();
        var yards = dock.GetDestinations()?.OfType<ShipyardDestination>().ToArray();
        var upgrades = dock.GetDestinations()?.OfType<UpgradeDestination>().ToArray();
        bool market = markets?.Length == 1 &&
            ReferenceEquals(markets[0].SpeakerData, originalMerchant) &&
            (markets[0].ItemSubtypesBought & ItemSubtype.FISH) != 0;
        bool yard = yards?.Length == 1 &&
            ReferenceEquals(yards[0].SpeakerData, originalMerchant) &&
            yards[0].marketTabs != null && yards[0].marketTabs.Count > 0;
        bool upgrade = upgrades?.Length == 1 &&
            ReferenceEquals(upgrades[0].SpeakerData, originalMerchant);
        WinchCore.Log.Info($"[Drowned Ledger] Berth services {dock.Data.Id}: rest={rest}, depart={depart}, fish-counter={market}, shipyard={yard}, upgrades={upgrade}, stock-save-fallback={recoveryDock}. No save proof yet.");
        return rest && depart && market && yard && upgrade && recoveryDock;
    }
}
#endif
