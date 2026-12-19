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
    private static readonly ConditionalWeakTable<DredgeDialogueRunner, object> Registered = new();
    internal static CatchWorkshopPanel Panel { private get; set; }
    internal static NativeShoalProgression Progression { private get; set; }

    internal static void Install()
    {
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
        bool ready = panel != null && panel.CanUseNativeChartDesk();
        var store = runner.VariableStorage;
        store.SetValue("$dl_chart_ready", ready);
        int outcome = ready ? panel.UseNativeChartDesk(action, tier => Progression != null && Progression.TryActivate(tier)) : 0;
        var ledger = ready ? panel.Workshop : null;
        store.SetValue("$dl_chart_rank", (float)(ledger?.ChartRank ?? 0));
        store.SetValue("$dl_chart_credits", ledger?.Credits.ToString() ?? "0");
        store.SetValue("$dl_chart_pending", ledger?.Pending.ToString() ?? "0");
        store.SetValue("$dl_chart_slots", (ledger?.Capacity ?? 0).ToString());
        store.SetValue("$dl_chart_box_cost", ledger?.BoxCost.ToString() ?? "0");
        store.SetValue("$dl_chart_tray_cost", ledger?.SpareCost.ToString() ?? "0");
        store.SetValue("$dl_chart_merge_cost", ledger?.MergeCost.ToString() ?? "0");
        store.SetValue("$dl_chart_has_spare", ledger?.OwnsSpare ?? false);
        if (ready && action=="inspect-engines")
        {
            string message;
            try { message=NativeEngineBench.Inspect(GameManager.Instance); }
            catch (System.Exception) { message="I can't inspect your storage just now. Nothing was changed."; }
            store.SetValue("$dl_engine_quote",message);
            outcome=7;
        }
        store.SetValue("$dl_chart_outcome", (float)outcome);
    }
}
#endif
