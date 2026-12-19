using System;
using UnityEngine;
using Winch.Core;
using Winch.Util;

namespace DrownedLedger;

// Read-only opt-in integration probe. Never adds items to a save or creates
// a catch location. Stock Winch loads test assets separately at startup.
public sealed class CatalogInspection : MonoBehaviour
{
    private const string Prefix = "omnivareth.drownedledger.";
    private static readonly string[] Names = { "wicksprat", "brassfin", "wake-eel" };
    private static readonly int[] Price = { 45, 58, 72 };
    private static readonly int[] Slots = { 1, 2, 2 };
    private readonly Texture[] icons = new Texture[Names.Length];
    private readonly string[] labels = new string[Names.Length];
    private Func<DlcGate> verifyDlc;
    private bool show;
    internal void Bind(Func<DlcGate> check) => verifyDlc = check;
    internal void Stop() { show = false; verifyDlc = null; }

    private void Update()
    {
        if (verifyDlc == null || !Input.GetKeyDown(KeyCode.F10)) return;
        if (show) { show = false; return; }
        var gate = verifyDlc();
        if (!gate.Open) { WinchCore.Log.Info("[Drowned Ledger] Catalog inspection refused. " + gate.Reason); return; }
        int good = 0;
        for (int i = 0; i < Names.Length; i++)
        {
            string id = Prefix + Names[i];
            icons[i] = null;
            labels[i] = id + " — not loaded or inconsistent";
            try
            {
                var item = GameManager.Instance.ItemManager.GetItemDataById<FishItemData>(id);
                var native = ItemUtil.GetModdedItemData(id);
                var picture = TextureUtil.GetSprite(id);
                var name = LocalizationUtil.GetLocalizedString("en", id + ".name");
                var detail = LocalizationUtil.GetLocalizedString("en", id + ".desc");
                if (item == null || !ReferenceEquals(item, native) || picture == null || item.sprite != picture ||
                    string.IsNullOrEmpty(name) || string.IsNullOrEmpty(detail) ||
                    item.value != Price[i] || item.dimensions.Count != Slots[i] || !NativeFishTraits.Night(item) ||
                    !NativeFishTraits.HasDaySetting(item,i!=2) || NativeFishTraits.BaitOrUnknown(item))
                    continue;
                labels[i] = FormattableString.Invariant(
                    $"{name}  ·  {item.dimensions.Count} slot(s)  ·  listed value {item.value}  ·  {(NativeFishTraits.Day(item) ? "day/night" : "night only")}");
                icons[i] = picture.texture;
                good++;
            }
            catch (Exception ex)
            {
                WinchCore.Log.Warn("[Drowned Ledger] Catalog lookup failed for " + id + ": " + ex.GetType().Name);
            }
        }
        show = true;
        WinchCore.Log.Info($"[Drowned Ledger] F10 catalog matches {good}/{Names.Length}. Lookup only; no catch or save changes.");
    }

    private void OnGUI()
    {
        if (!show) return;
        GUI.Box(new Rect(16, 82, 434, 218), "Last Light · catalog inspection · F10 close");
        for (int i = 0; i < Names.Length; i++)
        {
            float y = 115 + 57 * i;
            if (icons[i] != null) GUI.DrawTexture(new Rect(27, y, 48, 48), icons[i], ScaleMode.ScaleToFit);
            GUI.Label(new Rect(87, y+10, 350, 40), labels[i]);
        }
    }
}
