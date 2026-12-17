using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Main menu shown once when the game starts: background picture, the title, Play / Credits / Exit.
// Built entirely in code on its own canvas, on top of the shelter (which is already set up behind it).
public class TitleScreen : MonoBehaviour
{
    const string BackgroundPath = "Title/Background";     // optional: drop a picture here to replace the default
    const string FallbackBackground = "Opening/Slide2";

    Font menuFont;
    Action onPlay, onContinue;
    static int openCount;
    public static bool IsOpen { get { return openCount > 0; } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { openCount = 0; }
    AudioSource wind;
    CanvasGroup group;
    RawImage bg;
    CreditsPanel credits;
    Image cover;          // opaque black on top: fades out on arrival, back in when leaving
    bool leaving;
    float t;

    public static TitleScreen Show(Font menuFont, AudioClip windClip, Action onPlay, Action onContinue = null)
    {
        var go = new GameObject("TitleScreen");
        var s = go.AddComponent<TitleScreen>();
        openCount++;
        s.menuFont = menuFont;
        s.onPlay = onPlay;
        s.onContinue = onContinue;
        s.Build(windClip);
        return s;
    }

    void Build(AudioClip windClip)
    {
        var canvas = MenuUI.MakeCanvas(transform, 400);
        group = canvas.gameObject.AddComponent<CanvasGroup>();

        bg = MenuUI.Background(canvas, Resources.Load<Texture2D>(BackgroundPath) ?? Resources.Load<Texture2D>(FallbackBackground));
        MenuUI.Shade(canvas, 0.45f);

        var title = MenuUI.Label(canvas, "Title", MenuUI.Cinzel ?? menuFont, 120, MenuUI.Cream, TextAnchor.MiddleCenter);
        MenuUI.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1800, 170));
        title.text = "UNTIL THE THAW";
        MenuUI.AddShadow(title);

        var line = MenuUI.Line(canvas, new Color(ShelterSkin.Amber.r, ShelterSkin.Amber.g, ShelterSkin.Amber.b, 0.6f));
        MenuUI.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 78), new Vector2(420, 2));

        // With a saved run: Continue / Restart / Credits / Exit. Without: Play / Credits / Exit.
        string[] labels = onContinue != null ? new[] { "Continue", "Restart", "Credits", "Exit" } : new[] { "Play", "Credits", "Exit" };
        Action[] actions = onContinue != null ? new Action[] { Continue, Play, OpenCredits, Quit } : new Action[] { Play, OpenCredits, Quit };
        for (int i = 0; i < labels.Length; i++)
        {
            var b = SkinButton.Create(canvas, menuFont, labels[i], 44, actions[i]);
            var rt = b.Rect;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, -20 - i * 86);
        }

        if (windClip != null)
        {
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = windClip; wind.loop = true; wind.volume = 0f; wind.Play();
        }
        // Shown at once (no fade-in). The black cover stays clear until Play, when it fades in.
        cover = MenuUI.Shade(canvas, 0f);
        cover.color = new Color(0, 0, 0, 0);
        cover.raycastTarget = false;
        group.alpha = 1f;
        if (wind != null) wind.volume = 0.45f;
    }

    void Update()
    {
        // slow drift of the background picture
        t += Time.unscaledDeltaTime;
        if (bg != null) bg.rectTransform.localScale = Vector3.one * (1.03f + 0.03f * Mathf.Sin(t * 0.08f));
        if (credits != null && MenuUI.EscPressed()) CloseCredits();
    }

    void Play()
    {
        if (leaving || credits != null) return;
        SaveGame.Delete();  // a new run replaces any saved one
        Tips.ResetAll();    // a new player at the stand: show every tip again
        leaving = true;
        StartCoroutine(Leave(onPlay));
    }

    void Continue()
    {
        if (leaving || credits != null) return;
        leaving = true;
        StartCoroutine(Leave(onContinue));
    }

    void OnDestroy() { openCount = Mathf.Max(0, openCount - 1); }

    IEnumerator Leave(Action then)
    {
        group.interactable = false;
        // fade to black (the opening also starts from black), not to the shelter underneath
        var black = cover;
        black.raycastTarget = true;
        black.transform.SetAsLastSibling();
        float v0 = wind != null ? wind.volume : 0f;
        float a0 = black.color.a;
        for (float k = 0; k < 0.9f; k += Time.unscaledDeltaTime)
        {
            black.color = new Color(0, 0, 0, Mathf.Lerp(a0, 1f, k / 0.9f));
            if (wind != null) wind.volume = v0 * (1f - k / 0.9f);
            yield return null;
        }
        black.color = Color.black;
        if (then != null) then();
        Destroy(gameObject);
    }

    void OpenCredits()
    {
        if (leaving || credits != null) return;
        credits = CreditsPanel.Create(transform.GetChild(0), CloseCredits, null);
    }

    void CloseCredits()
    {
        if (credits != null) Destroy(credits.gameObject);
        credits = null;
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

// The credits card (parchment look). Content comes from Resources/Credits.txt, so names and lines can be edited
// without touching code. Line prefixes: "= " title, "- " subtitle, "---" divider, "# " heading, "* " name,
// ". " small line (hidden if it ends with ":" and nothing after it), blank = gap, anything else = normal line.
public class CreditsPanel : MonoBehaviour
{
    static readonly Color Paper = new Color(0.937f, 0.882f, 0.757f);
    static readonly Color Edge = new Color(0.55f, 0.43f, 0.28f);
    static readonly Color InkDark = new Color(0.30f, 0.20f, 0.10f);
    static readonly Color InkMid = new Color(0.55f, 0.42f, 0.26f);
    static readonly Color InkBody = new Color(0.38f, 0.28f, 0.17f);

    // onClose: shows an "x" in the corner. playAgain: shows a "Play again" button at the bottom instead (it leads to the main menu).
    public static CreditsPanel Create(Transform parent, Action onClose, Action playAgain)
    {
        var root = MenuUI.Rect("Credits", parent);
        MenuUI.Stretch(root);
        var p = root.gameObject.AddComponent<CreditsPanel>();
        p.Build(onClose, playAgain);
        return p;
    }

    void Build(Action onClose, Action playAgain)
    {
        var dim = gameObject.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, 0.55f);                  // also blocks clicks behind the card

        var card = MenuUI.Rect("Card", transform);
        MenuUI.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 980));
        card.gameObject.AddComponent<Image>().color = Paper;
        var edge = card.gameObject.AddComponent<Outline>();
        edge.effectColor = Edge; edge.effectDistance = new Vector2(2, -2);

        // scrolling content (the mouse wheel scrolls if the list is longer than the card)
        var view = MenuUI.Rect("View", card);
        view.anchorMin = new Vector2(0, 0); view.anchorMax = new Vector2(1, 1);
        view.offsetMin = new Vector2(60, playAgain != null ? 100 : 36); view.offsetMax = new Vector2(-60, -36);
        view.gameObject.AddComponent<RectMask2D>();
        var content = MenuUI.Rect("Content", view);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = content.offsetMax = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = true; layout.childControlWidth = true;
        layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
        layout.spacing = 2;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = card.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = content; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30f;

        Fill(content);

        if (onClose != null)
        {
            var x = MenuUI.Label(card, "Close", MenuUI.CrimsonBold, 44, InkMid, TextAnchor.MiddleCenter);
            x.text = "×";
            x.rectTransform.anchorMin = x.rectTransform.anchorMax = new Vector2(1, 1);
            x.rectTransform.pivot = new Vector2(1, 1);
            x.rectTransform.anchoredPosition = new Vector2(-18, -10);
            x.rectTransform.sizeDelta = new Vector2(60, 60);
            MenuUI.MakeClickable(x, InkMid, InkDark, onClose);
        }
        if (playAgain != null)
        {
            var b = MenuUI.Label(card, "PlayAgain", MenuUI.Cinzel, 40, InkDark, TextAnchor.MiddleCenter);
            b.text = "Play again  →";
            b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(0.5f, 0);
            b.rectTransform.pivot = new Vector2(0.5f, 0);
            b.rectTransform.anchoredPosition = new Vector2(0, 34);
            b.rectTransform.sizeDelta = new Vector2(520, 60);
            MenuUI.MakeClickable(b, InkDark, new Color(0.75f, 0.42f, 0.12f), playAgain);
        }
    }

    void Fill(RectTransform content)
    {
        var asset = Resources.Load<TextAsset>("Credits");
        string src = asset != null ? asset.text : "= Credits\n- Until the Thaw";
        foreach (var raw in src.Replace("\r", "").Split('\n'))
        {
            string l = raw.TrimEnd();
            if (l.Length == 0) { Gap(content, 14); continue; }
            if (l == "---") { Divider(content); continue; }
            if (l.StartsWith("= ")) Add(content, l.Substring(2), MenuUI.Cinzel, 76, InkDark);
            else if (l.StartsWith("- ")) Add(content, "— " + l.Substring(2) + " —", MenuUI.Cinzel, 30, InkMid);
            else if (l.StartsWith("# ")) { Gap(content, 4); Add(content, l.Substring(2), MenuUI.Cinzel, 24, InkMid); }
            else if (l.StartsWith("* ")) Add(content, l.Substring(2), MenuUI.CrimsonBold, 36, InkDark);
            else if (l.StartsWith(". "))
            {
                string s = l.Substring(2).Trim();
                if (s.EndsWith(":")) continue;                     // e.g. "Student ID:" not filled in yet
                Add(content, s, MenuUI.Crimson, 22, InkMid);
            }
            else Add(content, l, MenuUI.Crimson, 26, InkBody);
        }
    }

    static void Add(RectTransform content, string s, Font f, int size, Color c)
    {
        var t = MenuUI.Label(content, "Line", f, size, c, TextAnchor.UpperCenter);
        t.text = s;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
    }

    static void Gap(RectTransform content, float h)
    {
        var g = MenuUI.Rect("Gap", content);
        g.gameObject.AddComponent<LayoutElement>().preferredHeight = h;
    }

    static void Divider(RectTransform content)
    {
        var holder = MenuUI.Rect("Divider", content);
        holder.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
        var line = MenuUI.Line(holder, new Color(Edge.r, Edge.g, Edge.b, 0.8f));
        line.rectTransform.anchorMin = new Vector2(0.12f, 0.5f); line.rectTransform.anchorMax = new Vector2(0.88f, 0.5f);
        line.rectTransform.sizeDelta = new Vector2(0, 2);
        line.rectTransform.anchoredPosition = Vector2.zero;
    }
}

// After the good ending: the ending picture behind the credits card, then "Play again" goes back to the title screen.
public class EndCredits : MonoBehaviour
{
    public static void Show(Action playAgain)
    {
        var go = new GameObject("EndCredits");
        var e = go.AddComponent<EndCredits>();
        var canvas = MenuUI.MakeCanvas(go.transform, 450);
        // The darkened ending picture is there at once (the ending page just showed it the same way);
        // only the credits card fades in, so the shelter never shows in between.
        MenuUI.Background(canvas, Resources.Load<Texture2D>("Ending/Good"));
        MenuUI.Shade(canvas, 0.6f);
        var panel = CreditsPanel.Create(canvas, null, () => { Destroy(go); if (playAgain != null) playAgain(); });
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        e.StartCoroutine(Fade(group));
    }

    static IEnumerator Fade(CanvasGroup g)
    {
        g.alpha = 0f;
        for (float k = 0; k < 1f; k += Time.unscaledDeltaTime) { g.alpha = k; yield return null; }
        g.alpha = 1f;
    }
}

// Small shared helpers for the menu screens.
public static class MenuUI
{
    public static readonly Color Cream = new Color(0.933f, 0.910f, 0.863f);

    static Font cinzel, crimson, crimsonBold;
    public static Font Cinzel { get { return cinzel != null ? cinzel : (cinzel = Load("Fonts/Cinzel")); } }
    public static Font Crimson { get { return crimson != null ? crimson : (crimson = Load("Fonts/CrimsonText-Regular")); } }
    public static Font CrimsonBold { get { return crimsonBold != null ? crimsonBold : (crimsonBold = Load("Fonts/CrimsonText-Bold")); } }

    static Font Load(string path)
    {
        var f = Resources.Load<Font>(path);
        return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    public static RectTransform MakeCanvas(Transform owner, int order)
    {
        var go = new GameObject("Canvas", typeof(RectTransform));
        go.transform.SetParent(owner, false);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return (RectTransform)go.transform;
    }

    public static RawImage Background(RectTransform canvas, Texture2D tex)
    {
        var rt = Rect("Background", canvas);
        Stretch(rt);
        var img = rt.gameObject.AddComponent<RawImage>();
        img.raycastTarget = false;
        if (tex == null) { img.color = Color.black; return img; }
        img.texture = tex;
        var fit = rt.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = (float)tex.width / tex.height;
        return img;
    }

    public static Image Shade(RectTransform parent, float alpha)
    {
        var rt = Rect("Shade", parent);
        Stretch(rt);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.03f, 0.025f, 0.02f, alpha);
        img.raycastTarget = true;                  // nothing underneath can be clicked
        return img;
    }

    public static Image Line(Transform parent, Color c)
    {
        var rt = Rect("Line", parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    public static Text Label(Transform parent, string name, Font f, int size, Color c, TextAnchor anchor)
    {
        var rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<UnityEngine.UI.Text>();
        t.font = f; t.fontSize = size; t.color = c; t.alignment = anchor;
        t.raycastTarget = false;
        return t;
    }

    public static void AddShadow(Graphic g)
    {
        var s = g.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, 0.75f);
        s.effectDistance = new Vector2(3, -3);
    }

    // A text that acts as a button: changes colour and grows slightly on hover.
    public static void MakeClickable(Text t, Color normal, Color hover, Action click)
    {
        t.raycastTarget = true;
        var b = t.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => { if (click != null) click(); });
        var h = t.gameObject.AddComponent<HoverText>();
        h.normal = normal; h.hover = hover;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static bool EscPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}

public class HoverText : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    public Color normal, hover;
    Text t;
    bool over;

    void Awake() { t = GetComponent<Text>(); }
    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { over = true; }
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { over = false; }
    void OnDisable() { over = false; transform.localScale = Vector3.one; }

    void Update()
    {
        if (t != null) t.color = Color.Lerp(t.color, over ? hover : normal, Time.unscaledDeltaTime * 12f);
        float s = Mathf.Lerp(transform.localScale.x, over ? 1.08f : 1f, Time.unscaledDeltaTime * 12f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
