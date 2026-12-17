using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// First-time tips, shown one at a time as a small card on top of everything (shelter, map and scavenging).
// Each tip shows once per player. "Skip all tips" silences the rest. Both reset when Play is pressed on the title screen,
// so the next person at the stand sees them again; "Play again" after an ending keeps them as they are.
// While a tip is up the game is paused (Time.timeScale = 0), so the scavenging clock never runs behind a tip.
public static class Tips
{
    static readonly HashSet<string> seen = new HashSet<string>();
    static bool skipAll;
    static TipCard open;

    struct Pending { public string id, title, body; public Font font; public Action done; }
    static readonly Queue<Pending> queue = new Queue<Pending>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { seen.Clear(); skipAll = false; open = null; queue.Clear(); }

    public static void ResetAll() { seen.Clear(); skipAll = false; queue.Clear(); }

    public static bool Export(System.Collections.Generic.List<string> seenOut) { seenOut.AddRange(seen); return skipAll; }

    public static void Import(System.Collections.Generic.List<string> seenIn, bool skipped)
    {
        seen.Clear();
        if (seenIn != null) foreach (var id in seenIn) seen.Add(id);
        skipAll = skipped;
        queue.Clear();
    }

    public static bool IsOpen { get { return open != null; } }
    public static bool Skipped { get { return skipAll; } }
    public static bool Seen(string id) { return skipAll || seen.Contains(id); }
    public static void MarkSeen(string id) { seen.Add(id); }
    public static void SkipAllNow() { skipAll = true; }

    // Shows the tip if this player hasn't seen it yet; onClosed runs either way (immediately if nothing is shown).
    public static void Show(string id, string title, string body, Font font, Action onClosed = null)
    {
        if (Seen(id)) { if (onClosed != null) onClosed(); return; }
        seen.Add(id);
        var p = new Pending { id = id, title = title, body = body, font = font, done = onClosed };
        if (open != null) { queue.Enqueue(p); return; }
        Open(p);
    }

    // The card was destroyed without being closed (scene change): forget it so nothing stays paused or blocked.
    public static void Abandoned() { open = null; queue.Clear(); }

    static void Open(Pending p)
    {
        open = TipCard.Create(p.title, p.body, p.font, skip => Closed(skip, p.done));
    }

    static void Closed(bool skip, Action done)
    {
        open = null;
        if (skip) skipAll = true;
        if (done != null) done();
        while (queue.Count > 0)
        {
            var next = queue.Dequeue();
            if (skipAll) { if (next.done != null) next.done(); continue; }
            Open(next);
            return;
        }
    }
}

public class TipCard : MonoBehaviour
{
    Action<bool> onClose;
    float prevTimeScale = 1f;
    bool closed;

    public static TipCard Create(string title, string body, Font font, Action<bool> onClose)
    {
        var go = new GameObject("TipCard");
        var card = go.AddComponent<TipCard>();
        card.onClose = onClose;
        card.Build(title, body, font);
        card.prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;     // pause the game (and the scavenging clock) while the tip is up
        return card;
    }

    void Build(string title, string body, Font font)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        var dim = Skin.Img("Dim", transform, null);
        Skin.Stretch(dim.rectTransform);
        dim.color = new Color(0.02f, 0.015f, 0.01f, 0.55f);
        dim.raycastTarget = true;   // nothing underneath can be clicked while the tip is up

        var box = Skin.Box("Box", transform);   // solid panel: the tip never mixes with the page behind it
        Skin.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1100, 500));

        var label = Skin.Label("Label", transform, font, 22, ShelterSkin.Amber, TextAnchor.MiddleCenter);
        Skin.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 175), new Vector2(600, 30));
        label.text = "tip";

        var t = Skin.Label("Title", transform, font, 42, ShelterSkin.Cream, TextAnchor.MiddleCenter);
        Skin.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 128), new Vector2(1200, 56));
        t.text = title;

        var b = Skin.Label("Body", transform, font, 28, ShelterSkin.Cream, TextAnchor.UpperCenter);
        b.horizontalOverflow = HorizontalWrapMode.Wrap;
        b.lineSpacing = 1.2f;
        Skin.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 86), new Vector2(940, 260));
        b.text = body;

        var skip = SkinButton.Create(transform, font, "Skip all tips", 26, () => Close(true), ShelterSkin.Dim);
        Skin.Place(skip.Rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -215), new Vector2(10, 40));
        var ok = SkinButton.Create(transform, font, "Got it  →", 34, () => Close(false), ShelterSkin.Amber);
        Skin.Place(ok.Rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(220, -215), new Vector2(10, 50));
    }

    void Update()
    {
        bool confirm;
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        confirm = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#else
        confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
        if (confirm) Close(false);
    }

    void Close(bool skipAll)
    {
        if (closed) return;
        closed = true;
        Time.timeScale = prevTimeScale <= 0f ? 1f : prevTimeScale;
        Destroy(gameObject);
        if (onClose != null) onClose(skipAll);
    }

    void OnDestroy()
    {
        // leaving the scene with a tip open must not leave the game paused
        if (!closed)
        {
            closed = true;
            Time.timeScale = prevTimeScale <= 0f ? 1f : prevTimeScale;
            Tips.Abandoned();
        }
    }
}
