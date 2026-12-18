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
        hooked = visible = started = false;
        gate = null;
    }
    private void OnDestroy() => Stop();

    private void Update()
    {
        if (gate == null || !Input.GetKeyDown(KeyCode.F4)) return;
        if (!gate().Open) { visible = false; return; }
        visible = !visible;
        started = true;
    }

    private void FishCaught(SpatialItemInstance item)
    {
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

    private void OnGUI()
    {
        if (!visible || gate == null) return;
        float width = Mathf.Min(Screen.width - 32f, 510f);
        if (width < 280f) return;
        GUILayout.BeginArea(new Rect(16, 28, width, 258), GUI.skin.box);
        GUILayout.Label("LAST LIGHT · Catch Workshop · F4 hide");
        GUILayout.Label($"Credits {workshop.Credits}     Reports {workshop.Count}/{workshop.Capacity}     Pending {workshop.Pending}");
        GUILayout.Label($"Log Box +{workshop.BoxRank}     Sorting Tray +{workshop.TrayRank} · {workshop.YieldMultiplier:P0} yield");
        GUILayout.Label("Dock to turn in reports or use the workshop. Progress is session-only.");

        bool before = GUI.enabled;
        bool docked = Docked();
        GUI.enabled = before && docked && workshop.Count > 0;
        if (GUILayout.Button("Turn in catch report") && gate().Open && workshop.TurnIn(Docked()))
            status = "Credits collected. Sell your actual fish normally.";
        GUI.enabled = before && docked && workshop.Credits >= workshop.BoxCost;
        if (GUILayout.Button($"Improve Log Box · {workshop.BoxCost} credits") && gate().Open && workshop.BuyBoxUpgrade(Docked()))
            status = "You can log three more fish per trip.";
        GUI.enabled = before && docked && !workshop.OwnsSpare && workshop.Credits >= workshop.SpareCost;
        if (GUILayout.Button($"Buy matching spare tray · {workshop.SpareCost} credits") && gate().Open && workshop.BuySpare(Docked()))
            status = "Spare ready. Merge it to raise future report credits.";
        GUI.enabled = before && docked && workshop.OwnsSpare && workshop.Credits >= workshop.MergeCost;
        if (GUILayout.Button($"Merge tray and spare · {workshop.MergeCost} credits") && gate().Open && workshop.MergeTray(Docked()))
            status = "Tray merged. Your next fish reports earn more.";
        GUI.enabled = before;
        GUILayout.Label(status);
        GUILayout.EndArea();
    }
}
