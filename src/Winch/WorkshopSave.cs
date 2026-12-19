#if LAST_LIGHT_TERRAIN_DEV
using System;
using Newtonsoft.Json.Linq;
using Winch.Core;
using Winch.Data;
using Winch.Util;

namespace DrownedLedger;

// Winch 0.6.2 owns the file and native save lifecycle: do not open a base
// save, invent a file path, or write a separate ledger at an arbitrary time.
internal sealed class WorkshopSave : ExtendedSaveData.Participant
{
    private const string Mod = "omnivareth.drownedledger";
    public string Key => "catch-workshop";
    private CatchWorkshop ledger;
    private Func<DlcGate> gate;
    private SaveData save;
    private int slot = -1;
    private JToken loaded;
    public object Create() => new CatchWorkshop().Export();

    public void Load(JToken token)
    {
        ledger = null;
        gate = null;
        save = GameManager.Instance?.SaveData;
        slot = SaveUtil.ActiveSaveData.Slot;
        loaded = token?.DeepClone();
    }

    private bool SameSlot => slot >= 0 && save != null &&
        ReferenceEquals(save, GameManager.Instance?.SaveData) && SaveUtil.ActiveSaveData.Slot == slot;

    internal bool Attach(CatchWorkshop workshop, Func<DlcGate> check)
    {
        if (!BerthSaveWitness.MatchesActiveGame() || !check().Open)
            return false;
        // The native game can load its slot before Winch calls a participant
        // registered at the game-startable event. Recover that exact already-
        // loaded slot, never another profile or an invalid saved token.
        if (!SameSlot)
        {
            var active = SaveUtil.ActiveSaveData;
            if (active.Slot >= 0 && GameManager.Instance?.SaveData != null)
                Load(active.HasData(Mod, Key) ? active.GetData(Mod, Key) : new JValue(new CatchWorkshop().Export()));
        }
        if (!SameSlot || loaded?.Type != JTokenType.String || !workshop.TryRestore(loaded.Value<string>()))
        {
            WinchCore.Log.Warn("[Drowned Ledger] Workshop save not bound to this profile; using session-only progress.");
            return false;
        }
        ledger = workshop;
        gate = check;
        WinchCore.Log.Info($"[Drowned Ledger] Rehearsal workshop restored at shoal rank {ledger.ChartRank}.");
        return true;
    }

    public object Save()
    {
        if (SameSlot && ledger != null && gate != null && gate().Open && BerthSaveWitness.MatchesActiveGame())
            return ledger.Export();
        // Winch may call this before a gameplay session or after switching
        // slots. Keep this slot's opaque value, not the last bound ledger.
        var active = SaveUtil.ActiveSaveData;
        return active.HasData(Mod, Key) ? (object)active.GetData(Mod, Key).DeepClone() : Create();
    }
}
#endif
