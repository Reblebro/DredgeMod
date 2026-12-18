using UnityEngine;

namespace DrownedLedger;

// Original quiet harbor-book treatment. No stock UI sprites, fonts, or skins
// are replaced. The few tiny generated textures are shared across panels.
internal static class HarborLedgerSkin
{
    private static Texture2D idle, hover, pressed, disabled;
    private static GUIStyle title, label, muted, button, eyebrow;
    private static readonly Color Cream = new Color(.94f, .87f, .70f);
    private static readonly Color Brass = new Color(.76f, .61f, .35f);
    private static readonly Color Ink = new Color(.064f, .10f, .10f, .98f);

    private static Texture2D Swatch(float r, float g, float b)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) {
            name = "Drowned Ledger UI swatch", hideFlags = HideFlags.HideAndDontSave
        };
        t.SetPixel(0,0,new Color(r,g,b,1)); t.Apply(false, true);
        return t;
    }

    private static void EnsureStyles()
    {
        if (title != null) return;
        idle = Swatch(.13f,.21f,.20f);
        hover = Swatch(.22f,.29f,.23f);
        pressed = Swatch(.31f,.34f,.23f);
        disabled = Swatch(.092f,.13f,.12f);
        title = new GUIStyle(GUI.skin.label) {fontSize=22, fontStyle=FontStyle.Bold, wordWrap=true};
        title.normal.textColor = Cream;
        label = new GUIStyle(GUI.skin.label) {fontSize=14, wordWrap=true};
        label.normal.textColor = Cream;
        muted = new GUIStyle(label) {fontSize=12};
        muted.normal.textColor = new Color(.68f,.72f,.62f);
        eyebrow = new GUIStyle(muted) {fontStyle=FontStyle.Bold};
        eyebrow.normal.textColor = Brass;
        button = new GUIStyle(GUI.skin.button) {
            alignment=TextAnchor.MiddleLeft, padding=new RectOffset(10,8,4,4),
            margin=new RectOffset(0,0,3,3), fontSize=14, fixedHeight=30
        };
        button.normal.background = idle; button.normal.textColor = Cream;
        button.hover.background = hover; button.hover.textColor = Cream;
        button.active.background = pressed; button.active.textColor = Cream;
        button.focused.background = hover; button.focused.textColor = Cream;
        button.onNormal.background = disabled;
    }

    private static void Draw(Rect r, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color = previous;
    }

    // Reserve both left-side stock controls and the top-right DREDGE hints.
    public static Rect RightSlot(float preferredWidth, float height, bool upper)
    {
        float w = Mathf.Min(preferredWidth,Screen.width*.45f);
        float x = Screen.width - w - 20f;
        float y = upper ? Mathf.Clamp(Screen.height*.20f, 112f, 172f) :
            Mathf.Max(16f,Screen.height - height - 62f);
        return new Rect(x,y,w,height);
    }

    public static void Begin(Rect frame, string section, string heading)
    {
        EnsureStyles();
        if (Event.current.type == EventType.Repaint)
        {
            Draw(new Rect(frame.x+3,frame.y+4,frame.width,frame.height),new Color(0,0,0,.65f));
            Draw(frame,Brass);
            Draw(new Rect(frame.x+1,frame.y+1,frame.width-2,frame.height-2),Ink);
            Draw(new Rect(frame.x+8,frame.y+7,3,frame.height-14),new Color(.29f,.40f,.32f));
            Draw(new Rect(frame.x+17,frame.y+65,frame.width-32,1),new Color(.52f,.44f,.27f));
        }
        GUILayout.BeginArea(new Rect(frame.x+16,frame.y+7,frame.width-30,frame.height-13));
        GUILayout.Label(section,eyebrow);
        GUILayout.Label(heading,title);
        GUILayout.Space(11);
    }
    public static void Text(string value) => GUILayout.Label(value,label);
    public static void Note(string value) => GUILayout.Label(value,muted);
    public static bool Choice(string value, bool enabled)
    {
        if (!enabled) { GUILayout.Label("  " + value,muted,GUILayout.Height(31)); return false; }
        return GUILayout.Button(value,button);
    }
    public static void End() => GUILayout.EndArea();
}
