#if LAST_LIGHT_TERRAIN_DEV
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// An explicit player Escape in our own conversation is always a cancel,
// never a purchase or a test click. Stock dialogue retains its own bindings.
internal sealed class LastLightWorkshopExit : MonoBehaviour
{
    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        var runner=GameManager.Instance?.DialogueRunner;
        if (runner==null || !runner.Dialogue.IsActive ||
            runner.CurrentNodeName!="DrownedLedger_LastLightChartDesk" ||
            !IslandBerthCheck.AtLastLight(GameManager.Instance)) return;
        NativeChartDesk.CancelPending(runner);
        runner.Stop();
        WinchCore.Log.Info("[Drowned Ledger] Player closed the Last Light workshop with Escape.");
    }
}
#endif
