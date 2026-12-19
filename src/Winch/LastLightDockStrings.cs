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
    private static readonly (string Id, string English)[] Labels = {
        ("berth", "Last Light"),
        ("fish-counter", "Fishmonger"),
        ("traveling-merchant", "Shipyard"),
        ("hull-upgrades", "Hull Upgrades"),
        ("chart-desk", "Charts & Workshop")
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
        foreach (var label in Labels)
        {
            var nativeKey = Prefix + label.Id;
            var titleKey = nativeKey + ".name";
            var code = locale.Identifier.Code;
            var translated = code == "en" || code.StartsWith("en-", System.StringComparison.OrdinalIgnoreCase)
                ? null : LocalizationUtil.GetLocalizedString(code, titleKey);
            var value = string.IsNullOrWhiteSpace(translated) || translated == titleKey ? label.English : translated;
            // DestinationButton.Init asks for BaseDestination.Id, not
            // BaseDestination.TitleKey. Other game text uses the latter.
            foreach (var key in new[] { nativeKey, titleKey })
            {
                // Only these mod-owned keys may change. Refresh old private
                // bundle labels as well as clean installs.
                var entry=load.Result.GetEntry(key);
                if (entry == null) load.Result.AddEntry(key, value);
                else if (entry.LocalizedValue != value) entry.Value=value;
                var reference = LocalizationUtil.CreateStringsReference(key);
                var text = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(
                    reference.TableReference, reference.TableEntryReference, locale);
                yield return text;
                if (current != revision) yield break;
                if (text.IsValid() && text.Result == value) resolved++;
            }
        }
        int required = 2 * Labels.Length;
        Ready = resolved == required;
        WinchCore.Log.Info($"[Drowned Ledger] Last Light native destination ID and title lookups resolved: {resolved}/{required}.");
    }
}
#endif
