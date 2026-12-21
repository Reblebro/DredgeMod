#if LAST_LIGHT_TERRAIN_DEV
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace DrownedLedger;

// Dress only the authored destinations, workshop and owned shoal. The native
// buttons, layout groups, input layers and fishing minigame own interaction.
internal static class LastLightVisualUi
{
    internal const string ShoalTitle = "omnivareth.drownedledger.lastlight.starwater.name";
    internal static readonly Color Ink = new(.036f,.061f,.080f,.97f);
    internal static readonly Color Paper = new(.94f,.91f,.82f);
    internal static readonly Color Brass = new(.84f,.66f,.39f);
    internal static readonly Color Star = new(.47f,.85f,.86f);
    private static readonly AccessTools.FieldRef<DredgeDialogueView,Image> DialogueBackground =
        AccessTools.FieldRefAccess<DredgeDialogueView,Image>("dialogBoxBackground");
    private static readonly AccessTools.FieldRef<HarvestMinigameView,LocalizeStringEvent> HarvestTitle =
        AccessTools.FieldRefAccess<HarvestMinigameView,LocalizeStringEvent>("titleText");
    private static readonly AccessTools.FieldRef<HarvestMinigameView,TextMeshProUGUI> HarvestStock =
        AccessTools.FieldRefAccess<HarvestMinigameView,TextMeshProUGUI>("stockText");
    private static readonly AccessTools.FieldRef<HarvestMinigameView,HarvestPOI> HarvestSpot =
        AccessTools.FieldRefAccess<HarvestMinigameView,HarvestPOI>("currentPOI");
    private static RectTransform workshopFrame;

    internal static void Install()
    {
        var patch=new Harmony("omnivareth.drownedledger.presentation");
        patch.Patch(AccessTools.Method(typeof(DestinationButton),nameof(DestinationButton.Init)),postfix:Hook(nameof(Destination)));
        patch.Patch(AccessTools.Method(typeof(HarvestMinigameView),"RefreshHarvestTypeInfo"),postfix:Hook(nameof(ShoalName)));
        patch.Patch(AccessTools.Method(typeof(HarvestMinigameView),"FormatStockText"),postfix:Hook(nameof(ShoalStock)));
    }

    private static HarmonyMethod Hook(string name) => new(typeof(LastLightVisualUi),name);

    private static void Destination(DestinationButton __instance, BaseDestination destination)
    {
        if (destination?.Id?.StartsWith("omnivareth.drownedledger.lastlight.",System.StringComparison.Ordinal)!=true) return;
        var wrapper=__instance.BasicButtonWrapper;
        LastLightButtonArt.Apply(wrapper,destination.Id.EndsWith(".chart-desk",System.StringComparison.Ordinal) ? Star : Brass);
    }

    private static void ShoalName(HarvestMinigameView __instance)
    {
        if (!PerennialShoal.Owns(HarvestSpot(__instance))) return;
        HarvestTitle(__instance).StringReference.SetReference(LanguageManager.STRING_TABLE,ShoalTitle);
    }

    private static void ShoalStock(HarvestMinigameView __instance)
    {
        if (PerennialShoal.Owns(HarvestSpot(__instance))) HarvestStock(__instance).text="Stock: <color=#9FE2DC>Inexhaustible</color>";
    }

    internal static void DressDialogue(DredgeDialogueView view)
    {
        if (workshopFrame!=null) return;
        var native=DialogueBackground(view);
        if (native==null) return;
        var background=Panel(native.rectTransform,"Last Light workshop frame",Ink,new Vector2(2,4),new Vector2(-2,-3));
        workshopFrame=background.rectTransform;
        workshopFrame.SetAsFirstSibling();
        Rule(workshopFrame,true,Star);
        Rule(workshopFrame,false,new Color(.52f,.40f,.25f,.8f));
    }

    internal static void ClearDialogue()
    {
        if (workshopFrame!=null)
        {
            workshopFrame.gameObject.SetActive(false);
            Object.Destroy(workshopFrame.gameObject);
        }
        workshopFrame=null;
    }

    internal static Image Panel(RectTransform parent,string name,Color color,Vector2 min,Vector2 max)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        var rect=(RectTransform)go.transform;
        rect.SetParent(parent,false);
        rect.anchorMin=Vector2.zero;
        rect.anchorMax=Vector2.one;
        rect.offsetMin=min;
        rect.offsetMax=max;
        var image=go.GetComponent<Image>();
        image.raycastTarget=false;
        image.color=color;
        return image;
    }

    private static void Rule(RectTransform panel,bool top,Color color)
    {
        var rule=Panel(panel,"Inlaid rule",color,Vector2.zero,Vector2.zero).rectTransform;
        float edge=top?1:0;
        rule.anchorMin=new Vector2(0,edge);
        rule.anchorMax=new Vector2(1,edge);
        rule.offsetMin=new Vector2(6,top?-2:0);
        rule.offsetMax=new Vector2(-6,top?0:1);
    }
}

internal sealed class LastLightButtonArt : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private Image fill, binding;
    private Color accent;
    private bool hovered, focused;
    private BasicButtonWrapper button;

    internal static void Apply(BasicButtonWrapper wrapper,Color accent)
    {
        if (wrapper?.Button==null || wrapper.GetComponent<LastLightButtonArt>()!=null) return;
        var basis=wrapper.Button.targetGraphic as Image;
        if (basis==null) return;
        var art=wrapper.gameObject.AddComponent<LastLightButtonArt>();
        art.button=wrapper;
        art.accent=accent;
        art.fill=LastLightVisualUi.Panel(basis.rectTransform,"Last Light option plate",LastLightVisualUi.Ink,
            new Vector2(1,1),new Vector2(-1,-1));
        art.fill.transform.SetAsFirstSibling();
        art.binding=LastLightVisualUi.Panel(art.fill.rectTransform,"Inlaid binding",accent,Vector2.zero,Vector2.zero);
        art.binding.rectTransform.anchorMax=new Vector2(0,1);
        art.binding.rectTransform.offsetMax=new Vector2(3,0);
        foreach (var label in wrapper.GetComponentsInChildren<TextMeshProUGUI>(true)) label.color=LastLightVisualUi.Paper;
        art.Repaint();
    }

    internal static void ApplyOption(TextOptionButton option)
    {
        var wrapper=option.BasicButtonWrapper;
        if (wrapper?.Button==null || option.transform is not RectTransform rect) return;
        var button=wrapper.Button;
        var colors=button.colors;
        bool read=colors.normalColor==Color.gray;
        colors.normalColor=read ? new Color(.12f,.15f,.17f) : LastLightVisualUi.Ink;
        colors.highlightedColor=new Color(.16f,.32f,.35f);
        colors.selectedColor=colors.highlightedColor;
        colors.pressedColor=new Color(.10f,.23f,.26f);
        button.colors=colors;
        var trim=LastLightVisualUi.Panel(rect,"Inlaid binding",option.HasQuickExit ? LastLightVisualUi.Brass : LastLightVisualUi.Star,
            Vector2.zero,Vector2.zero).rectTransform;
        trim.anchorMax=new Vector2(0,1);
        trim.offsetMin=new Vector2(2,4);
        trim.offsetMax=new Vector2(4,-4);
        foreach (var label in wrapper.GetComponentsInChildren<TextMeshProUGUI>(true)) label.color=LastLightVisualUi.Paper;
    }

    private void Repaint()
    {
        if (fill==null) return;
        bool active=hovered||focused;
        fill.color=active?new Color(.105f,.20f,.23f,.98f):LastLightVisualUi.Ink;
        var trim=accent;
        trim.a=active ? 1 : .64f;
        binding.color=trim;
        fill.enabled=button.Interactable;
        binding.enabled=button.Interactable;
    }

    public void OnPointerEnter(PointerEventData data) { hovered=true; Repaint(); }
    public void OnPointerExit(PointerEventData data) { hovered=false; Repaint(); }
    public void OnSelect(BaseEventData data) { focused=true; Repaint(); }
    public void OnDeselect(BaseEventData data) { focused=false; Repaint(); }
    private void OnDisable() { hovered=focused=false; Repaint(); }
}
#endif
