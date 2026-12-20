using System;
using UnityEngine;
using Winch.Core;
using Winch.Core.API;

namespace DrownedLedger;

public sealed class CatchWorkshopPanel : MonoBehaviour
{
    private readonly CatchWorkshop workshop = new CatchWorkshop();
    private Func<DlcGate> gate;
    private bool visible, started, hooked;
    private string status = "";
    private bool savesLedger;
#if LAST_LIGHT_TERRAIN_DEV
    private bool nativeShoalLedger;
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<SpatialItemInstance, object>
        journaled = new System.Runtime.CompilerServices.ConditionalWeakTable<SpatialItemInstance, object>();

    internal void EnableNativeShoalLedger()
    {
        if (nativeShoalLedger) return;
        nativeShoalLedger = true;
        DredgeEvent.OnPOIHarvested += JournalShoalCatch;
    }

    private void JournalShoalCatch(HarvestPOI poi, SpatialItemInstance item)
    {
        if (gate == null || !gate().Open || !RankedFishingGround.IsOwnCatch(poi,item) ||
            journaled.TryGetValue(item,out _)) return;
        var game = GameManager.Instance;
        var fish = game?.ItemManager?.GetItemDataById<FishItemData>(item.id);
        if (fish == null || !ReferenceEquals(fish,Winch.Util.ItemUtil.GetModdedItemData(item.id)) ||
            !workshop.RecordFish(fish.value)) return;
        journaled.Add(item,new object());
        status = "Last Light catch recorded. Sell the fish normally or keep it.";
        LastLightWorkshopExit.Report($"catch={item.id}, base value={fish.value}, pending={workshop.Pending}");
    }
#endif

    internal void Bind(Func<DlcGate> check)
    {
        if (hooked) return;
        gate = check;
        DredgeEvent.OnFishCaught += FishCaught;
        hooked = true;
    }
    internal void Stop()
    {
        if (hooked) DredgeEvent.OnFishCaught -= FishCaught;
#if LAST_LIGHT_TERRAIN_DEV
        if (nativeShoalLedger) DredgeEvent.OnPOIHarvested -= JournalShoalCatch;
        nativeShoalLedger = false;
#endif
        hooked = visible = started = false;
        gate = null;
    }
    private void OnDestroy() => Stop();
    internal CatchWorkshop Workshop => workshop;
    internal void ReportSaveMode(bool enabled)
    {
        savesLedger = enabled;
        if (!enabled) status = "Workshop save unavailable. Existing progress was not replaced.";
    }
    internal void QueueIslandBonus(int port) => workshop.StagePortBonus(port);

#if !LAST_LIGHT_PLAYER
    private void Update()
    {
        if (gate == null || !Input.GetKeyDown(KeyCode.F4)) return;
        if (!gate().Open) { visible = false; return; }
        visible = !visible;
        started = true;
    }
#endif

    private void FishCaught(SpatialItemInstance item)
    {
#if LAST_LIGHT_TERRAIN_DEV
        if (nativeShoalLedger) return; // Native POI event owns this catch; never count it twice.
#endif
        if (!started || gate == null || item == null || string.IsNullOrWhiteSpace(item.id) || !gate().Open) return;
        var manager = GameManager.Instance;
        var fish = manager == null || manager.ItemManager == null ? null :
            manager.ItemManager.GetItemDataById<FishItemData>(item.id);
        if (fish == null || !workshop.RecordFish(fish.value)) return;
        status = workshop.Count == workshop.Capacity
            ? "Log full. Dock and turn it in before the next trip."
            : "Fish logged. Your catch stays in your hold.";
    }

    private static bool Docked()
    {
        var game = GameManager.Instance;
        return game != null && game.Player != null && game.Player.IsDocked;
    }

#if LAST_LIGHT_TERRAIN_DEV
    internal bool CanUseNativeChartDesk() => nativeShoalLedger && gate != null && gate().Open &&
        IslandBerthCheck.AtLastLight(GameManager.Instance) && BerthSaveWitness.MatchesActiveGame();

    internal int UseNativeChartDesk(string action, decimal funds, Func<int,decimal,bool> purchase) =>
        NativeChartActions.Apply(workshop, CanUseNativeChartDesk(), action, funds, purchase);
#endif

    private bool UsesDockChart
    {
        get
        {
#if LAST_LIGHT_TERRAIN_DEV
            return nativeShoalLedger;
#else
            return false;
#endif
        }
    }

    private bool CanStudyChart()
    {
#if LAST_LIGHT_TERRAIN_DEV
        if (nativeShoalLedger) return false; // The native destination owns ranked chart purchases.
#endif
        return Docked();
    }

#if !LAST_LIGHT_PLAYER
    private void OnGUI()
    {
        if (!visible || gate == null) return;
        float width = Mathf.Min(Screen.width - 32f, 510f);
        if (width < 280f) return;
        float height = Mathf.Min(375f, Screen.height-44f);
        if (height < 250f) return;
        HarborLedgerSkin.Begin(new Rect(16, 24, width, height), "LAST LIGHT  /  F4 TO CLOSE", "The Harbor Ledger");
        HarborLedgerSkin.Text($"Workshop credits {workshop.Credits}   ·   Catch log {workshop.Count}/{workshop.Capacity}");
        HarborLedgerSkin.Note($"Pending {workshop.Pending}   ·   Log Box +{workshop.BoxRank}   ·   Sorting Tray +{workshop.TrayRank} ({workshop.YieldMultiplier:P0})");
        GUILayout.Space(5);
        bool docked = Docked() && GUI.enabled;
        if (!UsesDockChart && HarborLedgerSkin.Choice("Turn in the catch ledger", docked && workshop.HasTurnIn) && gate().Open && workshop.TurnIn(Docked()))
            status = "Credits collected. Sell the fish themselves at a fishmonger.";
        if (!UsesDockChart && HarborLedgerSkin.Choice($"Expand log box  ·  {workshop.BoxCost} credits", docked && workshop.Credits >= workshop.BoxCost) &&
            gate().Open && workshop.BuyBoxUpgrade(Docked()))
            status = "Three more fish fit in the log each trip.";
        if (!UsesDockChart && HarborLedgerSkin.Choice($"Buy a spare sorting tray  ·  {workshop.SpareCost} credits", docked && !workshop.OwnsSpare && workshop.Credits >= workshop.SpareCost) &&
            gate().Open && workshop.BuySpare(Docked()))
            status = "Spare ready. Merge at the next opportunity to improve future yield.";
        if (!UsesDockChart && HarborLedgerSkin.Choice($"Merge sorting trays  ·  {workshop.MergeCost} credits", docked && workshop.OwnsSpare && workshop.Credits >= workshop.MergeCost) &&
            gate().Open && workshop.MergeTray(Docked()))
            status = "Trays merged. Future catch reports are worth more.";
        if (UsesDockChart)
        {
            HarborLedgerSkin.Note("File reports, study the shoal, or upgrade the log box and trays at Last Light’s Chart Desk.");
        }
        else if (HarborLedgerSkin.Choice(workshop.ChartRank >= 2 ? "Fishing chart fully studied" :
                 $"Study deeper fishing grounds  ·  {workshop.ChartCost} credits",
                 docked && CanStudyChart() && workshop.ChartRank < 2 && workshop.Credits >= workshop.ChartCost) &&
                 gate().Open && workshop.BuyChartUpgrade(CanStudyChart()))
        {
            status = "Chart improved. F6 now lists farther and more valuable known fish.";
        }
        HarborLedgerSkin.Note(!docked ? "Dock to turn in your log or upgrade." : status);
        HarborLedgerSkin.Note(savesLedger ? "Reports pay workshop credits. Shoal charts use cash at the Chart Desk." :
            "This ledger is for the current voyage. It does not spend your native wallet.");
        HarborLedgerSkin.End();
    }
#endif
}
