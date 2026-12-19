#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// Test runner only. Ask the game's ordinary Continue path once, only after
// the native save strategy verifies the marked disposable profile.
public sealed class PrivateScoutResume : MonoBehaviour
{
    private static readonly FieldInfo Mode = typeof(ContinueOrNewButton).GetField("currentMode",
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private float start, next, readySince = -1;
    private bool nativeVisit;
    private void Awake()
    {
        // Only the disposable process opts in. Do not let it stall when
        // the desktop chat takes focus during the native load transition.
        Application.runInBackground=true;
        start=Time.unscaledTime;
        nativeVisit=File.Exists(Path.Combine(Paths.GameRootPath, ".drowned-ledger-island-visit"));
    }
    private void Update()
    {
        if (Time.unscaledTime-start>100)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Private test Continue expired before native title readiness.");
            Destroy(gameObject);
            return;
        }
        if (Time.unscaledTime-start<6 || Time.unscaledTime<next) return;
        next=Time.unscaledTime+1;
        try
        {
            if (Mode==null || !BerthSaveWitness.MatchesActiveGame()) return;
            if (nativeVisit && !LastLightDockStrings.Ready) return;
            var manager=GameManager.Instance?.SaveManager;
            if (manager==null || !manager.HasAnySaveFiles()) return;
            var targets=UnityEngine.Object.FindObjectsOfType<ContinueOrNewButton>()
                .Where(c=>c!=null && c.isActiveAndEnabled &&
                      string.Equals(Mode.GetValue(c)?.ToString(), "CONTINUE", StringComparison.OrdinalIgnoreCase))
                .Take(2).ToArray();
            if (targets.Length!=1) { readySince=-1; return; }
            if (readySince<0) { readySince=Time.unscaledTime; return; }
            if (Time.unscaledTime-readySince<10) return;
            enabled=false;
            WinchCore.Log.Info("[Drowned Ledger] Verified private scout profile; invoking native Continue for the test.");
            targets[0].OnClick();
            Destroy(gameObject);
        }
        catch(Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Automated test Continue withheld: "+ex.GetType().Name);
            Destroy(gameObject);
        }
    }
}
#endif
