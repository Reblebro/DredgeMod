#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using Winch.Core;
using Winch.Util;

namespace DrownedLedger;

// Advisory proof from the current scene, not a permission to place a dock.
// The public circuit remains visual-only and this does not touch saves.
internal static class BerthSounding
{
    internal static void TryRecord(GameManager game, Vector2 island, float water)
    {
        WinchCore.Log.Info("[Drowned Ledger] Berth sounding started.");
        try { Record(game, island, water); }
        catch (Exception ex)
        { WinchCore.Log.Info("[Drowned Ledger] Berth sounding unavailable: " + ex.GetType().Name); }
    }

    private static void Record(GameManager game, Vector2 island, float water)
    {
        var waves = game.WaveController;
        if (waves == null) return;
        // Current pilot scenery is scaled to 30%. Six units off its
        // south side leaves a small dock platform, then a seaward slot.
        var dock = new Vector3(island.x, water, island.y - 7.8f);
        var berth = new Vector3(island.x, water, island.y - 11.8f);
        var approach = new Vector3(island.x, water, island.y - 22f);
        float shallowest = float.PositiveInfinity;
        for (int k=0; k <= 4; k++)
        {
            var segment = Vector3.Lerp(berth, approach, k / 4f);
            for (int lane=-1; lane<=1; lane++)
            {
                var p = segment + new Vector3(2.5f * lane, 0, 0);
                float depth = waves.SampleWaterDepthAtPosition(p);
                if (float.IsNaN(depth) || float.IsInfinity(depth) || depth <= 0 ||
                    Physics.CheckBox(p + new Vector3(0,.4f,0), new Vector3(1.25f,.7f,1.25f),
                        Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                { WinchCore.Log.Info("[Drowned Ledger] Berth sounding: water or solid clearance refused."); return; }
                shallowest = Math.Min(shallowest,depth);
            }
        }
        TryNativeSeed(island, dock, berth, water, shallowest, game);
        WinchCore.Log.Info(FormattableString.Invariant(
            $"[Drowned Ledger] Berth sounding v1: dockX={dock.x:F2} dockZ={dock.z:F2} berthX={berth.x:F2} berthZ={berth.z:F2} waterY={water:F2} minDepth={shallowest:F3} probes=15; advisory only."));
    }
    private static readonly Regex SafeId = new Regex(@"\A[A-Za-z0-9_.-]{1,80}\z");

    private static void TryNativeSeed(Vector2 island, Vector3 dock, Vector3 berth, float water, float depth, GameManager game)
    {
        // A short side lane leaves the sea approach open. Use only the
        // existing circuit's known local water; never infer world clearance.
        var fish = new Vector3(berth.x+19, water, berth.z-10);
        for (int i=0; i<=8; i++)
        {
            var p = Vector3.Lerp(berth, fish, i/8f);
            var d = game.WaveController.SampleWaterDepthAtPosition(p);
            if (float.IsNaN(d) || float.IsInfinity(d) || d <= 0 ||
                Physics.CheckBox(p+new Vector3(0,.35f,0), new Vector3(1.5f,.6f,1.5f),
                    Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore)) return;
            depth = Math.Min(depth,d);
        }
        if (Physics.CheckBox(dock+new Vector3(0,.65f,0), new Vector3(1.5f,.6f,1.5f),
            Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore)) return;

        foreach (var pontoon in DockUtil.GetAllDocks().Where(d => d != null && d.Data != null &&
                 d.gameObject.scene.isLoaded && d.destinations != null &&
                 d.Data.Id.StartsWith("dock.pontoon-",StringComparison.Ordinal)))
        {
            var market = pontoon.destinations.OfType<MarketDestination>().FirstOrDefault(x =>
                !(x is ShipyardDestination) && (x.ItemSubtypesBought & ItemSubtype.FISH) != 0);
            var yard = pontoon.destinations.OfType<ShipyardDestination>().FirstOrDefault(x =>
                market?.SpeakerData != null && ReferenceEquals(x.SpeakerData, market.SpeakerData));
            var speaker = market?.SpeakerData;
            if (yard?.marketTabs == null || speaker == null || string.IsNullOrWhiteSpace(speaker.name) ||
                !SafeId.IsMatch(speaker.name) ||
                !ReferenceEquals(speaker,CharacterUtil.GetSpeakerData(speaker.name))) continue;
            var stock = yard.marketTabs.SelectMany(t => ShopUtil.GetShopDataGridConfig(t.gridKey)?.shopData?.alwaysInStock ??
                Enumerable.Empty<ShopData.ShopItemData>()).Where(s => s?.itemData is EngineItemData ||
                s?.itemData is RodItemData).Select(s => s.itemData.id).Where(id =>
                !string.IsNullOrWhiteSpace(id) && SafeId.IsMatch(id) && ItemUtil.GetModdedItemData(id) == null)
                .Distinct(StringComparer.Ordinal).OrderBy(id => id,StringComparer.Ordinal).Take(4).ToArray();
            if (stock.Length == 0) continue;
            WinchCore.Log.Info(FormattableString.Invariant(
                $"[Drowned Ledger] Berth seed v2: centerX={island.x:F2} centerZ={island.y:F2} dockX={dock.x:F2} dockZ={dock.z:F2} berthX={berth.x:F2} berthZ={berth.z:F2} fishX={fish.x:F2} fishZ={fish.z:F2} waterY={water:F2} minDepth={depth:F3} probes=24 speaker={speaker.name} stock={string.Join(",",stock)}; copied-save trial only."));
            return;
        }
    }

}
#endif
