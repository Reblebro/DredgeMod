#if LAST_LIGHT_TERRAIN_DEV
using System.Runtime.CompilerServices;
using UnityEngine;
using Winch.Core.API;

namespace DrownedLedger;

// Use the existing merchant's dialogue UI, not input interception or a global
// replacement of her dialogue. Each runner gets one narrowly scoped command.
internal static class NativeChartDesk
{
    private const string Node = "DrownedLedger_LastLightChartDesk";
    internal static bool IsWorkshop(string node) => node == Node;
    private static readonly ConditionalWeakTable<DredgeDialogueRunner, object> Registered = new();
    private static readonly ConditionalWeakTable<DredgeDialogueRunner, EngineOfferPermit<NativeEngineBench.Offer>>
        Offers = new();
    private static readonly ConditionalWeakTable<CatchWorkshopPanel, object> FaultedBenches = new();
    internal static CatchWorkshopPanel Panel { private get; set; }
    internal static NativeShoalProgression Progression { private get; set; }

    internal static void CancelPending(DredgeDialogueRunner runner)
    {
        if (Offers.TryGetValue(runner,out var pending)) pending.Clear();
    }

    internal static void Install()
    {
        LastLightWorkshopExit.Install();
        try { LastLightVisualUi.Install(); }
        catch (System.Exception ex) { LastLightWorkshopExit.Report("Presentation unavailable: "+ex.GetType().Name); }
        try { NativeWorkshopLineBridge.Install(); }
        catch (System.Exception ex) { Winch.Core.WinchCore.Log.Warn("[Drowned Ledger] Workshop bridge unavailable: "+ex.GetType().Name); }
        DredgeEvent.OnDialogueRunnerLoaded += Register;
        foreach (var runner in Resources.FindObjectsOfTypeAll<DredgeDialogueRunner>())
            if (runner && runner.gameObject.scene.IsValid() && runner.gameObject.scene.isLoaded)
                Register(runner);
    }

    private static void Register(DredgeDialogueRunner runner)
    {
        if (!runner || Registered.TryGetValue(runner, out _)) return;
        runner.AddCommandHandler<string>("DrownedLedgerChart", action => Handle(runner, action));
        Registered.Add(runner, new object());
    }

    private static void Handle(DredgeDialogueRunner runner, string action)
    {
        if (runner.CurrentNodeName != Node || runner.VariableStorage == null) return;
        var panel = Panel;
        bool ready = LastLightWorkshopExit.Available && LastLightDockStrings.WorkshopReady &&
            panel != null && panel.CanUseNativeChartDesk() && Progression?.BasinUnavailable!=true;
        bool basin=Progression?.IsBasin==true;
        var store = runner.VariableStorage;
        store.SetValue("$dl_chart_ready", ready);
        store.SetValue("$dl_basin_chart",basin);
        var wallet = GameManager.Instance?.SaveData;
        decimal before = wallet?.Funds ?? 0m;
        int outcome = ready ? panel.UseNativeChartDesk(action, before,
            (tier,cost) => Progression != null && Progression.TryPurchase(tier,cost),basin) : 0;
        if (outcome == 2 || outcome == 3 || outcome == 9)
        {
            try { GameEvents.Instance.TriggerPlayerFundsChanged(wallet.Funds, wallet.Funds - before); }
            catch (System.Exception ex) { Winch.Core.WinchCore.Log.Warn("[Drowned Ledger] Funds display unavailable: " + ex.GetType().Name); }
        }
        var ledger = ready ? panel.Workshop : null;
        store.SetValue("$dl_chart_rank", (float)(ledger?.ChartRank ?? 0));
        var next=BasinChartTier.Get((ledger?.ChartRank ?? 0)+1);
        var current=BasinChartTier.Get(ledger?.ChartRank ?? 0);
        store.SetValue("$dl_chart_current",current?.Preview ?? "");
        store.SetValue("$dl_chart_next", basin ? next==null ? "The Basin charts are complete." :
            $"Next chart: ${next.Price:0}. {next.Preview}" : (ledger?.ChartRank ?? 0) switch
        {
            0 => "Brassfin, $58 base value, day or night. Bring a coastal rod.",
            1 => "Lamplight Eel by day ($70) or Wake Eel by night ($72), base values. Bring a coastal rod.",
            _ => "The eel grounds are fully charted."
        });
        store.SetValue("$dl_chart_credits", ledger?.Credits.ToString() ?? "0");
        store.SetValue("$dl_chart_pending", ledger?.Pending.ToString() ?? "0");
        store.SetValue("$dl_chart_funds", (wallet?.Funds ?? 0m).ToString("0.00"));
        store.SetValue("$dl_chart_slots", (ledger?.Capacity ?? 0).ToString());
        store.SetValue("$dl_chart_box_cost", ledger?.BoxCost.ToString() ?? "0");
        store.SetValue("$dl_chart_tray_cost", ledger?.SpareCost.ToString() ?? "0");
        store.SetValue("$dl_chart_merge_cost", ledger?.MergeCost.ToString() ?? "0");
        store.SetValue("$dl_chart_has_spare", ledger?.OwnsSpare ?? false);
        var permit=Offers.GetValue(runner,_=>new EngineOfferPermit<NativeEngineBench.Offer>());
        bool canConfirm=false;
        bool pilot=ready &&
#if !LAST_LIGHT_PLAYER
            System.Environment.GetEnvironmentVariable("DROWNED_LEDGER_ENGINE_MERGE_TRIAL")=="1" &&
#endif
            !FaultedBenches.TryGetValue(panel,out _);
        if (ready && action=="inspect-engines")
        {
            permit.Clear();
            string message;
            try
            {
                message=NativeEngineBench.Inspect(GameManager.Instance,out var offer);
                canConfirm=pilot && offer!=null && ledger.Credits>=offer.Quote.Price;
                if (canConfirm) permit.Set(offer,panel,Time.realtimeSinceStartup);
                else if (pilot && offer!=null)
                    message+=" You're "+(offer.Quote.Price-ledger.Credits).ToString()+" report credits short.";
                else if (offer!=null)
                    message+=" This bench can quote the job, but isn't taking commissions on this voyage.";
            }
            catch (System.Exception ex)
            {
                permit.Clear();
                canConfirm=false;
                message="I can't inspect your storage just now. Nothing was changed.";
                LastLightWorkshopExit.Report("engine inspection failed: " + ex.GetType().Name);
            }
            store.SetValue("$dl_engine_quote",message);
            outcome=7;
        }
        else if (action=="confirm-engine")
        {
            var offer=permit.Take(panel,Time.realtimeSinceStartup);
            var game=GameManager.Instance;
            var result=EngineSwapResult.Unchanged;
            if (pilot && offer!=null && ReferenceEquals(offer.Storage,game?.SaveData?.Storage))
            {
                var beforeCredits=ledger.Credits;
                try { result=NativeEngineStorageSwap.TryApply(game,ledger,offer.Quote,offer.Primary,offer.Donor,offer.Ranked); }
                catch (System.Exception) { result=EngineSwapResult.RestoreFailed; }
                LastLightWorkshopExit.Report($"merge={result}, donor slots={offer.Quote.Primary.Id}/{offer.Quote.Donor.Id}, " +
                    $"result={offer.Ranked.id}, credits={beforeCredits}->{ledger.Credits}");
            }
            if (result==EngineSwapResult.RestoreFailed)
            {
                FaultedBenches.GetValue(panel,_=>new object());
                Winch.Core.WinchCore.Log.Error("[Drowned Ledger] Engine bench closed: storage rollback could not be verified.");
            }
            string message=result==EngineSwapResult.Swapped ? "Done. The upgraded engine is in the first one's storage slot." :
                result==EngineSwapResult.Restored ? "It wouldn't fit. Both engines are back in storage, and I didn't charge you." :
                result==EngineSwapResult.RestoreFailed ? "I can't confirm both engines are back. Leave without saving and restore the voyage backup." :
                "That quote is no longer available. I didn't charge you.";
            store.SetValue("$dl_engine_quote",message);
            outcome=8;
        }
        else permit.Clear();
        store.SetValue("$dl_engine_confirm_ready",canConfirm);
        store.SetValue("$dl_chart_outcome", (float)outcome);
        LastLightWorkshopExit.Report($"action={action}, ready={ready}, outcome={outcome}, confirm={canConfirm}");
    }
}
#endif
