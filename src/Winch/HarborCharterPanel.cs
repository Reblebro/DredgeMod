using System;
using UnityEngine;
using Winch.Core;
using Winch.Core.API;

namespace DrownedLedger;

// The charter reacts to the real catch event, never the current inventory.
// Scoring is session-only and never touches the stock economy or saves.
public sealed class HarborCharterPanel : MonoBehaviour
{
    private readonly HarborCharter charter = new HarborCharter();
    private Func<DlcGate> gate;
    private bool show, hooked;
    private string status = "";

    internal void Bind(Func<DlcGate> check)
    {
        if (hooked) return;
        gate = check;
        DredgeEvent.OnFishCaught += OnFishCaught;
        hooked = true;
    }
    internal void Stop()
    {
        if (hooked) DredgeEvent.OnFishCaught -= OnFishCaught;
        hooked = false;
        gate = null;
        show = false;
    }
    private void OnDestroy() => Stop();

    private void Update()
    {
        if (gate == null || !Input.GetKeyDown(KeyCode.F5)) return;
        if (!gate().Open) { show = false; return; }
        if (!charter.Started || (charter.Complete && Input.GetKey(KeyCode.LeftShift)))
        {
            charter.Start();
            status = "Land three different fish. The ones already on board do not count.";
            show = true;
        }
        else show = !show;
    }

    private void OnFishCaught(SpatialItemInstance item)
    {
        if (gate == null || !charter.Started || charter.Complete || item == null ||
            string.IsNullOrWhiteSpace(item.id) || !gate().Open) return;
        var game = GameManager.Instance;
        if (game == null || game.ItemManager == null ||
            game.ItemManager.GetItemDataById<FishItemData>(item.id) == null ||
            !charter.Catch(item.id)) return;
        status = charter.Complete ? "HARBOR ACE · all five fish landed." :
            charter.Landed == HarborCharter.FirstGoal ? "Mixed Catch complete. Bonus: land two more kinds." :
            "New fish added to the charter.";
        WinchCore.Log.Info("[Drowned Ledger] Harbor charter: " + charter.Landed + "/" + charter.Goal);
    }

    private void OnGUI()
    {
        if (!show) return;
        float width = Mathf.Min(465f, Screen.width - 32f);
        if (width < 260f) return;
        float top = Mathf.Max(12f, Screen.height - 230f);
        GUI.Box(new Rect(16, top, width, 100), "Last Light · Harbor Charter");
        GUI.Label(new Rect(28, top + 22, width - 24, 21),
            (charter.Landed < HarborCharter.FirstGoal ? "Mixed Catch" : "Harbor Ace") +
            $"   {charter.Landed}/{charter.Goal} different fish");
        GUI.Label(new Rect(28, top + 44, width - 24, 21), status);
        GUI.Label(new Rect(28, top + 67, width - 24, 21),
            charter.Complete ? "F5 hide · Left Shift+F5 replay" : "F5 hide/show · no timer · sell normally");
    }
}
