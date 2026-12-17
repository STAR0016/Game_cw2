using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// "Ember" look for the shelter: no boxes, text straight on the picture with soft dark edges,
// typewriter font, cream text and amber highlights. Built at runtime on top of the scene;
// the scene's old HUD, buttons and panels are hidden, the game logic is untouched.
public class ShelterSkin : MonoBehaviour
{
    public static readonly Color Cream = new Color(0.933f, 0.910f, 0.863f);
    public static readonly Color Dim = new Color(0.80f, 0.77f, 0.73f);
    public static readonly Color Amber = new Color(0.933f, 0.706f, 0.431f);
    public static readonly Color Danger = new Color(0.90f, 0.45f, 0.38f);
    public static readonly Color Ice = new Color(0.60f, 0.80f, 0.96f);

    Font font;
    BunkerUI ui;
    BunkerManager mgr;
    RectTransform hud, overlayRoot;

    // HUD
    Text dayText, tempText, suppliesText, reportText, teamText;
    Image[] dashes;
    Thermometer thermo;
    SkinButton scavengeBtn, dispatchBtn, endDayBtn;
    readonly SkinButton[] groupLabels = new SkinButton[2];

    // Day 1 introduction (coach marks over the real screen)
    GameObject introRoot, introDim;
    bool introOpen;
    float tipPoll;

    // F1 debug text (Ember look: plain small text, no panel)
    Text debugText;
    public bool DebugOpen { get { return debugText != null && debugText.gameObject.activeSelf; } }

    // overlays
    NightPage night;
    EventPage eventPage;
    CardPage cardPage;
    EndingPage endingPage;

    public bool PauseAllowed { get { return !OverlayOpen && !introOpen; } }

    public bool OverlayOpen
    {
        get
        {
            return (night != null && night.gameObject.activeSelf) || (eventPage != null && eventPage.gameObject.activeSelf)
                || (cardPage != null && cardPage.gameObject.activeSelf) || (endingPage != null && endingPage.gameObject.activeSelf);
        }
    }

    // ------------------------------------------------------------------ setup

    public void Build(Canvas canvas, BunkerUI owner, BunkerManager manager, Font f)
    {
        ui = owner; mgr = manager; font = f;
        HideOldUI();

        // HUD sits just above the background, so the group click areas, the dispatch window
        // and the day card all stay on top of it.
        hud = Skin.Rect("EmberHUD", canvas.transform);
        Skin.Stretch(hud);
        var bg = FindChild(canvas.transform, "Background");
        hud.SetSiblingIndex(bg != null ? bg.GetSiblingIndex() + 1 : 0);

        var shade = Skin.Img("Shade", hud, Skin.VerticalShade(170, 225, 0.20f, 0.45f));
        Skin.Stretch(shade.rectTransform);
        shade.raycastTarget = false;

        BuildTopLeft();
        BuildTopRight();
        BuildGroups();
        BuildBottom();

        debugText = Skin.Label("Debug", hud, font, 20, ShelterSkin.Dim, TextAnchor.UpperLeft);
        debugText.horizontalOverflow = HorizontalWrapMode.Wrap;
        Skin.Place(debugText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -220), new Vector2(900, 300));
        debugText.gameObject.SetActive(false);

        overlayRoot = Skin.Rect("EmberOverlays", canvas.transform);
        Skin.Stretch(overlayRoot);
        overlayRoot.SetAsLastSibling();

        night = NightPage.Create(overlayRoot, font, ui, mgr);
        eventPage = EventPage.Create(overlayRoot, font, ui);
        cardPage = CardPage.Create(overlayRoot, font, ui);
        endingPage = EndingPage.Create(overlayRoot, font);
    }

    static Transform FindChild(Transform root, string name)
    {
        foreach (Transform t in root) if (t.name == name) return t;
        return null;
    }

    void HideOldUI()
    {
        Action<Component> off = c => { if (c != null) c.gameObject.SetActive(false); };
        off(ui.dayText); off(ui.foodText); off(ui.medicineText); off(ui.reportText);
        off(ui.endDayButton); off(ui.scavengeButton);
        if (ui.debugPanel != null) ui.debugPanel.SetActive(false);
        foreach (var g in ui.groups)
        {
            if (g == null) continue;
            off(g.nameText); off(g.countText);
            if (g.warningIcon != null) g.warningIcon.SetActive(false);
            if (g.hoverHighlight != null) { g.hoverHighlight.SetActive(false); g.hoverHighlight = null; }
            g.warningIcon = null;
            foreach (var b in g.rationButtons) off(b);
            int idx = g.groupIndex;
            g.onHover = on => { if (groupLabels[idx] != null) groupLabels[idx].ForceHover(on); };
        }
        var water = GameObject.Find("WaterText");
        if (water != null) water.SetActive(false);
    }

    void BuildTopLeft()
    {
        dayText = Skin.Label("Day", hud, font, 46, Cream, TextAnchor.UpperLeft);
        Skin.Place(dayText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -34), new Vector2(520, 60));

        dashes = new Image[GameConfig.TotalDays];
        for (int i = 0; i < dashes.Length; i++)
        {
            dashes[i] = Skin.Img("Dash" + (i + 1), hud, null);
            Skin.Place(dashes[i].rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60 + i * 30, -112), new Vector2(20, 4));
            dashes[i].raycastTarget = false;
        }

        thermo = Thermometer.Create(hud, new Vector2(56, -136));
        tempText = Skin.Label("Temperature", hud, font, 30, Cream, TextAnchor.MiddleLeft);
        Skin.Place(tempText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(96, -150), new Vector2(240, 44));
    }

    void BuildTopRight()
    {
        suppliesText = Skin.Label("Supplies", hud, font, 30, Cream, TextAnchor.UpperRight);
        Skin.Place(suppliesText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-56, -40), new Vector2(900, 50));

        reportText = Skin.Label("Report", hud, font, 25, Dim, TextAnchor.UpperCenter);
        reportText.horizontalOverflow = HorizontalWrapMode.Wrap;
        reportText.verticalOverflow = VerticalWrapMode.Overflow;
        reportText.lineSpacing = 1.15f;
        Skin.Place(reportText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(760, 200));
    }

    void BuildGroups()
    {
        float[] xs = { 0.23f, 0.70f };
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            groupLabels[i] = SkinButton.Create(hud, font, "", 36, () => ui.OpenCard(idx));
            Skin.Place(groupLabels[i].Rect, new Vector2(xs[i], 0.205f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(10, 50));
        }
        teamText = Skin.Label("TeamAway", hud, font, 22, Dim, TextAnchor.UpperLeft);
        teamText.horizontalOverflow = HorizontalWrapMode.Wrap;   // a long line breaks onto a second line instead of running off the screen
        teamText.lineSpacing = 1.05f;
        Skin.Place(teamText.rectTransform, new Vector2(0.23f, 0.205f), new Vector2(0, 1), new Vector2(0, -34), new Vector2(500, 64));
    }

    void BuildBottom()
    {
        scavengeBtn = SkinButton.Create(hud, font, "Go scavenging", 32, () => mgr.GoScavenge());
        Skin.Place(scavengeBtn.Rect, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 50), new Vector2(10, 50));
        dispatchBtn = SkinButton.Create(hud, font, "Send a team", 32, () => ui.OpenDispatch());
        Skin.Place(dispatchBtn.Rect, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 120), new Vector2(10, 50));   // stacked above Go scavenging, so neither label can run into the other
        endDayBtn = SkinButton.Create(hud, font, "End the day  →", 38, OpenNight, Amber);
        Skin.Place(endDayBtn.Rect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 50), new Vector2(10, 56));
    }

    // ------------------------------------------------------------------ refresh

    public void SetReport(string s) { if (reportText != null) reportText.text = s; }

    public void ToggleDebug() { if (debugText != null) debugText.gameObject.SetActive(!debugText.gameObject.activeSelf); }
    public void SetDebug(string s) { if (debugText != null) debugText.text = s; }

    public void Refresh()
    {
        if (GameState.Family == null) return;
        int day = GameState.Day;
        dayText.text = "Day " + day + "<size=26><color=#CDC4BA>    of " + GameConfig.TotalDays + "</color></size>";
        for (int i = 0; i < dashes.Length; i++)
        {
            int d = i + 1;
            dashes[i].color = d == day ? Amber : d < day ? new Color(Cream.r, Cream.g, Cream.b, 0.25f) : new Color(Cream.r, Cream.g, Cream.b, 0.85f);
        }
        int temp = DayDisplay.TemperatureOn(day);
        float cold = Thermometer.Cold01(temp);
        thermo.Set(cold);
        tempText.text = temp + "°C";
        tempText.color = Color.Lerp(Cream, Ice, cold);

        suppliesText.text = "Food " + GameState.Food + "        Medicine " + GameState.Medicine + "        Kits " + GameState.MedicalKits;

        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            string n = (i == 0 ? "Family" : "Outsiders") + "  " + g.headcount;
            if (GroupView.IsWarning(g)) n += "  <color=#E6735F>!</color>";
            groupLabels[i].SetText(n);
            groupLabels[i].Interactable = !mgr.GameOver;
        }
        var away = GameState.Away;
        teamText.text = away != null
            ? (away.count + " " + (away.group == 0 ? "of the family" : "of the outsiders") + " out at the " + away.location + ", back on day " + away.returnDay)
            : "";
        if (away != null)
        {
            var rt = teamText.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(away.group == 0 ? 0.23f : 0.70f, 0.205f);
        }

        scavengeBtn.Interactable = !mgr.ScavengedToday && !mgr.GameOver;
        bool locked = GameState.LockedDay == GameState.Day;
        scavengeBtn.SetText(locked ? "Staying in today" : mgr.ScavengedToday ? "Already went out today" : "Go scavenging");
        string why = Expedition.CantSendReason();
        dispatchBtn.Interactable = why == null && !mgr.GameOver;
        dispatchBtn.SetText(away != null ? "Team out" : "Send a team");
        endDayBtn.Interactable = !mgr.GameOver;

        if (cardPage.gameObject.activeSelf) cardPage.Refresh(false);
    }

    // ------------------------------------------------------------------ tutorial

    // Day 1, after the day card. Step 0 is the goal in the middle; then the screen is explained a corner at a time:
    // day + supplies, the two groups, the two ways to get food, and ending the day.
    int introStep, introFrame;
    RectTransform introStepRoot;

    public void ShowIntro()
    {
        if (mgr.GameOver || Tips.Seen("intro")) return;
        Tips.MarkSeen("intro");
        introOpen = true;

        // dim only the picture (a layer between the background and the HUD), so every control stays readable
        var dim = Skin.Img("IntroDim", hud.parent, null);
        Skin.Stretch(dim.rectTransform);
        dim.color = new Color(0.02f, 0.015f, 0.01f, 0.72f);
        dim.raycastTarget = false;
        dim.transform.SetSiblingIndex(hud.GetSiblingIndex());
        introDim = dim.gameObject;
        reportText.gameObject.SetActive(false);

        var root = Skin.Rect("Intro", overlayRoot);
        Skin.Stretch(root);
        introRoot = root.gameObject;
        overlayRoot.SetAsLastSibling();
        root.SetAsLastSibling();
        var block = Skin.Img("Blocker", root, null);
        Skin.Stretch(block.rectTransform);
        block.color = new Color(0, 0, 0, 0);
        block.raycastTarget = true;    // the screen is only a picture while the intro is up

        introStep = 0;
        introFrame = Time.frameCount;   // the key that closed the day card must not also skip this
        ShowIntroStep();
    }

    const int IntroSteps = 4;

    void ShowIntroStep()
    {
        if (introStepRoot != null) Destroy(introStepRoot.gameObject);
        introStepRoot = Skin.Rect("Step" + introStep, introRoot.transform);
        Skin.Stretch(introStepRoot);
        var root = introStepRoot;

        if (introStep == 0)
        {
            var box = Skin.Box("Box", root);
            Skin.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1160, 500));
            var title = Skin.Label("Title", root, font, 54, Amber, TextAnchor.MiddleCenter);
            Skin.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1000, 70));
            title.text = "Ten days";
            var body = Skin.Label("Body", root, font, 29, Cream, TextAnchor.UpperCenter);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.2f;
            Skin.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 150), new Vector2(980, 230));
            body.text = "The storm will last ten days. Keep both groups alive, fed and on your side: on the last day, "
                      + "how your family and the outsiders feel about you decides how this ends.\n\nFood won't last. Go out yourself, or send someone.";
            IntroButtons(root, new Vector2(0, -150), "Got it  →");
            return;
        }

        switch (introStep)
        {
            case 1:
                Note(root, "Day and temperature", "Ten days to get through. It gets colder every day: the cold makes people ill and cuts your time outside.",
                     new Vector2(0, 1), new Vector2(0, 1), new Vector2(330, -40), 600);
                Note(root, "Supplies", "One food feeds one person for a night. Medicine treats a cough. A medical kit is used up curing one severe fever.",
                     new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -90), 640);
                break;
            case 2:
                Note(root, "Family", "Your wife, your son, both your parents and hers, and two cousins. Click to see how they're doing.",
                     new Vector2(0.23f, 0.205f), new Vector2(0, 0), new Vector2(-20, 70), 560);
                Note(root, "Outsiders", "The strangers you let in. Click them too, or click the people in the picture.",
                     new Vector2(0.70f, 0.205f), new Vector2(0, 0), new Vector2(-20, 70), 520);
                break;
            case 3:
                // one note for the two stacked buttons, in the same order as on screen
                Note(root, "Send a team", "Send one or two people out on their own. They come back a day or two later.\n"
                     + "<color=#EEB46E>Go scavenging</color>\nGo out yourself: pick a place on the map and search it before dark. Once a day.",
                     new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 190), 380);
                break;
            case 4:
                Note(root, "End the day", "Decide who eats and who gets medicine tonight, then sleep. Every night brings something.",
                     new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 120), 540);
                break;
        }

        // small control bar in the middle of the screen
        var bar = Skin.Box("Bar", root);
        Skin.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(620, 110));
        var count = Skin.Label("Count", root, font, 22, Dim, TextAnchor.MiddleCenter);
        Skin.Place(count.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(120, 40));
        count.text = introStep + " / " + IntroSteps;
        IntroButtons(root, new Vector2(0, 0), introStep < IntroSteps ? "Next  →" : "Got it  →");
    }

    void IntroButtons(Transform root, Vector2 at, string okText)
    {
        var skip = SkinButton.Create(root, font, "Skip all tips", 26, () => CloseIntro(true), Dim);
        Skin.Place(skip.Rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at + new Vector2(-190, 0), new Vector2(10, 40));
        var ok = SkinButton.Create(root, font, okText, 34, NextIntroStep, Amber);
        Skin.Place(ok.Rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at + new Vector2(190, 0), new Vector2(10, 50));
    }

    void NextIntroStep()
    {
        if (!introOpen) return;
        introStep++;
        if (introStep > IntroSteps) CloseIntro(false);
        else ShowIntroStep();
    }

    // A short note in a dark box next to the thing it explains. The box grows with the text.
    void Note(Transform parent, string head, string text, Vector2 anchor, Vector2 pivot, Vector2 pos, float width)
    {
        var box = Skin.Box("Note_" + head, parent);
        Skin.Place(box.rectTransform, anchor, pivot, pos, new Vector2(width, 100));
        var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 16, 18);
        layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        var fit = box.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var t = Skin.Label("Text", box.transform, font, 25, Cream, TextAnchor.UpperLeft);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.lineSpacing = 1.15f;
        t.text = "<color=#EEB46E>" + head + "</color>\n" + text;
    }

    static bool ConfirmPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    void CloseIntro(bool skipAll)
    {
        if (skipAll) Tips.SkipAllNow();
        if (introRoot != null) Destroy(introRoot);
        if (introDim != null) Destroy(introDim);
        reportText.gameObject.SetActive(true);
        introOpen = false;
    }

    // Tips that depend on the state of things: checked twice a second while the main screen is idle.
    void Update()
    {
        if (introOpen && Time.frameCount > introFrame && ConfirmPressed()) { NextIntroStep(); return; }
        if (Tips.Skipped || mgr == null || mgr.GameOver || GameState.Family == null) return;
        tipPoll -= Time.unscaledDeltaTime;
        if (tipPoll > 0f) return;
        tipPoll = 0.5f;
        if (introOpen || Tips.IsOpen || OverlayOpen || ui.BannerShowing || ui.DispatchOpen || OpeningPlayer.Playing || !Tips.Seen("intro")) return;

        var f = GameState.Family; var o = GameState.Outsiders;
        if (!Tips.Seen("sick") && (f.Ill > 0 || o.Ill > 0))
            Tips.Show("sick", "Someone is ill",
                "Treat a cough with medicine at the end of the day. Leave it for two nights and it becomes a severe fever, "
              + "which only a medical kit (a first aid kit or an IV drip) can cure. Each kit is used up on one person. "
              + "The clinic and the hospital are where to look.", font);
        else if (!Tips.Seen("cold") && DayDisplay.TemperatureOn(GameState.Day) <= -11)
            Tips.Show("cold", "It's getting colder",
                "From here the thermometer only goes down. The colder it gets, the more easily people fall ill, the hungry first, "
              + "and the less daylight you'll have out scavenging.", font);
        else if (!Tips.Seen("trust") && (GroupView.IsWarning(f) || GroupView.IsWarning(o)))
            Tips.Show("trust", "Something's wrong",
                "A ! next to a group means they're struggling: hungry, or losing faith in you. Leave them like that for a couple of nights "
              + "and they may stop listening to you for good.", font);
    }

    // ------------------------------------------------------------------ overlays

    void OpenNight()
    {
        if (mgr.GameOver) return;
        cardPage.Hide();
        overlayRoot.SetAsLastSibling();
        night.Open();
        Tips.Show("night", "Who eats tonight",
            "Full rations keep people fed; half stretches the food but leaves them hungry. If there isn't enough for what you chose, "
          + "the family eats first. Medicine only goes where you send it.", font);
    }

    public void OpenCard(int group)
    {
        if (mgr.GameOver) return;
        overlayRoot.SetAsLastSibling();
        cardPage.Open(group);
        Tips.Show("card", "How they're doing",
            "Fed drops every night and comes back with food. Trust is how much they believe in you: full bellies and fair treatment raise it, "
          + "hunger, and watching the other side get more, wear it down.", font);
    }

    public void HideCard() { if (cardPage != null) cardPage.Hide(); }

    public void ShowEvent(EventCard c, Action onDone)
    {
        cardPage.Hide();
        night.Hide();
        overlayRoot.SetAsLastSibling();
        eventPage.Show(c, onDone);
        Tips.Show("event", "Every night",
            "Something happens every night, and there's rarely a right answer. What you choose changes how each group sees you, "
          + "and what's left in the stores.", font);
    }

    public void ShowEnding(EndingResult e, Action onRestart, string buttonText = null)
    {
        cardPage.Hide(); night.Hide(); eventPage.Hide();
        overlayRoot.SetAsLastSibling();
        endingPage.Show(e, () => { endingPage.Hide(); onRestart(); }, buttonText);
    }

    public static Sprite PortraitFor(BunkerUI ui, int group)
    {
        if (ui == null || group < 0 || group > 1 || ui.groups[group] == null) return null;
        var g = GameState.Group(group);
        var sprites = ui.groups[group].stateSprites;
        int s = GroupView.StateOf(g);
        if (sprites != null && s < sprites.Length && sprites[s] != null) return sprites[s];
        if (sprites != null && sprites.Length > 0) return sprites[0];
        return null;
    }
}

// ====================================================================== small helpers

public static class Skin
{
    static Texture2D shadeCache;
    static Sprite circle, softCircle, oval;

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

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static Image Img(string name, Transform parent, Sprite s)
    {
        var rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        return img;
    }

    // A dark panel with a thin warm edge: keeps text readable whatever is behind it.
    public static Image Box(string name, Transform parent)
    {
        var img = Img(name, parent, null);
        img.color = new Color(0.035f, 0.028f, 0.022f, 0.94f);
        img.raycastTarget = false;
        var edge = img.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(0.62f, 0.45f, 0.28f, 0.55f);
        edge.effectDistance = new Vector2(1.5f, -1.5f);
        return img;
    }

    public static Text Label(string name, Transform parent, Font font, int size, Color c, TextAnchor anchor)
    {
        var rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.85f);
        sh.effectDistance = new Vector2(2, -2);
        return t;
    }

    // Dark at the top and bottom edges, clear in the middle (so the picture stays visible).
    public static Sprite VerticalShade(int topAlpha, int bottomAlpha, float topFrac, float bottomFrac)
    {
        if (shadeCache == null)
        {
            const int h = 256;
            shadeCache = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);          // 0 = bottom, 1 = top
                float a = 0f;
                if (v < bottomFrac) a = Mathf.Pow((bottomFrac - v) / bottomFrac, 1.2f) * bottomAlpha / 255f;
                if (v > 1f - topFrac) a = Mathf.Max(a, (v - (1f - topFrac)) / topFrac * topAlpha / 255f);
                shadeCache.SetPixel(0, y, new Color(0, 0, 0, a));
            }
            shadeCache.Apply();
        }
        return Sprite.Create(shadeCache, new Rect(0, 0, 1, 256), new Vector2(0.5f, 0.5f));
    }

    static Sprite Radial(int size, float hard)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = hard >= 1f ? Mathf.Clamp01((1f - d) * r) : Mathf.Clamp01((1f - d) / (1f - hard));
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    public static Sprite Circle { get { return circle != null ? circle : (circle = Radial(64, 1f)); } }
    public static Sprite SoftCircle { get { return softCircle != null ? softCircle : (softCircle = Radial(128, 0.0f)); } }

    // Oval mask with soft edges, used to fade portraits into the dark.
    public static Sprite SoftOval
    {
        get
        {
            if (oval != null) return oval;
            const int w = 128, h = 160;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) / 0.35f)));
                }
            tex.Apply();
            return oval = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }

    // A portrait faded into the dark at its edges (Mask with a soft-edged oval).
    public static Image Portrait(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var holder = Img("PortraitMask", parent, SoftOval);
        Place(holder.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, size);
        holder.raycastTarget = false;
        var mask = holder.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        // Mask is binary, so add a second soft vignette on top for the fade
        var pic = Img("Picture", holder.transform, null);
        Stretch(pic.rectTransform);
        pic.preserveAspect = false;
        pic.raycastTarget = false;
        var fade = Img("Fade", holder.transform, null);
        Stretch(fade.rectTransform);
        fade.raycastTarget = false;
        fade.sprite = InverseOval;
        fade.color = new Color(0.03f, 0.025f, 0.02f, 1f);
        return pic;
    }

    static Sprite invOval;
    static Sprite InverseOval
    {
        get
        {
            if (invOval != null) return invOval;
            const int w = 128, h = 160;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((d - 0.55f) / 0.45f)));
                }
            tex.Apply();
            return invOval = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }

    // Crops a sprite to fill a box without stretching (like "cover").
    public static void SetCover(Image img, Sprite s)
    {
        img.sprite = s;
        img.enabled = s != null;
        if (s == null) return;
        var box = ((RectTransform)img.transform.parent).rect.size;
        if (box.x <= 0 || box.y <= 0) { img.preserveAspect = true; return; }
        float sa = s.rect.width / s.rect.height, ba = box.x / box.y;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = sa > ba ? new Vector2(box.y * sa, box.y) : new Vector2(box.x, box.x / sa);
        rt.anchoredPosition = sa > ba ? Vector2.zero : new Vector2(0, -(rt.sizeDelta.y - box.y) * 0.35f);   // keep faces near the top
    }

    // Frosted backdrop: the shelter picture, blurred and darkened, fully opaque.
    // Used by the busy pages (night page, dispatch window) so nothing of the main screen shows through.
    static Texture blurred;
    static Sprite blurredFrom;

    public static RawImage Backdrop(Transform parent)
    {
        var rt = Rect("Backdrop", parent);
        Stretch(rt);
        var raw = rt.gameObject.AddComponent<RawImage>();
        raw.raycastTarget = true;   // blocks clicks to the shelter underneath
        raw.color = new Color(0.40f, 0.38f, 0.36f, 1f);
        FillBackdrop(raw);
        var vignette = Img("Vignette", rt, VerticalShade(150, 190, 0.25f, 0.35f));
        Stretch(vignette.rectTransform);
        vignette.raycastTarget = false;
        return raw;
    }

    // Called every time a page opens, so a backdrop built before the picture was ready still gets it.
    public static void FillBackdrop(RawImage raw)
    {
        var bgGo = GameObject.Find("Background");
        var img = bgGo != null ? bgGo.GetComponent<Image>() : null;
        var s = img != null ? img.sprite : null;
        if (s == null) { raw.texture = null; raw.color = new Color(0.05f, 0.04f, 0.035f, 1f); return; }

        if (blurred == null || blurredFrom != s)
        {
            // shrink the picture step by step on the GPU, then let bilinear filtering stretch it back: a soft blur
            Texture cur = s.texture;
            RenderTexture prev = null;
            int w = s.texture.width, h = s.texture.height;
            for (int div = 2; div <= 16; div *= 2)
            {
                var step = RenderTexture.GetTemporary(Mathf.Max(1, w / div), Mathf.Max(1, h / div), 0);
                step.filterMode = FilterMode.Bilinear;
                Graphics.Blit(cur, step);
                if (prev != null) RenderTexture.ReleaseTemporary(prev);
                prev = step; cur = step;
            }
            // grow back up in two bilinear steps, so the stretch to full screen is smooth instead of blocky
            var up = RenderTexture.GetTemporary(Mathf.Max(1, w / 8), Mathf.Max(1, h / 8), 0);
            up.filterMode = FilterMode.Bilinear;
            Graphics.Blit(prev, up);
            RenderTexture.ReleaseTemporary(prev);
            var final = new RenderTexture(Mathf.Max(1, w / 4), Mathf.Max(1, h / 4), 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Graphics.Blit(up, final);
            RenderTexture.ReleaseTemporary(up);
            if (blurred != null) UnityEngine.Object.Destroy(blurred);
            blurred = final;
            blurredFrom = s;
        }
        raw.texture = blurred;
        var tr = s.textureRect;
        raw.uvRect = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tr.width / s.texture.width, tr.height / s.texture.height);
        raw.color = new Color(0.40f, 0.38f, 0.36f, 1f);
    }

    public static Image Overlay(Transform parent, float alpha)
    {
        var o = Img("Darken", parent, null);
        Stretch(o.rectTransform);
        o.color = new Color(0.03f, 0.025f, 0.02f, alpha);
        o.raycastTarget = true;   // blocks clicks to the shelter underneath
        return o;
    }

    public static string HungerWord(float fullness)
    {
        if (fullness >= 70f) return "well fed";
        if (fullness >= 50f) return "fed";
        if (fullness >= 30f) return "hungry";
        return "starving";
    }

    public static string IllLine(GroupData g)
    {
        if (g.sick <= 0 && g.severe <= 0) return "";
        string s = "";
        if (g.sick > 0) s = (g.sick == 1 ? "one is" : Num(g.sick) + " are") + " coughing";
        if (g.severe > 0) s += (s.Length > 0 ? ", " : "") + (g.severe == 1 ? "one has" : Num(g.severe) + " have") + " a fever that won't break";
        return char.ToUpper(s[0]) + s.Substring(1) + ".";
    }

    public static string Num(int n)
    {
        string[] w = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
        return n >= 0 && n < w.Length ? w[n] : n.ToString();
    }
}

// ====================================================================== text button with underline + hover

public class SkinButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    Text label;
    Image underline;
    Action onClick;
    Color baseColor = ShelterSkin.Cream;
    bool hover, forced, interactable = true, selected;
    float scale = 1f;

    public RectTransform Rect { get { return (RectTransform)transform; } }

    public static SkinButton Create(Transform parent, Font font, string text, int size, Action click, Color? color = null)
    {
        var rt = Skin.Rect("Button_" + text, parent);
        var b = rt.gameObject.AddComponent<SkinButton>();
        // invisible graphic so the whole rect (not just the glyphs) catches the mouse
        var hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);
        b.label = Skin.Label("Text", rt, font, size, ShelterSkin.Cream, TextAnchor.MiddleLeft);
        Skin.Stretch(b.label.rectTransform);
        b.underline = Skin.Img("Underline", rt, null);
        var u = b.underline.rectTransform;
        u.anchorMin = new Vector2(0, 0); u.anchorMax = new Vector2(1, 0); u.pivot = new Vector2(0, 0);
        u.anchoredPosition = new Vector2(0, -4); u.sizeDelta = new Vector2(0, 2);
        b.underline.raycastTarget = false;
        b.onClick = click;
        if (color.HasValue) b.baseColor = color.Value;
        b.SetText(text);
        return b;
    }

    public bool Interactable
    {
        get { return interactable; }
        set { interactable = value; if (!value) hover = false; Apply(); }
    }

    public bool Selected { get { return selected; } set { selected = value; Apply(); } }

    public void SetOnClick(Action a) { onClick = a; }

    public void SetText(string s)
    {
        label.text = s;
        Fit();
        Apply();
    }

    // The clickable area and the underline follow the text width (called again after layout in Start).
    void Fit()
    {
        var rt = Rect;
        rt.sizeDelta = new Vector2(label.preferredWidth + 4f, Mathf.Max(rt.sizeDelta.y, label.fontSize * 1.5f));
    }

    void Start() { Fit(); }

    public void ForceHover(bool on) { forced = on; Apply(); }

    public void OnPointerEnter(PointerEventData e) { if (interactable) { hover = true; Apply(); } }
    public void OnPointerExit(PointerEventData e) { hover = false; Apply(); }
    public void OnPointerClick(PointerEventData e)
    {
        if (!interactable || e.button != PointerEventData.InputButton.Left) return;
        if (onClick != null) onClick();
    }

    void OnDisable() { hover = false; scale = 1f; transform.localScale = Vector3.one; }

    void Apply()
    {
        if (label == null) return;
        bool lit = interactable && (hover || forced || selected);
        Color c = !interactable ? new Color(baseColor.r, baseColor.g, baseColor.b, 0.35f) : lit ? ShelterSkin.Amber : baseColor;
        label.color = c;
        underline.color = !interactable ? new Color(c.r, c.g, c.b, 0.15f) : lit ? ShelterSkin.Amber : new Color(c.r, c.g, c.b, 0.55f);
        underline.rectTransform.sizeDelta = new Vector2(0, lit ? 3f : 1.5f);
    }

    void Update()
    {
        float target = interactable && (hover || forced) ? 1.07f : 1f;
        if (Mathf.Abs(scale - target) > 0.001f)
        {
            scale = Mathf.MoveTowards(scale, target, Time.unscaledDeltaTime * 0.8f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

// ====================================================================== thermometer

public class Thermometer : MonoBehaviour
{
    Image fill, bulb, frost;
    float shown = -1f, target;

    public static float Cold01(float temp) { return Mathf.Clamp01(-temp / 30f); }

    public static Thermometer Create(Transform parent, Vector2 topLeft)
    {
        var rt = Skin.Rect("Thermometer", parent);
        Skin.Place(rt, new Vector2(0, 1), new Vector2(0, 1), topLeft, new Vector2(28, 64));
        var t = rt.gameObject.AddComponent<Thermometer>();

        t.frost = Skin.Img("Frost", rt, Skin.SoftCircle);
        Skin.Place(t.frost.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 26), new Vector2(110, 110));
        t.frost.raycastTarget = false;

        var tube = Skin.Img("Tube", rt, null);
        Skin.Place(tube.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(10, 48));
        tube.color = new Color(0, 0, 0, 0.45f);
        tube.raycastTarget = false;
        var edge = tube.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(ShelterSkin.Cream.r, ShelterSkin.Cream.g, ShelterSkin.Cream.b, 0.8f);
        edge.effectDistance = new Vector2(1.5f, -1.5f);

        t.fill = Skin.Img("Fill", tube.transform, null);
        var f = t.fill.rectTransform;
        f.anchorMin = new Vector2(0, 0); f.anchorMax = new Vector2(1, 0.5f); f.offsetMin = new Vector2(2, 0); f.offsetMax = new Vector2(-2, 0);
        t.fill.raycastTarget = false;

        var ring = Skin.Img("BulbRing", rt, Skin.Circle);
        Skin.Place(ring.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(24, 24));
        ring.color = new Color(ShelterSkin.Cream.r, ShelterSkin.Cream.g, ShelterSkin.Cream.b, 0.8f);
        ring.raycastTarget = false;
        t.bulb = Skin.Img("Bulb", rt, Skin.Circle);
        Skin.Place(t.bulb.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(19, 19));
        t.bulb.raycastTarget = false;

        for (int i = 0; i < 4; i++)
        {
            var tick = Skin.Img("Tick", rt, null);
            Skin.Place(tick.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(8, 22 + i * 11), new Vector2(i % 2 == 0 ? 7 : 4, 1.5f));
            tick.color = new Color(ShelterSkin.Cream.r, ShelterSkin.Cream.g, ShelterSkin.Cream.b, 0.6f);
            tick.raycastTarget = false;
        }
        return t;
    }

    public void Set(float cold01) { target = cold01; if (shown < 0f) { shown = cold01; Draw(); } }

    void Update()
    {
        if (Mathf.Abs(shown - target) > 0.001f)
        {
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 0.12f);   // the mercury sinks slowly
            Draw();
        }
    }

    void Draw()
    {
        // warm (red-orange) when mild, pale ice blue when bitter
        Color c = Color.Lerp(new Color(0.92f, 0.45f, 0.30f), new Color(0.62f, 0.83f, 1f), shown);
        fill.color = c;
        bulb.color = c;
        var f = fill.rectTransform;
        f.anchorMax = new Vector2(1, Mathf.Lerp(0.85f, 0.10f, shown));
        frost.color = new Color(0.62f, 0.83f, 1f, Mathf.Lerp(0f, 0.45f, shown * shown));
    }
}

// ====================================================================== night page: rations and medicine

public class NightPage : MonoBehaviour
{
    Font font;
    BunkerUI ui;
    BunkerManager mgr;

    Text title, ledger, hint;
    SkinButton backBtn, sleepBtn;
    RawImage backdrop;
    readonly Column[] cols = new Column[2];

    class Column
    {
        public RectTransform root;
        public Image portrait;
        public Text name, state;
        public SkinButton[] rations = new SkinButton[3];
        public Text medLabel, medCount, kitLabel, kitCount;
        public SkinButton medMinus, medPlus, kitMinus, kitPlus;
        public int ration = -1, pills, kits;
    }

    public static NightPage Create(Transform parent, Font font, BunkerUI ui, BunkerManager mgr)
    {
        var rt = Skin.Rect("NightPage", parent);
        Skin.Stretch(rt);
        var p = rt.gameObject.AddComponent<NightPage>();
        p.font = font; p.ui = ui; p.mgr = mgr;
        p.Build();
        rt.gameObject.SetActive(false);
        return p;
    }

    void Build()
    {
        backdrop = Skin.Backdrop(transform);
        title = Skin.Label("Title", transform, font, 46, ShelterSkin.Cream, TextAnchor.UpperCenter);
        Skin.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(1200, 60));
        var sub = Skin.Label("Subtitle", transform, font, 26, ShelterSkin.Dim, TextAnchor.UpperCenter);
        Skin.Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -124), new Vector2(1400, 40));
        sub.text = "Who eats tonight, and who gets the medicine?";

        for (int i = 0; i < 2; i++) cols[i] = BuildColumn(i, i == 0 ? 0.28f : 0.72f);

        ledger = Skin.Label("Ledger", transform, font, 30, ShelterSkin.Cream, TextAnchor.MiddleCenter);
        Skin.Place(ledger.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(1600, 44));
        hint = Skin.Label("Hint", transform, font, 24, ShelterSkin.Danger, TextAnchor.MiddleCenter);
        Skin.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 144), new Vector2(1600, 36));

        backBtn = SkinButton.Create(transform, font, "←  Back", 32, Hide);
        Skin.Place(backBtn.Rect, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 50), new Vector2(10, 50));
        sleepBtn = SkinButton.Create(transform, font, "Go to sleep  →", 38, Confirm, ShelterSkin.Amber);
        Skin.Place(sleepBtn.Rect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 50), new Vector2(10, 56));
    }

    Column BuildColumn(int g, float x)
    {
        var c = new Column();
        c.root = Skin.Rect("Column" + g, transform);
        Skin.Place(c.root, new Vector2(x, 1), new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(720, 700));

        c.portrait = Skin.Portrait(c.root, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(210, 260));
        c.name = Skin.Label("Name", c.root, font, 38, ShelterSkin.Cream, TextAnchor.UpperCenter);
        Skin.Place(c.name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -268), new Vector2(700, 50));
        c.state = Skin.Label("State", c.root, font, 24, ShelterSkin.Dim, TextAnchor.UpperCenter);
        c.state.horizontalOverflow = HorizontalWrapMode.Wrap;
        Skin.Place(c.state.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(640, 70));

        var rl = Skin.Label("RationLabel", c.root, font, 22, ShelterSkin.Dim, TextAnchor.MiddleCenter);
        Skin.Place(rl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -410), new Vector2(400, 30));
        rl.text = "rations";
        for (int k = 0; k < 3; k++)
        {
            int kk = k;
            c.rations[k] = SkinButton.Create(c.root, font, "", 32, () => { c.ration = kk; Refresh(); });
            Skin.Place(c.rations[k].Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((k - 1) * 210, -455), new Vector2(10, 46));
        }

        c.medLabel = Skin.Label("MedLabel", c.root, font, 26, ShelterSkin.Cream, TextAnchor.MiddleRight);
        Skin.Place(c.medLabel.rectTransform, new Vector2(0.5f, 1), new Vector2(1, 0.5f), new Vector2(60, -530), new Vector2(420, 40));
        c.medMinus = SkinButton.Create(c.root, font, "−", 34, () => { c.pills--; Refresh(); });
        Skin.Place(c.medMinus.Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(100, -530), new Vector2(10, 44));
        c.medCount = Skin.Label("MedCount", c.root, font, 28, ShelterSkin.Cream, TextAnchor.MiddleCenter);
        Skin.Place(c.medCount.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(160, -530), new Vector2(90, 40));
        c.medPlus = SkinButton.Create(c.root, font, "+", 34, () => { c.pills++; Refresh(); });
        Skin.Place(c.medPlus.Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(222, -530), new Vector2(10, 44));

        c.kitLabel = Skin.Label("KitLabel", c.root, font, 26, ShelterSkin.Cream, TextAnchor.MiddleRight);
        Skin.Place(c.kitLabel.rectTransform, new Vector2(0.5f, 1), new Vector2(1, 0.5f), new Vector2(60, -585), new Vector2(420, 40));
        c.kitMinus = SkinButton.Create(c.root, font, "−", 34, () => { c.kits--; Refresh(); });
        Skin.Place(c.kitMinus.Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(100, -585), new Vector2(10, 44));
        c.kitCount = Skin.Label("KitCount", c.root, font, 28, ShelterSkin.Cream, TextAnchor.MiddleCenter);
        Skin.Place(c.kitCount.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(160, -585), new Vector2(90, 40));
        c.kitPlus = SkinButton.Create(c.root, font, "+", 34, () => { c.kits++; Refresh(); });
        Skin.Place(c.kitPlus.Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(222, -585), new Vector2(10, 44));
        return c;
    }

    // Every night starts blank: nothing chosen, no medicine handed out.
    public void Open()
    {
        foreach (var c in cols) { c.ration = -1; c.pills = 0; c.kits = 0; }
        for (int i = 0; i < 2; i++) if (GameState.Group(i).headcount <= 0) cols[i].ration = 0;
        Skin.FillBackdrop(backdrop);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Refresh();
    }

    public void Hide() { gameObject.SetActive(false); }

    static int Need(GroupData g, int ration)
    {
        if (ration <= 0 || g.headcount <= 0) return 0;
        return Mathf.CeilToInt(g.headcount * (ration == 2 ? 1f : 0.5f));
    }

    void Refresh()
    {
        title.text = "Night " + GameState.Day;
        int foodUse = 0;

        // clamp medicine so the two columns never hand out more than there is
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i); var c = cols[i]; var o = cols[1 - i];
            c.pills = Mathf.Clamp(c.pills, 0, Mathf.Min(g.sick, GameState.Medicine - o.pills));
            c.kits = Mathf.Clamp(c.kits, 0, Mathf.Min(g.severe, GameState.MedicalKits - o.kits));
        }

        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i); var c = cols[i]; var o = cols[1 - i];
            bool alive = g.headcount > 0;
            c.portrait.transform.parent.gameObject.SetActive(alive);
            if (alive) Skin.SetCover(c.portrait, ShelterSkin.PortraitFor(ui, i));
            c.name.text = (i == 0 ? "The family" : "The outsiders") + "  ·  " + g.headcount;
            c.state.text = alive ? char.ToUpper(Skin.HungerWord(g.fullness)[0]) + Skin.HungerWord(g.fullness).Substring(1) + ". " + Skin.IllLine(g) : "Nobody left.";

            string[] names = { "None", "Half", "Full" };
            for (int k = 0; k < 3; k++)
            {
                int cost = Need(g, k);
                c.rations[k].SetText(names[k] + (k > 0 && alive ? "  (" + cost + ")" : ""));
                c.rations[k].Selected = c.ration == k;
                c.rations[k].Interactable = alive;
            }
            foodUse += Need(g, c.ration);

            bool showMed = alive && g.sick > 0;
            c.medLabel.gameObject.SetActive(showMed); c.medCount.gameObject.SetActive(showMed);
            c.medMinus.gameObject.SetActive(showMed); c.medPlus.gameObject.SetActive(showMed);
            if (showMed)
            {
                c.medLabel.text = "Medicine for the coughing";
                c.medCount.text = c.pills + " / " + g.sick;
                c.medMinus.Interactable = c.pills > 0;
                c.medPlus.Interactable = c.pills < g.sick && c.pills + o.pills < GameState.Medicine;
            }
            bool showKit = alive && g.severe > 0;
            c.kitLabel.gameObject.SetActive(showKit); c.kitCount.gameObject.SetActive(showKit);
            c.kitMinus.gameObject.SetActive(showKit); c.kitPlus.gameObject.SetActive(showKit);
            if (showKit)
            {
                c.kitLabel.text = "Medical kit for the fever";
                c.kitCount.text = c.kits + " / " + g.severe;
                c.kitMinus.Interactable = c.kits > 0;
                c.kitPlus.Interactable = c.kits < g.severe && c.kits + o.kits < GameState.MedicalKits;
            }
        }

        int food = GameState.Food;
        int left = food - foodUse;
        int pills = cols[0].pills + cols[1].pills, kits = cols[0].kits + cols[1].kits;
        ledger.text = "Food " + food + " → " + Mathf.Max(0, left)
                    + "        Medicine " + GameState.Medicine + " → " + (GameState.Medicine - pills)
                    + "        Kits " + GameState.MedicalKits + " → " + (GameState.MedicalKits - kits);

        bool chosen = cols[0].ration >= 0 && cols[1].ration >= 0;
        sleepBtn.Interactable = chosen;
        if (!chosen) { hint.color = ShelterSkin.Dim; hint.text = "Choose rations for both groups."; }
        else if (left < 0) { hint.color = ShelterSkin.Danger; hint.text = "There isn't enough food for that. The family eats first; the rest will go short."; }
        else hint.text = "";
    }

    void Confirm()
    {
        if (cols[0].ration < 0 || cols[1].ration < 0) return;
        for (int i = 0; i < 2; i++)
        {
            mgr.SetRation(i, (Ration)cols[i].ration);
            mgr.TreatSome(i, cols[i].pills, cols[i].kits);
        }
        Hide();
        mgr.EndDay();
    }
}

// ====================================================================== night event

public class EventPage : MonoBehaviour
{
    Font font;
    BunkerUI ui;
    RawImage backdrop;
    Image portrait;
    Text body;
    readonly SkinButton[] options = new SkinButton[3];
    Coroutine typing;
    string fullText;
    bool skipTyping;
    const float TypeSpeed = 55f;

    public static EventPage Create(Transform parent, Font font, BunkerUI ui)
    {
        var rt = Skin.Rect("EventPage", parent);
        Skin.Stretch(rt);
        var p = rt.gameObject.AddComponent<EventPage>();
        p.font = font; p.ui = ui;
        p.Build();
        rt.gameObject.SetActive(false);
        return p;
    }

    void Build()
    {
        backdrop = Skin.Backdrop(transform);
        backdrop.gameObject.AddComponent<ClickCatcher>().onClick = () => skipTyping = true;
        portrait = Skin.Portrait(transform, new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(330, 410));
        body = Skin.Label("Body", transform, font, 34, ShelterSkin.Cream, TextAnchor.UpperCenter);
        body.horizontalOverflow = HorizontalWrapMode.Wrap;
        body.lineSpacing = 1.15f;
        Skin.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1300, 220));
        for (int i = 0; i < 3; i++)
        {
            options[i] = SkinButton.Create(transform, font, "", 36, null);
            Skin.Place(options[i].Rect, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 230 - i * 66), new Vector2(10, 52));
        }
    }

    public void Hide() { if (typing != null) StopCoroutine(typing); gameObject.SetActive(false); }

    public void Show(EventCard card, Action onDone)
    {
        Skin.FillBackdrop(backdrop);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        var sprite = card.portraitGroup >= 0 ? ShelterSkin.PortraitFor(ui, card.portraitGroup) : null;
        portrait.transform.parent.gameObject.SetActive(sprite != null);
        if (sprite != null) Skin.SetCover(portrait, sprite);

        // without a portrait the text moves up to the middle of the screen
        body.rectTransform.anchoredPosition = new Vector2(0, sprite != null ? -30 : 160);

        for (int i = 0; i < options.Length; i++)
        {
            if (i < card.options.Count)
            {
                int idx = i;
                options[i].gameObject.SetActive(true);
                options[i].SetText((i + 1) + ".  " + card.options[i].label);
                options[i].Selected = false;
                options[i].SetOnClick(() => Choose(card, idx, onDone));
            }
            else options[i].gameObject.SetActive(false);
        }
        Type(card.text);
    }


    void Choose(EventCard card, int idx, Action onDone)
    {
        var opt = card.options[idx];
        var before = Snap.Take();
        if (opt.apply != null) opt.apply();
        var after = Snap.Take();
        for (int i = 1; i < options.Length; i++) options[i].gameObject.SetActive(false);
        options[0].SetText("Continue  →");
        options[0].SetOnClick(() => { Hide(); onDone(); });
        string summary = Snap.Describe(before, after);
        Type(opt.result, summary.Length > 0 ? "\n\n<size=24><color=#CDC4BA>" + summary + "</color></size>" : "");
        ui.Refresh();
    }

    // What an event choice changed: supplies and people as numbers, trust only in words (it is never shown as a number).
    struct Snap
    {
        public int food, med, kits, fam, outs, locked;
        public float famTrust, outTrust;

        public static Snap Take()
        {
            return new Snap
            {
                food = GameState.Food, med = GameState.Medicine, kits = GameState.MedicalKits,
                fam = GameState.Family.headcount + (GameState.Away != null && GameState.Away.group == 0 ? GameState.Away.count : 0),
                outs = GameState.Outsiders.headcount + (GameState.Away != null && GameState.Away.group == 1 ? GameState.Away.count : 0),
                locked = GameState.LockedDay, famTrust = GameState.Family.satisfaction, outTrust = GameState.Outsiders.satisfaction
            };
        }

        static void Num(System.Collections.Generic.List<string> parts, string what, int d)
        {
            if (d != 0) parts.Add(what + " " + (d > 0 ? "+" + d : "−" + (-d)));
        }

        static string Trust(string who, float d)
        {
            if (d >= 6f) return who + " seem much warmer towards you.";
            if (d >= 2f) return who + " seem a little warmer towards you.";
            if (d <= -6f) return who + " have turned cold towards you.";
            if (d <= -2f) return who + " seem a little colder towards you.";
            return null;
        }

        public static string Describe(Snap a, Snap b)
        {
            var nums = new System.Collections.Generic.List<string>();
            Num(nums, "Food", b.food - a.food);
            Num(nums, "Medicine", b.med - a.med);
            Num(nums, "Kits", b.kits - a.kits);
            Num(nums, "Family", b.fam - a.fam);
            Num(nums, "Outsiders", b.outs - a.outs);
            var lines = new System.Collections.Generic.List<string>();
            if (nums.Count > 0) lines.Add(string.Join("     ", nums.ToArray()));
            var words = new System.Collections.Generic.List<string>();
            var fw = Trust("The family", b.famTrust - a.famTrust); if (fw != null) words.Add(fw);
            var ow = Trust("The outsiders", b.outTrust - a.outTrust); if (ow != null) words.Add(ow);
            if (b.locked != a.locked && b.locked == GameState.Day + 1) words.Add("You won't be able to go out tomorrow.");
            if (words.Count > 0) lines.Add(string.Join("  ", words.ToArray()));
            return string.Join("\n", lines.ToArray());
        }
    }

    string suffix = "";

    void Type(string s, string after = "")
    {
        fullText = s ?? "";
        suffix = after ?? "";
        if (typing != null) StopCoroutine(typing);
        typing = StartCoroutine(TypeRoutine());
    }

    IEnumerator TypeRoutine()
    {
        skipTyping = false;
        foreach (var o in options) if (o.gameObject.activeSelf) o.Interactable = false;
        float n = 0f;
        while (n < fullText.Length && !skipTyping)
        {
            n += Time.unscaledDeltaTime * TypeSpeed;
            body.text = fullText.Substring(0, Mathf.Min(fullText.Length, (int)n));
            yield return null;
        }
        body.text = fullText + suffix;    // the consequences appear once the text is done
        foreach (var o in options) if (o.gameObject.activeSelf) o.Interactable = true;
        typing = null;
    }
}

public class ClickCatcher : MonoBehaviour, IPointerClickHandler
{
    public Action onClick;
    public void OnPointerClick(PointerEventData e) { if (onClick != null) onClick(); }
}

// ====================================================================== group card (look only)

public class CardPage : MonoBehaviour
{
    Font font;
    BunkerUI ui;
    Image portrait;
    Text title, people, quote, ill;
    Image fedBar, trustBar;
    int current = -1;

    public static CardPage Create(Transform parent, Font font, BunkerUI ui)
    {
        var rt = Skin.Rect("CardPage", parent);
        Skin.Stretch(rt);
        var p = rt.gameObject.AddComponent<CardPage>();
        p.font = font; p.ui = ui;
        p.Build();
        rt.gameObject.SetActive(false);
        return p;
    }

    void Build()
    {
        var dark = Skin.Overlay(transform, 0.70f);
        dark.gameObject.AddComponent<ClickCatcher>().onClick = Hide;
        portrait = Skin.Portrait(transform, new Vector2(0.5f, 0.5f), new Vector2(-330, 20), new Vector2(380, 470));

        title = Skin.Label("Title", transform, font, 46, ShelterSkin.Cream, TextAnchor.UpperLeft);
        Skin.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(-80, 230), new Vector2(760, 60));
        people = Skin.Label("People", transform, font, 26, ShelterSkin.Dim, TextAnchor.UpperLeft);
        people.horizontalOverflow = HorizontalWrapMode.Wrap;
        Skin.Place(people.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(-80, 166), new Vector2(760, 70));
        quote = Skin.Label("Quote", transform, font, 30, ShelterSkin.Cream, TextAnchor.UpperLeft);
        quote.horizontalOverflow = HorizontalWrapMode.Wrap;
        quote.fontStyle = FontStyle.Italic;
        quote.lineSpacing = 1.15f;
        Skin.Place(quote.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(-80, 90), new Vector2(760, 150));

        fedBar = Bar("Fed", -90);
        trustBar = Bar("Trust", -140);

        ill = Skin.Label("Ill", transform, font, 26, ShelterSkin.Danger, TextAnchor.UpperLeft);
        ill.horizontalOverflow = HorizontalWrapMode.Wrap;
        Skin.Place(ill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(-80, -180), new Vector2(760, 70));

        var close = SkinButton.Create(transform, font, "Close", 30, Hide);
        Skin.Place(close.Rect, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-80, -290), new Vector2(10, 46));
    }

    Image Bar(string label, float y)
    {
        var l = Skin.Label(label + "Label", transform, font, 24, ShelterSkin.Dim, TextAnchor.MiddleLeft);
        Skin.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-80, y), new Vector2(120, 30));
        l.text = label.ToLower();
        var track = Skin.Img(label + "Track", transform, null);
        Skin.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(40, y), new Vector2(420, 3));
        track.color = new Color(ShelterSkin.Cream.r, ShelterSkin.Cream.g, ShelterSkin.Cream.b, 0.25f);
        track.raycastTarget = false;
        var fill = Skin.Img(label + "Fill", track.transform, null);
        var f = fill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(0.5f, 1); f.offsetMin = new Vector2(0, -1); f.offsetMax = new Vector2(0, 1);
        fill.raycastTarget = false;
        return fill;
    }

    public void Open(int group)
    {
        current = group;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Refresh(true);
    }

    public void Hide() { current = -1; gameObject.SetActive(false); }

    public void Refresh(bool newLine)
    {
        if (current < 0 || GameState.Family == null) return;
        var g = GameState.Group(current);
        title.text = current == 0 ? "The family" : "The outsiders";
        string ppl = g.headcount > 0 ? Skin.Num(g.headcount) + (g.headcount == 1 ? " person" : " people") + " at home, " + Skin.HungerWord(g.fullness) + "." : "Nobody is left.";
        var away = GameState.Away;
        if (away != null && away.group == current)
            ppl += " " + Skin.Num(away.count) + " out at the " + away.location + ", back on day " + away.returnDay + ".";
        people.text = char.ToUpper(ppl[0]) + ppl.Substring(1);
        if (newLine) quote.text = g.headcount > 0 ? "“" + DescriptionPool.Get(g, current) + "”" : "";
        Skin.SetCover(portrait, g.headcount > 0 ? ShelterSkin.PortraitFor(ui, current) : null);
        SetBar(fedBar, g.fullness, g.fullness < GameConfig.WarnFullness);
        SetBar(trustBar, g.satisfaction, g.satisfaction < GameConfig.WarnSatisfaction);
        ill.text = Skin.IllLine(g);
    }

    static void SetBar(Image fill, float v, bool warn)
    {
        var f = fill.rectTransform;
        f.anchorMax = new Vector2(Mathf.Clamp01(v / 100f), 1);
        fill.color = warn ? ShelterSkin.Danger : ShelterSkin.Amber;
    }
}

// ====================================================================== ending

public class EndingPage : MonoBehaviour
{
    Font font;
    Text title, tier, body;
    SkinButton again;
    Action restart;

    // The good ending shows its picture first (Resources/Ending/Good), then darkens it and brings the text in.
    const string GoodPicture = "Ending/Good";
    const float PictureFade = 1.5f, PictureHold = 3.5f, TextFade = 1.4f;
    const float TextDarken = 0.78f;
    RawImage picture;
    Image darken;
    CanvasGroup content;
    Coroutine reveal;
    bool skip;

    public static EndingPage Create(Transform parent, Font font)
    {
        var rt = Skin.Rect("EndingPage", parent);
        Skin.Stretch(rt);
        var p = rt.gameObject.AddComponent<EndingPage>();
        p.font = font;
        p.Build();
        rt.gameObject.SetActive(false);
        return p;
    }

    void Build()
    {
        // full-screen picture behind everything (only used by the good ending)
        var pr = Skin.Rect("Picture", transform);
        Skin.Stretch(pr);
        picture = pr.gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        var fit = pr.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;
        pr.gameObject.SetActive(false);

        darken = Skin.Overlay(transform, 0.88f);

        var c = Skin.Rect("Content", transform);
        Skin.Stretch(c);
        content = c.gameObject.AddComponent<CanvasGroup>();
        // the texts and the button live in Content, so they can fade together

        tier = Skin.Label("Tier", c, font, 26, ShelterSkin.Dim, TextAnchor.UpperCenter);
        Skin.Place(tier.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1200, 40));
        title = Skin.Label("Title", c, font, 66, ShelterSkin.Amber, TextAnchor.UpperCenter);
        Skin.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(1600, 90));
        body = Skin.Label("Body", c, font, 30, ShelterSkin.Cream, TextAnchor.UpperCenter);
        body.horizontalOverflow = HorizontalWrapMode.Wrap;
        body.lineSpacing = 1.2f;
        body.resizeTextForBestFit = true;      // a long ending (afterwards + the dead) shrinks instead of running under the button
        body.resizeTextMinSize = 20;
        body.resizeTextMaxSize = 30;
        body.verticalOverflow = VerticalWrapMode.Truncate;
        Skin.Place(body.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(1200, 560));
        again = SkinButton.Create(c, font, "Play again  →", 36, () => { if (restart != null) restart(); }, ShelterSkin.Amber);
        Skin.Place(again.Rect, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(10, 54));
    }

    public void Show(EndingResult e, Action onRestart, string buttonText = null)
    {
        restart = onRestart;
        again.SetText(buttonText ?? "Play again  →");
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        tier.text = e.tier == "Good" ? "a good ending" : e.tier == "Mixed" ? "a bittersweet ending" : "a bad ending";
        title.text = e.title;
        body.text = e.body;

        if (reveal != null) { StopCoroutine(reveal); reveal = null; }
        var tex = e.id == "good" ? Resources.Load<Texture2D>(GoodPicture) : null;
        if (tex != null)
        {
            picture.texture = tex;
            picture.GetComponent<AspectRatioFitter>().aspectRatio = (float)tex.width / tex.height;
            reveal = StartCoroutine(Reveal());
        }
        else
        {
            picture.gameObject.SetActive(false);
            reveal = StartCoroutine(FadeToBlack());
        }
    }

    // Bittersweet and bad endings: the house fades out to black, then the words come up. It is over.
    IEnumerator FadeToBlack()
    {
        skip = false;
        SetContent(0f);
        float t = 0f;
        const float fade = 1.6f, words = 1.2f;
        while (t < fade + words)
        {
            t += Time.unscaledDeltaTime;
            if (skip) t = fade + words;
            SetDarken(Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, t / fade)));
            SetContent(Mathf.Clamp01((t - fade) / words));
            yield return null;
        }
        SetDarken(1f);
        SetContent(1f);
        reveal = null;
    }

    public void Hide()
    {
        if (reveal != null) { StopCoroutine(reveal); reveal = null; }
        gameObject.SetActive(false);
    }

    void SetDarken(float a) { var col = darken.color; col.a = a; darken.color = col; }

    void SetContent(float a)
    {
        content.alpha = a;
        content.interactable = content.blocksRaycasts = a >= 0.99f;
    }

    void Update()
    {
        if (reveal == null) return;
        bool click;
#if ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        click = (mouse != null && mouse.leftButton.wasPressedThisFrame)
             || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame));
#else
        click = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape);
#endif
        if (click) skip = true;
    }

    // Black -> the picture fades in and slowly pushes in -> it darkens and the text rises over it.
    IEnumerator Reveal()
    {
        skip = false;
        picture.gameObject.SetActive(true);
        picture.color = new Color(1, 1, 1, 0);
        picture.rectTransform.localScale = Vector3.one;
        SetDarken(1f);
        SetContent(0f);

        const float zoomTime = 30f;   // the push-in keeps going slowly while the text is up
        float t = 0f;
        float textStart = PictureFade + PictureHold;
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (skip && t < textStart) { t = textStart; skip = false; }

            picture.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.08f, Mathf.SmoothStep(0f, 1f, t / zoomTime));
            float inA = Mathf.Clamp01(t / PictureFade);
            picture.color = new Color(1, 1, 1, inA);

            if (t < textStart) SetDarken(1f - inA);
            else
            {
                float k = Mathf.Clamp01((t - textStart) / TextFade);
                SetDarken(Mathf.Lerp(0f, TextDarken, k));
                SetContent(k);
            }
            if (t >= zoomTime) break;
            yield return null;
        }
        reveal = null;
    }
}
