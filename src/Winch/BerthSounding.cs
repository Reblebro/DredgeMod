#if LAST_LIGHT_TERRAIN_DEV
using System;
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// Advisory proof from the current scene, not a permission to place a dock.
// The public circuit remains visual-only and this does not touch saves.
internal static class BerthSounding
{
    internal static void TryRecord(GameManager game, Vector2 island, float water)
    {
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
        WinchCore.Log.Info(FormattableString.Invariant(
            $"[Drowned Ledger] Berth sounding v1: dockX={dock.x:F2} dockZ={dock.z:F2} berthX={berth.x:F2} berthZ={berth.z:F2} waterY={water:F2} minDepth={shallowest:F3} probes=15; advisory only."));
    }
}
#endif
