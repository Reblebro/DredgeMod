#if LAST_LIGHT_TERRAIN_DEV
using System;
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// The moved berth must not depend on opening the old offshore F3 circuit.
// Enabled only with the copied-save workshop participant attached.
public sealed class NativeShoalProgression : MonoBehaviour
{
    private readonly RankedFishingGround shoal = new RankedFishingGround();
    private CatchWorkshop workshop;
    private Func<DlcGate> gate;
    private float next;
    private int applied;
    private HarvestPOI basinPoi;
    private CosmicShoalLight light;
    private Vector3? lastObservedPosition;
    private readonly RankedShoalRestoreWindow restore = new();
    internal bool IsBasin => basinPoi!=null && PerennialShoal.Owns(basinPoi);
    internal bool BasinUnavailable { get; private set; }
    internal void Bind(CatchWorkshop source, Func<DlcGate> ownership)
    {
        workshop=source; gate=ownership;
        TryBindBasin(GameManager.Instance);
    }
    internal void Stop()
    {
        gate=null; workshop=null;
        PerennialShoal.Unbind();
        if (light!=null) Destroy(light.gameObject);
        basinPoi=null; light=null;
        shoal.Restore();
    }
    private void OnDisable() => Stop();

    private void Update()
    {
        if (workshop==null || Time.unscaledTime<next) return;
        next=Time.unscaledTime+2;
        if (!gate().Open) { Stop(); return; }
        int rank=workshop.ChartRank;
        var game=GameManager.Instance;
        if (!IsBasin && BasinUnavailable) TryBindBasin(game);
        if (LastLightWorkshopExit.Tracing) RecordApproach(game);
        bool canRestore=IsBasin ? game?.Player!=null && !game.Player.IsFishing : IslandBerthCheck.AtLastLight(game);
        if (restore.ShouldAttempt(canRestore,rank,shoal.IsApplied ? applied : 0,IsBasin ? BasinChartTier.MaxRank : 2))
            TryActivatePool(game, rank);
    }

    private void TryBindBasin(GameManager game)
    {
        if (!RankedFishingGround.TryFindShoal(LoadedHarvestSpots.Snapshot(),out var target,out var data))
        { BasinUnavailable=true; return; }
        BasinUnavailable=PerennialShoal.IsAuthored(data);
        if (!BasinUnavailable || !RankedFishingGround.IsBasinStarter(game,data) || !PerennialShoal.Bind(target,data,gate)) return;
        basinPoi=target;
        BasinUnavailable=false;
        light=CosmicShoalLight.Mount(target,game);
    }

    private void RecordApproach(GameManager game)
    {
        if (game?.Player==null || game.Player.IsDocked) return;
        var boat=game.Player.transform;
        if (lastObservedPosition is Vector3 previous && (boat.position-previous).sqrMagnitude<.25f) return;
        if (!RankedFishingGround.TryFindShoal(LoadedHarvestSpots.Snapshot(),out var target,out _)) return;
        var delta=target.transform.position-boat.position;
        if (delta.sqrMagnitude>40*40) return;
        lastObservedPosition=boat.position;
        var facing=boat.InverseTransformDirection(delta);
        LastLightWorkshopExit.Report(FormattableString.Invariant(
            $"shoal approach: x={boat.position.x:0.0}, z={boat.position.z:0.0}; right={facing.x:0.0}, ahead={facing.z:0.0}; stock={target.Stock:0.0}"));
    }

    internal bool TryPurchase(int rank, decimal cost)
    {
        var game=GameManager.Instance;
        var save=game?.SaveData;
        if (save==null || workshop==null || gate==null || !gate().Open ||
            !IslandBerthCheck.AtLastLight(game) || !BerthSaveWitness.MatchesActiveGame() ||
            rank!=workshop.ChartRank+1 || cost<=0 || save.Funds<cost)
            return false;

        decimal funds=save.Funds;
        if (!TryActivatePool(game, rank)) return false;
        try
        {
            if (ReferenceEquals(game.SaveData,save) && save.Funds==funds)
            {
                // The native funds event is published after NativeChartActions
                // commits the rank, so listeners see both changes together.
                save.Funds=funds-cost;
                return true;
            }
        }
        catch(Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Shoal payment failed: "+ex.GetType().Name);
        }
        shoal.Restore();
        applied=0;
        if (workshop.ChartRank>0) TryActivatePool(game, workshop.ChartRank);
        return false;
    }

    private bool TryActivatePool(GameManager game, int rank)
    {
        try
        {
            var p=game.Player.transform.position;
            if (!shoal.TryStage(game,new Vector2(p.x,p.z),rank)) return false;
            applied=rank;
            WinchCore.Log.Info("[Drowned Ledger] Native chart upgraded: "+shoal.UpgradeName);
            return true;
        }
        catch(Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Native chart unchanged: "+ex.GetType().Name);
            return false;
        }
    }
}
#endif
