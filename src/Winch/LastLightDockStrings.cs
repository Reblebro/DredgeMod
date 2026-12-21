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
    internal static bool WorkshopReady { get; private set; }
    internal static System.Collections.Generic.Dictionary<string,string> ReadWorkshopLines()
    {
        try
        {
            using (var stream=typeof(LastLightDockStrings).Assembly.GetManifestResourceStream("DrownedLedger.WorkshopLines.en.json"))
            using (var reader=new System.IO.StreamReader(stream))
                return Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<string,string>>(reader.ReadToEnd());
        }
        catch (System.Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Workshop line fallback unavailable: "+ex.GetType().Name);
            return null;
        }
    }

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
        Ready = WorkshopReady = false;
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
        if (load.Result.GetEntry(LastLightVisualUi.ShoalTitle)==null)
            load.Result.AddEntry(LastLightVisualUi.ShoalTitle,"Starwater Shoal");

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
        WinchCore.Log.Info($"[Drowned Ledger] Last Light native destination ID and title lookups resolved: {resolved}/{required}.");

        // The retail line provider reads this native table, not the Yarn
        // project's compiler string table. Populate only our own line IDs.
        var yarnTable=LocalizationSettings.StringDatabase.GetTableAsync(LanguageManager.YARN_TABLE, locale);
        yield return yarnTable;
        if (current!=revision) yield break;
        var lines=ReadWorkshopLines();
        int valid=0;
        if (yarnTable.IsValid() && yarnTable.Result!=null && lines!=null)
        {
            foreach (var line in lines)
            {
                if (!line.Key.StartsWith("line:dlchart",System.StringComparison.Ordinal) ||
                    string.IsNullOrWhiteSpace(line.Value)) continue;
                var entry=yarnTable.Result.GetEntry(line.Key);
                if (entry==null) entry=yarnTable.Result.AddEntry(line.Key,line.Value);
                else if (string.IsNullOrWhiteSpace(entry.LocalizedValue)) entry.Value=line.Value;
                if (!string.IsNullOrWhiteSpace(entry?.LocalizedValue)) valid++;
            }
        }
        // Do not strand Continue if a locale table is broken; the workshop
        // can be withheld while leaving the rest of the native berth usable.
        WorkshopReady=lines!=null && lines.Count>0 && valid==lines.Count;
        Ready=resolved==required;
        WinchCore.Log.Info($"[Drowned Ledger] Workshop lines in the active native Yarn table: {valid}/{lines?.Count ?? 0}.");
    }
}
#endif
