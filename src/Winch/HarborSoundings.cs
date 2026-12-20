using System;
using System.Collections.Generic;
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// A single, explicitly requested snapshot of the loaded world. It never
// spawns a POI, re-stocks one, reveals the map, or changes a save.
public sealed class HarborSoundings : MonoBehaviour
{
    private const int Limit = 3;
    private Func<DlcGate> verifyDlc;
    private CatchWorkshop ledger;
    private float shownUntil;
    private string[] lines;
    private struct Spot
    {
        public string Id;
        public double Distance;
        public Vector3 Position;
        public string Name;
        public decimal Value;
    }

    internal void Bind(Func<DlcGate> check, CatchWorkshop workshop) { verifyDlc = check; ledger = workshop; }
    internal void Stop() { lines = null; verifyDlc = null; }

    private void Update()
    {
        if (lines != null && (Time.unscaledTime >= shownUntil || Input.GetKeyDown(KeyCode.F2))) lines = null;
        if (verifyDlc == null || !Input.GetKeyDown(KeyCode.F6)) return;
        if (lines != null) { lines = null; return; }
        var access = verifyDlc();
        if (!access.Open) return;

        var game = GameManager.Instance;
        var player = game == null ? null : game.Player;
        if (player == null) return;
        var origin = player.transform.position;
        double range = ledger.SoundingRange;
        decimal maxValue = ledger.SoundingValueCeiling;
        bool sortByValue = ledger.ChartRank > 0;
        var nearest = new List<Spot>(Limit + 1);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var spots = LoadedHarvestSpots.Snapshot();
        foreach (var poi in spots)
        {
            if (poi == null || !poi.gameObject.scene.IsValid() || !poi.gameObject.scene.isLoaded ||
                !poi.gameObject.activeInHierarchy || poi.Harvestable == null) continue;
            var p = poi.transform.position;
            double dx = (double)p.x - origin.x, dz = (double)p.z - origin.z;
            double rangeSquared = dx * dx + dz * dz;
            if (double.IsNaN(rangeSquared) || rangeSquared > range * range) continue;
            var id = poi.Harvestable.GetId();
            // Vanilla harvest POIs use numeric IDs. Do not suggest custom POIs.
            if (!int.TryParse(id, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var number) || number < 0 || !seen.Add(id)) continue;
            if (poi.IsDredgePOI || poi.IsCrabPotPOI || poi.IsBaitPOI || !(poi.Stock > 0) ||
                !(poi.Harvestable.GetActiveFirstHarvestableItem() is FishItemData fish) ||
                NativeFishTraits.HiddenOrUnknown(fish) || NativeFishTraits.AberrantOrUnknown(fish) || fish.value <= 0 || fish.value > maxValue) continue;
            var label = fish.itemNameKey?.GetLocalizedString() ?? fish.id;
            var candidate = new Spot { Id = id, Distance = Math.Sqrt(rangeSquared), Position = p,
                Name = label, Value = fish.value };
            var index = nearest.FindIndex(other =>
                (sortByValue && candidate.Value != other.Value) ? candidate.Value > other.Value :
                candidate.Distance < other.Distance ||
                (candidate.Distance == other.Distance && string.CompareOrdinal(candidate.Id, other.Id) < 0));
            if (index < 0) index = nearest.Count;
            if (index >= Limit) continue;
            nearest.Insert(index, candidate);
            if (nearest.Count > Limit) nearest.RemoveAt(Limit);
        }

        var chartLines = new List<string>(Limit + 1);
#if LAST_LIGHT_TERRAIN_DEV
        try
        {
            var shoal = RankedFishingGround.ChartLine(spots, origin, range, game.Time.IsDaytime);
            if (shoal != null) chartLines.Add(shoal);
        }
        catch (Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Island shoal not shown: " + ex.GetType().Name);
        }
#endif
        if (chartLines.Count == 0 && nearest.Count == 0)
            chartLines.Add("None visible at this chart tier in the loaded waters.");
        WinchCore.Log.Info("[Drowned Ledger] Harbor soundings: " + nearest.Count + " nearby stock-game fish leads; not a clearance check.");
        for (int i = 0; i < nearest.Count; i++)
        {
            var spot = nearest[i];
            var offset = spot.Position - origin;
            chartLines.Add(FormattableString.Invariant(
                $"{spot.Name} · value {spot.Value:0.##} · {spot.Distance:F0} units · X {offset.x:+0;-0;0}, Z {offset.z:+0;-0;0}"));
            WinchCore.Log.Info(FormattableString.Invariant(
                $"[Drowned Ledger] Harbor candidate {spot.Id}: x={spot.Position.x:F2} z={spot.Position.z:F2} distance={spot.Distance:F2}"));
        }
        lines = chartLines.ToArray();
        shownUntil = Time.unscaledTime + 12;
    }

    private void OnGUI()
    {
        if (lines == null) return;
        Rect slot = HarborLedgerSkin.RightSlot(510, lines.Length > Limit ? 218 : 190, true);
        if (slot.width < 245) return;
        HarborLedgerSkin.Begin(slot, "LAST LIGHT  /  F6 TO CLOSE", "Fishing chart");
        foreach (string line in lines) HarborLedgerSkin.Text(line);
        HarborLedgerSkin.Note("Loaded fish leads only. Prices and access may differ.");
        HarborLedgerSkin.End();
    }
}
