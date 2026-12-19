#if LAST_LIGHT_TERRAIN_DEV
using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using Winch.Core;
using Winch.Util;

namespace DrownedLedger;

// DREDGE's native destination UI reads the Unity Strings table directly.
// Ensure our labels exist there, not only in Winch's missing-text fallback.
internal sealed class LastLightDockStrings : MonoBehaviour
{
    private static readonly string[] Labels = {
        "fish-counter.name", "traveling-merchant.name", "hull-upgrades.name", "chart-desk.name"
    };
    private const string Prefix = "omnivareth.drownedledger.lastlight.";
    private int revision;
    internal static bool Ready { get; private set; }

    internal static void StartBeforeDockLoad()
    {
        var host = new GameObject("Drowned Ledger | early dock labels");
        DontDestroyOnLoad(host);
        host.AddComponent<LastLightDockStrings>();
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += Refresh;
        Refresh(null);
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= Refresh;
        revision++;
        StopAllCoroutines();
    }

    private void Refresh(Locale locale)
    {
        Ready = false;
        StartCoroutine(Populate(locale, ++revision));
    }

    private IEnumerator Populate(Locale locale, int current)
    {
        var initialization = LocalizationSettings.InitializationOperation;
        yield return initialization;
        if (current != revision) yield break;
        locale = locale ?? LocalizationSettings.SelectedLocale;
        if (locale == null) yield break;

        var load = LocalizationSettings.StringDatabase.GetTableAsync(LanguageManager.STRING_TABLE, locale);
        yield return load;
        if (current != revision || !load.IsValid() || load.Result == null) yield break;

        int resolved = 0;
        foreach (var suffix in Labels)
        {
            var key = Prefix + suffix;
            var value = LocalizationUtil.GetLocalizedString(locale.Identifier.Code, key)
                ?? LocalizationUtil.GetLocalizedString("en", key);
            if (string.IsNullOrWhiteSpace(value)) continue;
            if (load.Result.GetEntry(key) == null) load.Result.AddEntry(key, value);
            // Verify through the same public API Winch's destination converter uses,
            // not by counting rows in the table that the UI may not resolve.
            var reference = LocalizationUtil.CreateStringsReference(key);
            var text = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(
                reference.TableReference, reference.TableEntryReference, locale);
            yield return text;
            if (current != revision) yield break;
            if (text.IsValid() && text.Result == value) resolved++;
        }
        Ready = resolved == Labels.Length;
        WinchCore.Log.Info($"[Drowned Ledger] Last Light native title lookup resolved: {resolved}/{Labels.Length}.");
    }
}
#endif
