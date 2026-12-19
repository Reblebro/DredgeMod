#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using HarmonyLib;
using Winch.Core;
using Yarn;
using Yarn.Unity;

namespace DrownedLedger;

// Only our own, authored Yarn lines need this compatibility bridge.
// Vanilla dialogue, other mods, and actual player choices stay untouched.
internal static class NativeWorkshopLineBridge
{
    private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);
    private static Dictionary<string,string> lines;
    internal static void Install()
    {
        lines=LastLightDockStrings.ReadWorkshopLines();
        if (lines==null) return;
        var harmony=new Harmony("omnivareth.drownedledger.workshop-lines");
        harmony.Patch(AccessTools.Method(typeof(DredgeLocalizedLineProvider),"GetLocalizedLine"),
            postfix:new HarmonyMethod(typeof(NativeWorkshopLineBridge),nameof(Resolve)));
        harmony.Patch(AccessTools.Method(typeof(DredgeDialogueRunner),"StartDialogue",new[]{typeof(string)}),
            prefix:new HarmonyMethod(typeof(NativeWorkshopLineBridge),nameof(TrackStart)));
        WinchCore.Log.Info("[Drowned Ledger] Scoped workshop line bridge installed.");
    }

    private static void TrackStart(string __0)
    {
        if (__0!="DrownedLedger_LastLightChartDesk") return;
        WinchCore.Log.Info("[Drowned Ledger] Player opened the Last Light workshop dialogue.");
    }

    private static void Resolve(Line __0,ref LocalizedLine __result)
    {
        if (__0.ID==null || !__0.ID.StartsWith("line:dlchart",StringComparison.Ordinal) ||
            lines==null || !lines.TryGetValue(__0.ID,out var raw) || string.IsNullOrWhiteSpace(raw)) return;
        __result=__result??new LocalizedLine();
        var locale=UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale?.Identifier.Code;
        if (string.IsNullOrWhiteSpace(__result.RawText) || __result.RawText.Contains("No translation found") ||
            locale==null || locale.StartsWith("en",StringComparison.OrdinalIgnoreCase))
            __result.RawText=raw;
        __result.TextID=__0.ID;
        __result.Substitutions=__0.Substitutions??Array.Empty<string>();
        if (Seen.Add(__0.ID))
            WinchCore.Log.Info("[Drowned Ledger] Native workshop presented authored line "+__0.ID+".");
    }
}
#endif
