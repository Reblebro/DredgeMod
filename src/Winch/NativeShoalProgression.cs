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
    private int applied, candidateRank, attempts;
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
        if (rank==applied || rank<1 || rank>2) return;
        if (candidateRank!=rank) { candidateRank=rank; attempts=0; }
        if (attempts>=8) return;
        var game=GameManager.Instance;
        var player=game?.Player;
        if (player==null || !player.IsDocked) return; // Update gear only while safely berthed.
        attempts++;
        try
        {
            var p=player.transform.position;
            if (!shoal.TryStage(game,new Vector2(p.x,p.z),rank)) return;
            applied=rank;
            WinchCore.Log.Info("[Drowned Ledger] Native chart upgraded: "+shoal.UpgradeName);
        }
        catch(Exception ex)
        { WinchCore.Log.Warn("[Drowned Ledger] Native chart unchanged: "+ex.GetType().Name); }
    }
}
#endif
