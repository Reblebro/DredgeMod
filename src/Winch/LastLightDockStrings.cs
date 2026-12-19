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

    private void Refresh(Locale locale) => StartCoroutine(Populate(locale, ++revision));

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
            if (load.Result.GetEntry(key) != null) resolved++;
            else if (!string.IsNullOrWhiteSpace(value) && load.Result.AddEntry(key, value) != null) resolved++;
        }
        WinchCore.Log.Info($"[Drowned Ledger] Last Light dock labels ready: {resolved}/{Labels.Length}.");
    }
}
#endif
