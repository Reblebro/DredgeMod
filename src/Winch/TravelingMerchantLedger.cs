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
#if LAST_LIGHT_TERRAIN_DEV
    private string islandStatus;
#endif

    internal void Bind(Func<DlcGate> check) => gate = check;
    internal void Stop() { selected = null; visible = false; gate = null; }

    private static bool Buyer(BaseDestination destination) =>
        destination is MarketDestination m && !(m is ShipyardDestination) &&
        (m.ItemSubtypesBought & ItemSubtype.FISH) != 0;

    private static bool Valid(Dock d) => d != null && d.Data != null &&
        d.gameObject.scene.IsValid() && d.gameObject.scene.isLoaded &&
        d.gameObject.activeInHierarchy && d.GetDestinations() != null &&
        d.GetDestinations().Any(Buyer);

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F6)) visible = false;
        if (gate == null || !Input.GetKeyDown(KeyCode.F2)) return;
        if (visible) { visible = false; return; }
        if (!gate().Open) return;
        var game = GameManager.Instance;
        if (game == null || game.Player == null) return;
        var player = game.Player.transform.position;
        var pontoons = DockUtil.GetAllDocks().Where(d => Valid(d) &&
            d.Data.Id.StartsWith("dock.pontoon-", StringComparison.Ordinal) &&
            d.GetDestinations().Any(x => x is ShipyardDestination))
            .OrderBy(d => PlanarDistance(player,d.transform.position)).ToArray();
        selected = pontoons.FirstOrDefault();
#if LAST_LIGHT_TERRAIN_DEV
        // Matching three island menus to each other is not enough: they
        // could all reference a different vendor. Anchor to the intersection
        // of the live stock pontoon's buy and shipyard speakers.
        var nativeSpeakers = pontoons.SelectMany(d => d.GetDestinations().Where(Buyer)
            .Where(m => m.SpeakerData != null && d.GetDestinations().OfType<ShipyardDestination>()
                .Any(y => ReferenceEquals(y.SpeakerData, m.SpeakerData)))
            .Select(m => m.SpeakerData)).Distinct().Take(2).ToArray();
        Dock bestIsland = null;
        bool identityConflict = false;
        bool loadedIsland = false;
        islandStatus = null;
        foreach (string berth in IslandBerths)
        {
            var candidate = DockUtil.GetModdedDock(berth);
            if (candidate == null || !candidate.gameObject.scene.isLoaded) continue;
            loadedIsland = true;
            if (nativeSpeakers.Length != 1 || !Valid(candidate) ||
                !IslandBerthCheck.Ready(candidate, nativeSpeakers[0]))
            { identityConflict = true; break; }
            if (bestIsland == null || PlanarDistance(player,candidate.transform.position) <
                PlanarDistance(player,bestIsland.transform.position)) bestIsland = candidate;
        }
        if (loadedIsland && identityConflict)
        {
            islandStatus = nativeSpeakers.Length != 1 ? "Could not confirm the original Traveling Merchant." :
                "An island berth has incomplete services or the wrong merchant.";
            WinchCore.Log.Warn("[Drowned Ledger] " + islandStatus + " Keeping the stock pontoon listing.");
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
            var buyer = selected.GetDestinations().FirstOrDefault(Buyer);
            WinchCore.Log.Info("[Drowned Ledger] Merchant berth " + selected.Data.Id +
                " | speaker " + (buyer?.SpeakerData?.name ?? "unresolved") +
                " | fish buyer=yes | shipyard=" + selected.GetDestinations().Any(x => x is ShipyardDestination) +
                " | hull upgrades=" + selected.GetDestinations().Any(x => x is UpgradeDestination));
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
            if (selected.GetDestinations().Any(x=>x is UpgradeDestination)) services += " · hull upgrades";
            HarborLedgerSkin.Note(services);
            HarborLedgerSkin.Note("Sail and dock normally. Distance is straight-line, not a safe-route guarantee.");
        }
#if LAST_LIGHT_TERRAIN_DEV
        if (islandStatus != null) HarborLedgerSkin.Note(islandStatus);
#endif
        HarborLedgerSkin.End();
    }
}
