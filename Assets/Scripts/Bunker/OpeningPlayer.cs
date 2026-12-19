using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Opening slideshow played once, before day 1 in the shelter.
// Slides are loaded from Resources/Opening/Slide1..SlideN: overwrite those files to change the pictures.
// Each slide slowly zooms and pans (Ken Burns), cross-fades, and types its caption like a diary.
// Click / Space / Enter = next slide, Esc = skip the whole opening.
public class OpeningPlayer : MonoBehaviour
{
    public const string SlideFolder = "Opening/Slide";   // Resources path prefix

    static readonly string[] Captions =
    {
        "Nobody worried when the snow began. It was just another winter, until it turned into a blizzard that killed the power, buried the roads and tore the city apart. We had to save ourselves.",
        "Before the roads closed, I led my family out: my wife and son, my parents and hers, and my two cousins. The old house at the edge of town was all we had left.",
        "A few cans, some flour, a little water. It would feed nine people for a few days at most. Then the radio crackled one last time: the storm would last ten days.",
        "That first night, someone knocked. Six strangers, half-frozen, begging to come in. Every mouth I fed would be taken from my own family. I opened the door anyway.",
    };

    // Per slide: start/end zoom and pan direction (in fractions of the screen).
    // x > 0 moves the picture right (the view drifts left), y > 0 moves it up (the view drifts down).
    static readonly Vector3[] Moves =
    {
        new Vector3( 0.030f,  0.000f, 1.00f),   // 1 city: drift away from the advancing snow wall, towards the ruins
        new Vector3(-0.030f,  0.000f, 1.02f),   // 2 escape: follow the family towards the lit cabin
        new Vector3(-0.035f,  0.025f, 1.00f),   // 3 food: close in on the hand resting on the last can
        new Vector3( 0.030f, -0.020f, 1.00f),   // 4 knock: close in on the faces in the door window
    };

    const float FadeTime = 1.1f;
    const float MinSlideTime = 9f;        // a slide stays at least this long unless the player skips (3-line captions)
    const float TypeSpeed = 45f;          // characters per second

    Font font;
    AudioClip windClip, knockClip, typeClip;
    AudioSource windSource, sfxSource;
    Action onDone;

    RawImage[] layers = new RawImage[2];
    Text caption, hint;
    Image blackout;
    int front;
    bool advance, skipAll, finished;

    public static bool Playing;   // true while the opening is on screen (tips wait for it)

    public static bool HasSlides { get { return Resources.Load<Texture2D>(SlideFolder + "1") != null; } }

    public static OpeningPlayer Play(Font captionFont, AudioClip wind, AudioClip knock, AudioClip typeTick, Action done)
    {
        var go = new GameObject("Opening");
        var p = go.AddComponent<OpeningPlayer>();
        p.font = captionFont;
        p.windClip = wind;
        p.knockClip = knock;
        p.typeClip = typeTick;
        p.onDone = done;
        p.Build();
        Playing = true;
        p.StartCoroutine(p.Run());
        return p;
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;                     // above the shelter UI and the day card
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        var bg = NewRect("Black", transform);
        Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = Color.black;                     // also blocks clicks to the shelter underneath

        for (int i = 0; i < 2; i++)
        {
            var r = NewRect("Slide" + i, transform);
            Stretch(r);
            layers[i] = r.gameObject.AddComponent<RawImage>();
            layers[i].raycastTarget = false;
            layers[i].color = new Color(1, 1, 1, 0);
        }

        // dark band at the bottom so the caption always reads
        var band = NewRect("CaptionBand", transform);
        band.anchorMin = new Vector2(0, 0); band.anchorMax = new Vector2(1, 0.22f);
        band.offsetMin = band.offsetMax = Vector2.zero;
        var bandImg = band.gameObject.AddComponent<Image>();
        bandImg.color = new Color(0, 0, 0, 0.55f);
        bandImg.raycastTarget = false;

        caption = NewText("Caption", 44, new Color(0.93f, 0.90f, 0.84f), TextAnchor.MiddleCenter);
        var cr = caption.rectTransform;
        cr.anchorMin = new Vector2(0.1f, 0.03f); cr.anchorMax = new Vector2(0.9f, 0.19f);
        cr.offsetMin = cr.offsetMax = Vector2.zero;

        hint = NewText("Hint", 24, new Color(0.93f, 0.90f, 0.84f, 0.45f), TextAnchor.LowerRight);
        hint.text = "Click to continue    Esc to skip";
        var hr = hint.rectTransform;
        hr.anchorMin = new Vector2(0.6f, 0f); hr.anchorMax = new Vector2(0.985f, 0.05f);
        hr.offsetMin = hr.offsetMax = Vector2.zero;

        var bo = NewRect("Blackout", transform);
        Stretch(bo);
        blackout = bo.gameObject.AddComponent<Image>();
        blackout.color = Color.black;
        blackout.raycastTarget = false;

        windSource = gameObject.AddComponent<AudioSource>();
        windSource.loop = true; windSource.playOnAwake = false;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
    }

    void Update()
    {
        if (finished) return;
        bool next = false, esc = false;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb != null)
        {
            esc = kb.escapeKey.wasPressedThisFrame;
            next = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
        }
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) next = true;
#else
        esc = Input.GetKeyDown(KeyCode.Escape);
        next = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
#endif
        if (esc) skipAll = true;
        if (next) advance = true;
    }

    IEnumerator Run()
    {
        if (windClip != null) { windSource.clip = windClip; windSource.volume = 0f; windSource.Play(); }

        for (int i = 0; i < Captions.Length && !skipAll; i++)
        {
            var tex = Resources.Load<Texture2D>(SlideFolder + (i + 1));
            if (tex == null) continue;
            yield return ShowSlide(i, tex);
        }

        // fade everything to black, then hand over to the shelter
        float from = blackout.color.a;
        for (float t = 0; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / FadeTime;
            blackout.color = new Color(0, 0, 0, Mathf.Lerp(from, 1f, k));
            windSource.volume = Mathf.Lerp(windSource.volume, 0f, k);
            yield return null;
        }
        finished = true;
        Playing = false;
        if (onDone != null) onDone();
        Destroy(gameObject);
    }

    IEnumerator ShowSlide(int index, Texture2D tex)
    {
        advance = false;
        var img = layers[front];
        var old = layers[1 - front];
        front = 1 - front;
        img.texture = tex;
        old.transform.SetSiblingIndex(1);   // [0 black] [1 old slide] [2 new slide] [band, caption, etc?]
        img.transform.SetSiblingIndex(2);
        FitCover(img, tex);

        Vector3 mv = Moves[index % Moves.Length];
        float startZoom = mv.z, endZoom = mv.z + 0.08f;
        Vector2 pan = new Vector2(mv.x * 1920f, mv.y * 1080f);

        string text = Captions[index];
        caption.text = "";
        float shown = 0f, typed = 0f;
        bool knocked = false;
        int lastLen = 0;

        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            shown += dt;

            // cross-fade in (and the first slide lifts the blackout)
            float a = Mathf.Clamp01(shown / FadeTime);
            img.color = new Color(1, 1, 1, a);
            if (blackout.color.a > 0f) blackout.color = new Color(0, 0, 0, 1f - a);
            if (windClip != null) windSource.volume = Mathf.Max(windSource.volume, 0.35f * a);

            // Ken Burns: slow zoom + pan across the whole slide duration
            float k = Mathf.Clamp01(shown / (MinSlideTime + FadeTime));
            float e = k * k * (3f - 2f * k);
            img.rectTransform.localScale = Vector3.one * Mathf.Lerp(startZoom, endZoom, e);
            img.rectTransform.anchoredPosition = Vector2.Lerp(-pan * 0.5f, pan * 0.5f, e);

            // caption types in after the picture has appeared
            if (shown > FadeTime * 0.6f)
            {
                typed += dt * TypeSpeed;
                int len = Mathf.Min(text.Length, Mathf.FloorToInt(typed));
                if (len != lastLen)
                {
                    caption.text = text.Substring(0, len);
                    if (typeClip != null && len % 3 == 0 && text[len - 1] != ' ') sfxSource.PlayOneShot(typeClip, 0.12f);
                    lastLen = len;
                }
            }

            // the last slide: three knocks once the caption has finished
            if (index == Captions.Length - 1 && !knocked && lastLen >= text.Length && knockClip != null)
            {
                knocked = true;
                StartCoroutine(Knock());
            }

            if (skipAll) yield break;
            if (advance)
            {
                advance = false;
                if (lastLen < text.Length) { typed = text.Length; continue; }   // first click finishes the line
                break;
            }
            if (shown >= MinSlideTime + FadeTime && lastLen >= text.Length && !(index == Captions.Length - 1 && shown < MinSlideTime + FadeTime + 1.5f))
                break;
            yield return null;
        }
        old.color = new Color(1, 1, 1, 0);
    }

    IEnumerator Knock()
    {
        for (int i = 0; i < 3; i++)
        {
            sfxSource.PlayOneShot(knockClip, 0.9f);
            yield return new WaitForSecondsRealtime(i == 1 ? 0.45f : 0.3f);
        }
    }

    // Scale the picture so it covers the whole screen (like CSS background-size: cover), with a little margin for the pan.
    static void FitCover(RawImage img, Texture2D tex)
    {
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        float screenAspect = 1920f / 1080f, texAspect = (float)tex.width / tex.height;
        Vector2 size = texAspect > screenAspect ? new Vector2(1080f * texAspect, 1080f) : new Vector2(1920f, 1920f / texAspect);
        rt.sizeDelta = size * 1.06f;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    Text NewText(string name, int size, Color c, TextAnchor anchor)
    {
        var rt = NewRect(name, transform);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.8f);
        sh.effectDistance = new Vector2(2, -2);
        return t;
    }
}
