using System;
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// This first runtime slice is read-only. It proves where DLC ownership is
// checked and gives us actual coordinates for locating a safe Last Light dock.
public static class WinchAdapter
{
    private static bool initialized;
    private static GameObject sessionRoot;
    private static bool active;
    private static SurveyMarks survey;
    private static TowTelemetry towTelemetry;
    private static SailSurvey sailSurvey;
    private static HarborSoundings soundings;
    private static HarborCharterPanel charter;
    private static CatchWorkshopPanel catchWorkshop;
    private static TravelingMerchantLedger merchant;
#if LAST_LIGHT_TERRAIN_DEV
    private static LastLightTerrainPreview terrainPreview;
    private static IslandCircuitPanel circuit;
    private static WorkshopSave rehearsalSave;
    private static NativeShoalProgression nativeShoal;
    private static NativeLastLightLandfall nativeLandfall;
#endif
    private static CatalogInspection inspection;

    public static void Initialize()
    {
        if (initialized) return;
#if LAST_LIGHT_TERRAIN_DEV
#if LAST_LIGHT_PLAYER
        if (System.IO.File.Exists(System.IO.Path.Combine(Paths.GameRootPath, BerthSaveIdentity.Marker)))
#else
        // Only the separate berth rehearsal opts into mod progress writes.
        if (Environment.GetEnvironmentVariable("DROWNED_LEDGER_BERTH_REHEARSAL") == "1")
#endif
        {
            NativeChartDesk.Install();
            if (System.IO.File.Exists(System.IO.Path.Combine(Paths.GameRootPath, ".drowned-ledger-island-visit")))
                LastLightDockStrings.StartBeforeDockLoad();
            // Winch starts the mod before title setup. If the native save
            // strategy is not available yet, try again at the startable event.
            if (!TryRegisterRehearsal() && ApplicationEvents.Instance != null)
                ApplicationEvents.Instance.OnGameStartable += RegisterWhenStartable;
        }
#endif
#if LAST_LIGHT_TERRAIN_DEV && !LAST_LIGHT_PLAYER
        if (Environment.GetEnvironmentVariable("DROWNED_LEDGER_TEST_RESUME")=="1" &&
            (System.IO.File.Exists(System.IO.Path.Combine(Paths.GameRootPath,".drowned-ledger-scout-only")) ||
             System.IO.File.Exists(System.IO.Path.Combine(Paths.GameRootPath,".drowned-ledger-island-visit"))))
            new GameObject("Drowned Ledger | private scout resume").AddComponent<PrivateScoutResume>();
#endif
        GameManager.Instance.OnGameStarted += OnGameStarted;
        GameManager.Instance.OnGameEnded += OnGameEnded;
        initialized = true;
        WinchCore.Log.Info("[Drowned Ledger] Initialized; waiting for a game session.");
    }

#if LAST_LIGHT_TERRAIN_DEV
    private static void RegisterWhenStartable()
    {
        ApplicationEvents.Instance.OnGameStartable -= RegisterWhenStartable;
        if (!TryRegisterRehearsal())
            WinchCore.Log.Warn("[Drowned Ledger] Copied save path not witnessed; native chart, shore and ledger stayed disabled.");
    }

    private static bool TryRegisterRehearsal()
    {
        try
        {
            if (!BerthSaveWitness.MatchesActiveGame()) return false;
            var participant = new WorkshopSave();
            Winch.Util.SaveUtil.RegisterDataParticipant(participant);
            rehearsalSave = participant;
            WinchCore.Log.Info("[Drowned Ledger] Native save strategy matched the staged copy markers.");
            return true;
        }
        catch (Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Workshop saving disabled: " + ex.GetType().Name);
            return false;
        }
    }
#endif

    private static Entitlement Map(Dlc dlc)
    {
        switch (dlc)
        {
            case Dlc.BlackstoneKey: return Entitlement.DELUXE;
            case Dlc.PaleReach: return Entitlement.DLC_1;
            case Dlc.IronRig: return Entitlement.DLC_2;
            default: throw new ArgumentOutOfRangeException(nameof(dlc));
        }
    }

    private static DlcGate CheckStore()
    {
        return DlcGate.Check(dlc => {
            var game = GameManager.Instance;
            if (game == null || game.EntitlementManager == null) return EntitlementStatus.Unknown;
            return game.EntitlementManager.GetHasEntitlement(Map(dlc)) ? EntitlementStatus.Owned : EntitlementStatus.NotOwned;
        });
    }

    private static void OnGameStarted()
    {
        OnGameEnded();
        var gate = CheckStore();
#if LAST_LIGHT_PLAYER
        if (!gate.Open || rehearsalSave == null || !BerthSaveWitness.MatchesActiveGame())
        {
            IslandBerthCheck.HideUnavailableBerth();
            WinchCore.Log.Warn("[Drowned Ledger] Last Light inactive. " + (gate.Open ? "Copied save path unavailable." : gate.Reason));
            return;
        }
        var host = sessionRoot = new GameObject("Drowned Ledger | Last Light");
        catchWorkshop = host.AddComponent<CatchWorkshopPanel>();
        if (!rehearsalSave.Attach(catchWorkshop.Workshop, CheckStore))
        {
            WinchCore.Log.Warn("[Drowned Ledger] The charter desk cannot write to this profile. Existing workshop progress was kept.");
            return;
        }
        LastLightWorkshopExit.Report("DLC ownership verified: Blackstone Key, The Pale Reach, The Iron Rig.");
        try { StellarBasinSurvey.Record(GameManager.Instance); }
        catch (Exception ex) { LastLightWorkshopExit.Report("Stellar Basin survey unavailable: "+ex.GetType().Name); }
        catchWorkshop.Bind(CheckStore);
        catchWorkshop.EnableNativeShoalLedger();
        nativeShoal = host.AddComponent<NativeShoalProgression>();
        nativeShoal.Bind(catchWorkshop.Workshop, CheckStore);
        NativeChartDesk.Panel = catchWorkshop;
        NativeChartDesk.Progression = nativeShoal;
        nativeLandfall = host.AddComponent<NativeLastLightLandfall>();
        nativeLandfall.Bind(CheckStore, true);
#else
        if (!gate.Open)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Survey inactive. " + gate.Reason);
            return;
        }
        var obj = sessionRoot = new GameObject("Drowned Ledger | read-only survey");
        survey = obj.AddComponent<SurveyMarks>();
        towTelemetry = obj.AddComponent<TowTelemetry>();
        towTelemetry.Bind(CheckStore);
        sailSurvey = obj.AddComponent<SailSurvey>();
        sailSurvey.Bind(CheckStore);
        inspection = obj.AddComponent<CatalogInspection>();
        inspection.Bind(CheckStore);
        charter = obj.AddComponent<HarborCharterPanel>();
        charter.Bind(CheckStore);
        catchWorkshop = obj.AddComponent<CatchWorkshopPanel>();
        catchWorkshop.Bind(CheckStore);
#if LAST_LIGHT_TERRAIN_DEV
        if (rehearsalSave != null)
        {
            bool saveAttached = rehearsalSave.Attach(catchWorkshop.Workshop, CheckStore);
            catchWorkshop.ReportSaveMode(saveAttached);
            if (saveAttached && Environment.GetEnvironmentVariable("DROWNED_LEDGER_RANKED_SHOAL") == "1")
            {
                nativeShoal = obj.AddComponent<NativeShoalProgression>();
                nativeShoal.Bind(catchWorkshop.Workshop, CheckStore);
                catchWorkshop.EnableNativeShoalLedger();
                NativeChartDesk.Panel = catchWorkshop;
                NativeChartDesk.Progression = nativeShoal;
            }
        }
#endif
#if LAST_LIGHT_TERRAIN_DEV
        // A private native island visit uses the real dock and shoal, never
        // the old offshore circuit or the pointer back to a stock pontoon.
        var nativeVisit = System.IO.File.Exists(System.IO.Path.Combine(
            Paths.GameRootPath, ".drowned-ledger-island-visit"));
        if (!nativeVisit)
#endif
        {
            merchant = obj.AddComponent<TravelingMerchantLedger>();
            merchant.Bind(CheckStore);
        }
        soundings = obj.AddComponent<HarborSoundings>();
        soundings.Bind(CheckStore, catchWorkshop.Workshop);
#if LAST_LIGHT_TERRAIN_DEV
        bool scoutFlag = Environment.GetEnvironmentVariable("DROWNED_LEDGER_AUTO_BERTH") == "1";
        bool scoutCopy = false;
        try { scoutCopy = BerthSaveWitness.MatchesActiveGame(); }
        catch (Exception ex) { WinchCore.Log.Warn("[Drowned Ledger] Scout save proof unavailable: "+ex.GetType().Name); }
        // This scout is read-only and still requires a marker staged next
        // to the copied game. Keep save writes behind the stronger native
        // slot witness; an unavailable save strategy must not block probes.
        bool scoutMarker = System.IO.File.Exists(System.IO.Path.Combine(
            Paths.GameRootPath, ".drowned-ledger-scout-only"));
        if (scoutCopy && Environment.GetEnvironmentVariable("DROWNED_LEDGER_BERTH_REHEARSAL")=="1" &&
            Environment.GetEnvironmentVariable("DROWNED_LEDGER_BERTH_TERRAIN")=="1")
        {
            nativeLandfall = obj.AddComponent<NativeLastLightLandfall>();
            nativeLandfall.Bind(CheckStore,
                Environment.GetEnvironmentVariable("DROWNED_LEDGER_BERTH_COLLISION") == "1");
        }
        if (scoutMarker && scoutFlag)
            obj.AddComponent<AutomaticBerthSearch>().Bind(CheckStore);
        if (scoutMarker && !scoutCopy)
            WinchCore.Log.Info("[Drowned Ledger] Read-only scout only; no save writes enabled.");
        WinchCore.Log.Info($"[Drowned Ledger] Auto berth activation: launch flag={scoutFlag}, private profile={scoutCopy}.");
        terrainPreview = obj.AddComponent<LastLightTerrainPreview>();
        terrainPreview.TryMount();
        if (!nativeVisit && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DROWNED_LEDGER_TERRAIN_PREVIEW")))
        {
            circuit = obj.AddComponent<IslandCircuitPanel>();
            circuit.Bind(CheckStore, catchWorkshop.QueueIslandBonus, catchWorkshop.Workshop, nativeShoal == null);
        }
#endif
        active = true;
        WinchCore.Log.Info("[Drowned Ledger] All three gameplay DLC entitlements verified. F7 toggles the read-only sail trace; F8 marks a coordinate; F9 toggles the read-only Tow Lab; F6 lists nearby stock harvest spots; F5 opens the Harbor Charter; F4 opens the Catch Workshop.");
#endif
    }

    private static void OnGameEnded()
    {
        active = false;
        if (merchant != null) merchant.Stop();
        merchant = null;
        if (catchWorkshop != null) catchWorkshop.Stop();
        catchWorkshop = null;
#if LAST_LIGHT_TERRAIN_DEV
        LastLightWorkshopExit.EndSession();
        NativeChartDesk.Panel = null;
        NativeChartDesk.Progression = null;
        if (nativeLandfall != null) nativeLandfall.Stop();
        nativeLandfall = null;
        if (nativeShoal != null) nativeShoal.Stop();
        nativeShoal = null;
        if (terrainPreview != null) terrainPreview.Stop();
        terrainPreview = null;
        if (circuit != null) circuit.Stop();
        circuit = null;
#endif
        if (charter != null) charter.Stop();
        charter = null;
        if (soundings != null) soundings.Stop();
        soundings = null;
        if (towTelemetry != null) towTelemetry.Stop();
        towTelemetry = null;
        if (sailSurvey != null) sailSurvey.Stop();
        sailSurvey = null;
        if (inspection != null) inspection.Stop();
        inspection = null;
        if (sessionRoot != null) UnityEngine.Object.Destroy(sessionRoot);
        sessionRoot = null;
        survey = null;
    }

    public sealed class SurveyMarks : MonoBehaviour
    {
        private int mark;
        private void Update()
        {
            if (!active || survey != this || !Input.GetKeyDown(KeyCode.F8)) return;
            var gate = CheckStore();
            if (!gate.Open)
            {
                WinchCore.Log.Warn("[Drowned Ledger] Survey mark refused. " + gate.Reason);
                return;
            }
            var player = GameManager.Instance.Player;
            if (player == null) return;
            var p = player.transform.position;
            if (float.IsNaN(p.x) || float.IsInfinity(p.x) ||
                float.IsNaN(p.y) || float.IsInfinity(p.y) ||
                float.IsNaN(p.z) || float.IsInfinity(p.z)) return;
            WinchCore.Log.Info(FormattableString.Invariant(
                $"[Drowned Ledger] Survey {++mark}: x={p.x:F2} y={p.y:F2} z={p.z:F2}"));
        }
    }
}
