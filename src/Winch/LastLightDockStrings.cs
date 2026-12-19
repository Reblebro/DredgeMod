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
    private static readonly string[] Destinations = {
        "fish-counter", "traveling-merchant", "hull-upgrades", "chart-desk"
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
        foreach (var destination in Destinations)
        {
            var nativeKey = Prefix + destination;
            var titleKey = nativeKey + ".name";
            var value = LocalizationUtil.GetLocalizedString(locale.Identifier.Code, titleKey)
                ?? LocalizationUtil.GetLocalizedString("en", titleKey);
            if (string.IsNullOrWhiteSpace(value)) continue;
            // DestinationButton.Init asks for BaseDestination.Id, not
            // BaseDestination.TitleKey. Other game text uses the latter.
            foreach (var key in new[] { nativeKey, titleKey })
            {
                if (load.Result.GetEntry(key) == null) load.Result.AddEntry(key, value);
                var reference = LocalizationUtil.CreateStringsReference(key);
                var text = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(
                    reference.TableReference, reference.TableEntryReference, locale);
                yield return text;
                if (current != revision) yield break;
                if (text.IsValid() && text.Result == value) resolved++;
            }
        }
        int required = 2 * Destinations.Length;
        Ready = resolved == required;
        WinchCore.Log.Info($"[Drowned Ledger] Last Light native destination ID and title lookups resolved: {resolved}/{required}.");
    }
}
#endif
