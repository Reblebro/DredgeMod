#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using InControl;
using UnityEngine;
using Winch.Core;
using Yarn.Unity;

namespace DrownedLedger;

internal static class LastLightWorkshopExit
{
    private static readonly MethodInfo Complete = AccessTools.Method(typeof(DialogueRunner), "HandleDialogueComplete");
    private static readonly MethodInfo ResetOptions = AccessTools.Method(typeof(DredgeDialogueView), "ResetOptions");
    private static readonly MethodInfo InputChanged = AccessTools.Method(typeof(DredgeDialogueView), "OnInputChangedDuringOptionSelect");
    private static readonly FieldInfo OptionsContainer = AccessTools.Field(typeof(DredgeDialogueView), "optionsContainer");
    private static readonly bool Trace = Environment.GetEnvironmentVariable("DROWNED_LEDGER_WORKSHOP_TRACE") == "1";
    private static DredgeDialogueRunner owner;
    private static DredgeDialogueView view;
    private static DredgePlayerActionPress back;
    private static DredgeInputManager input;

    internal static bool Available { get; private set; }
    internal static bool Tracing => Trace;

    internal static void Install()
    {
        if (Complete==null || ResetOptions==null || InputChanged==null || OptionsContainer==null)
            return;
        var harmony = new Harmony("omnivareth.drownedledger.workshop-exit");
        harmony.Patch(AccessTools.Method(typeof(DredgeDialogueRunner), "StartDialogue", new[] { typeof(string) }),
            prefix: Hook(nameof(Enter)));
        harmony.Patch(Complete, prefix: Hook(nameof(Finishing)));
        harmony.Patch(AccessTools.Method(typeof(DredgeDialogueView), nameof(DredgeDialogueView.RunLine)),
            postfix: Hook(nameof(Line)));
        harmony.Patch(AccessTools.Method(typeof(DredgeDialogueView), nameof(DredgeDialogueView.RunOptions)),
            postfix: Hook(nameof(Options)));
        harmony.Patch(AccessTools.Method(typeof(DredgeInputManager), "Update"), prefix: Hook(nameof(HandleEscape)));
        Available = true;
    }

    private static HarmonyMethod Hook(string method) => new(typeof(LastLightWorkshopExit), method);

    private static void Enter(DredgeDialogueRunner __instance, string __0)
    {
        if (!NativeChartDesk.IsWorkshop(__0) || !IslandBerthCheck.AtLastLight(GameManager.Instance)) return;
        EndSession();
        owner = __instance;
        input = GameManager.Instance.Input;
        back = new DredgePlayerActionPress("prompt.back", input.Controls.Back)
        {
            allowPreholding = false,
            priority = 5,
            showInControlArea = false
        };
        back.OnPressComplete += Back;
        input.AddActionListener(new DredgePlayerActionBase[] { back }, ActionLayer.DIALOGUE);
        Report("entry " + __0 + ", layer=" + input.GetActiveActionLayer());
    }

    private static void Line(DredgeDialogueView __instance, LocalizedLine __0)
    {
        if (owner==null) return;
        view = __instance;
        LastLightVisualUi.DressDialogue(view);
        Report("line " + __0?.TextID);
    }

    private static void Options(DredgeDialogueView __instance, DialogueOption[] __0)
    {
        if (owner==null) return;
        view = __instance;
        if (OptionsContainer.GetValue(__instance) is GameObject container)
            foreach (var option in container.GetComponentsInChildren<TextOptionButton>(true))
                LastLightButtonArt.ApplyOption(option);
        int selectable = __0?.Count(option=>option.IsAvailable) ?? 0;
        Report($"options {selectable}/{__0?.Length ?? 0}, layer={input?.GetActiveActionLayer()}");
    }

    private static bool HandleEscape(DredgeInputManager __instance)
    {
        if (owner==null || !ReferenceEquals(input,__instance) || !Input.GetKeyDown(KeyCode.Escape)) return true;
        Close("Escape");
        return false;
    }

    private static void Back() => Close("Back");

    private static void Close(string reason)
    {
        var runner = owner;
        if (runner==null) return;
        runner.RequestExitDestination();
        runner.Stop();
        // Retail Yarn Stop only stops the VM. Follow the same completion path
        // as a naturally completed node to restore the DREDGE destination UI.
        if (ReferenceEquals(owner,runner))
            Complete.Invoke(runner,null);
        Report($"exit {reason}, layer={GameManager.Instance?.Input?.GetActiveActionLayer()}");
    }

    private static void Finishing(DialogueRunner __instance)
    {
        if (ReferenceEquals(owner,__instance)) EndSession();
    }

    internal static void EndSession()
    {
        var runner = owner;
        if (ReferenceEquals(runner,null)) return;
        owner = null;
        LastLightVisualUi.ClearDialogue();
        NativeChartDesk.CancelPending(runner);
        if (input!=null && back!=null)
        {
            back.OnPressComplete -= Back;
            input.RemoveActionListener(new DredgePlayerActionBase[] { back },ActionLayer.DIALOGUE);
        }
        if (view!=null)
        {
            ResetOptions.Invoke(view,null);
            (OptionsContainer.GetValue(view) as GameObject)?.SetActive(false);
            if (input!=null)
            {
                var unsubscribe = (Action<BindingSourceType,InputDeviceStyle>)
                    Delegate.CreateDelegate(typeof(Action<BindingSourceType,InputDeviceStyle>),view,InputChanged);
                input.OnInputChanged -= unsubscribe;
            }
        }
        view = null;
        input = null;
        back = null;
    }

    internal static void Report(string message)
    {
        if (Trace) WinchCore.Log.Info("[Last Light workshop] " + message);
    }
}
#endif
