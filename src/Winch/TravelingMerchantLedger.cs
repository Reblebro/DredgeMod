using System;
using System.Linq;
using UnityEngine;
using Winch.Core;
using Winch.Util;

namespace DrownedLedger;

// Locate the real merchant and native service destinations. This panel never
// opens a shop remotely, buys on the player's behalf, moves the boat, or
// repurposes a stock dock. The future authored berth can use the same lookup.
public sealed class TravelingMerchantLedger : MonoBehaviour
{
#if LAST_LIGHT_TERRAIN_DEV
    private static readonly string[] IslandBerths = {
        "omnivareth.drownedledger.lastlight.berth", "omnivareth.drownedledger.gallowskeys.berth",
        "omnivareth.drownedledger.bellmouth.berth"
    };
#endif
    private Func<DlcGate> gate;
    private Dock selected;
    private bool visible;
    private string title;

    internal void Bind(Func<DlcGate> check) => gate = check;
    internal void Stop() { selected = null; visible = false; gate = null; }

    private static bool Buyer(BaseDestination destination) =>
        destination is MarketDestination m && !(m is ShipyardDestination) &&
        (m.ItemSubtypesBought & ItemSubtype.FISH) != 0;

    private static bool Valid(Dock d) => d != null && d.Data != null &&
        d.gameObject.scene.IsValid() && d.gameObject.scene.isLoaded &&
        d.gameObject.activeInHierarchy && d.destinations != null &&
        d.destinations.Any(Buyer);

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F6)) visible = false;
        if (gate == null || !Input.GetKeyDown(KeyCode.F2)) return;
        if (visible) { visible = false; return; }
        if (!gate().Open) return;
        var game = GameManager.Instance;
        if (game == null || game.Player == null) return;
        var player = game.Player.transform.position;
        selected = DockUtil.GetAllDocks().Where(d => Valid(d) &&
            d.Data.Id.StartsWith("dock.pontoon-", StringComparison.Ordinal) &&
            d.destinations.Any(x => x is ShipyardDestination))
            .OrderBy(d => PlanarDistance(player,d.transform.position))
            .FirstOrDefault();
#if LAST_LIGHT_TERRAIN_DEV
        // All loaded island ports must resolve the same native SpeakerData.
        // An incomplete or inconsistent port does not replace a known stock merchant.
        Dock bestIsland = null;
        SpeakerData shared = null;
        bool identityConflict = false;
        foreach (string berth in IslandBerths)
        {
            var candidate = DockUtil.GetModdedDock(berth);
            if (!Valid(candidate)) continue;
            var buyer = candidate.destinations.FirstOrDefault(Buyer);
            var yard = candidate.destinations.OfType<ShipyardDestination>().FirstOrDefault();
            var upgrades = candidate.destinations.OfType<UpgradeDestination>().FirstOrDefault();
            var speaker = buyer?.SpeakerData;
            if (speaker == null || yard?.SpeakerData != speaker || upgrades?.SpeakerData != speaker ||
                (shared != null && shared != speaker) || !IslandBerthCheck.Ready(candidate))
            { identityConflict = true; break; }
            shared = speaker;
            if (bestIsland == null || PlanarDistance(player,candidate.transform.position) <
                PlanarDistance(player,bestIsland.transform.position)) bestIsland = candidate;
        }
        if (!identityConflict && bestIsland != null &&
            (selected == null || PlanarDistance(player,bestIsland.transform.position) <
             PlanarDistance(player,selected.transform.position))) selected = bestIsland;
#endif
        title = "";
        if (selected != null)
        {
            title = selected.Data.Id;
            try { title = selected.Data.DockNameKey?.GetLocalizedString() ?? title; }
            catch (Exception) { }
            var buyer = selected.destinations.FirstOrDefault(Buyer);
            WinchCore.Log.Info("[Drowned Ledger] Merchant berth " + selected.Data.Id +
                " | speaker " + (buyer?.SpeakerData?.name ?? "unresolved") +
                " | fish buyer=yes | shipyard=" + selected.destinations.Any(x => x is ShipyardDestination) +
                " | hull upgrades=" + selected.destinations.Any(x => x is UpgradeDestination));
        }
        visible = true;
    }

    private static float PlanarDistance(Vector3 a, Vector3 b) =>
        Vector2.Distance(new Vector2(a.x,a.z), new Vector2(b.x,b.z));

    private void OnGUI()
    {
        if (!visible) return;
        Rect slot = HarborLedgerSkin.RightSlot(465, 182, true);
        if (slot.width < 245) return;
        HarborLedgerSkin.Begin(slot, "LAST LIGHT  /  F2 TO CLOSE", "Traveling Merchant");
        if (!Valid(selected))
            HarborLedgerSkin.Note("No active fish-buying pontoon with a shipyard is loaded nearby.");
        else
        {
            HarborLedgerSkin.Text(title);
            var game = GameManager.Instance;
            if (game != null && game.Player != null)
            {
                var player = game.Player.transform;
                var delta = selected.transform.position-player.position;
                var direction = player.InverseTransformDirection(new Vector3(delta.x,0,delta.z));
                string bearing = Math.Abs(direction.x) > Math.Abs(direction.z) ?
                     (direction.x > 0 ? "starboard" : "port") : (direction.z > 0 ? "ahead" : "astern");
                HarborLedgerSkin.Text(FormattableString.Invariant($"{PlanarDistance(player.position,selected.transform.position):F0} units {bearing}"));
            }
            string services = "Fish buyer · shipyard";
            if (selected.destinations.Any(x=>x is UpgradeDestination)) services += " · hull upgrades";
            HarborLedgerSkin.Note(services);
            HarborLedgerSkin.Note("Sail and dock normally. Distance is straight-line, not a safe-route guarantee.");
        }
        HarborLedgerSkin.End();
    }
}
