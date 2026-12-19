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
    private readonly RankedShoalRestoreWindow restore = new();
    internal void Bind(CatchWorkshop source, Func<DlcGate> ownership)
    { workshop=source; gate=ownership; }
    internal void Stop()
    { gate=null; workshop=null; shoal.Restore(); }
    private void OnDisable() => Stop();

    private void Update()
    {
        if (workshop==null || Time.unscaledTime<next) return;
        next=Time.unscaledTime+2;
        if (!gate().Open) { Stop(); return; }
        int rank=workshop.ChartRank;
        var game=GameManager.Instance;
        if (restore.ShouldAttempt(IslandBerthCheck.AtLastLight(game), rank, shoal.IsApplied ? applied : 0))
            TryActivatePool(game, rank);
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
