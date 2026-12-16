using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Makes the passing of days obvious:
//  - a full-screen "DAY 4" card (with temperature and days left) every time a new day starts
//  - a 10-box calendar strip under the day text: past days crossed out, today highlighted
// Built entirely at runtime by BunkerUI, so nothing has to be set up in the scene.
public class DayDisplay : MonoBehaviour
{
    // Outside temperature per day: a mild start, the darkest (coldest) days just before the end, slight relief on day 10.
    // Colder days make illness more likely (hidden, see GameConfig.Cold*).
    static readonly int[] Temperatures = { -2, -5, -8, -11, -14, -17, -21, -25, -30, -27 };

    public static int TemperatureOn(int day)
    {
        int i = Mathf.Clamp(day - 1, 0, Temperatures.Length - 1);
        return Temperatures[i];
    }

    public static string StormLine(int day)
    {
        int left = GameConfig.TotalDays - day;
        if (day <= 1) return "The radio said the storm would last " + GameConfig.TotalDays + " days. This is the first.";
        if (left <= 0) return "The last day. The wind is finally weakening.";
        if (left == 1) return "One more day. Hold on.";
        return left + " days until the storm passes.";
    }

    const float FadeIn = 0.45f, Hold = 1.8f, FadeOut = 0.7f;

    Canvas canvas;
    TMP_FontAsset font;
    AudioClip windClip, stampClip;
    AudioSource audioSource;

    // banner
    CanvasGroup bannerGroup;
    TMP_Text bannerDay, bannerTemp, bannerLine;
    // Ember look (used when a typewriter font is passed in): legacy text + a big thermometer
    Font emberFont;
    Text eDay, eTemp, eLine;
    Thermometer eThermo;
    Coroutine running;

    // calendar
    RectTransform calendarRoot;
    Image[] boxes;
    TMP_Text[] boxNumbers, boxCrosses;

    static readonly Color Warm = new Color(1f, .72f, .38f);
    static readonly Color Pale = new Color(.92f, .90f, .85f);
    static readonly Color Cross = new Color(.85f, .25f, .20f, .95f);

    public bool IsShowing { get { return running != null; } }

    public void Init(Canvas targetCanvas, TMP_Text dayText, AudioClip wind, AudioClip stamp, Font ember = null)
    {
        canvas = targetCanvas;
        emberFont = ember;
        font = dayText != null ? dayText.font : TMP_Settings.defaultFontAsset;
        windClip = wind;
        stampClip = stamp;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (dayText != null) BuildCalendar(dayText.rectTransform);
        BuildBanner();
    }

    // ---------------------------------------------------------------- calendar

    void BuildCalendar(RectTransform dayRect)
    {
        int n = GameConfig.TotalDays;
        const float size = 38f, gap = 8f;

        calendarRoot = NewRect("DayCalendar", dayRect);
        calendarRoot.anchorMin = calendarRoot.anchorMax = new Vector2(0f, 0f);
        calendarRoot.pivot = new Vector2(0f, 1f);
        calendarRoot.anchoredPosition = new Vector2(4f, -4f);
        calendarRoot.sizeDelta = new Vector2(n * size + (n - 1) * gap, size);

        boxes = new Image[n];
        boxNumbers = new TMP_Text[n];
        boxCrosses = new TMP_Text[n];
        for (int i = 0; i < n; i++)
        {
            var box = NewRect("Day" + (i + 1), calendarRoot);
            box.anchorMin = box.anchorMax = new Vector2(0f, 0.5f);
            box.pivot = new Vector2(0f, 0.5f);
            box.anchoredPosition = new Vector2(i * (size + gap), 0f);
            box.sizeDelta = new Vector2(size, size);
            var img = box.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var edge = box.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(Pale.r, Pale.g, Pale.b, .45f);
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            boxes[i] = img;

            boxNumbers[i] = Label(box, (i + 1).ToString(), 22, Pale);
            boxCrosses[i] = Label(box, "X", 36, Cross);
            boxCrosses[i].fontStyle = FontStyles.Bold;
        }
    }

    public void RefreshCalendar(int day)
    {
        if (boxes == null) return;
        for (int i = 0; i < boxes.Length; i++)
        {
            int d = i + 1;
            bool past = d < day, today = d == day;
            boxes[i].color = today ? new Color(Warm.r, Warm.g, Warm.b, .9f)
                           : past ? new Color(0f, 0f, 0f, .55f)
                           : new Color(0f, 0f, 0f, .3f);
            boxNumbers[i].color = today ? new Color(.1f, .08f, .06f) : past ? new Color(Pale.r, Pale.g, Pale.b, .3f) : new Color(Pale.r, Pale.g, Pale.b, .75f);
            boxNumbers[i].fontStyle = today ? FontStyles.Bold : FontStyles.Normal;
            boxCrosses[i].gameObject.SetActive(past);
        }
    }

    // ---------------------------------------------------------------- banner

    void BuildBanner()
    {
        var root = NewRect("DayBanner", canvas.transform);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var bg = root.gameObject.AddComponent<Image>();
        bg.color = new Color(.02f, .02f, .025f, 1f);
        bg.raycastTarget = true;                 // swallows clicks while the card is up
        bannerGroup = root.gameObject.AddComponent<CanvasGroup>();

        if (emberFont != null)
        {
            bg.color = new Color(0.03f, 0.025f, 0.02f, 1f);
            eDay = Skin.Label("DayNumber", root, emberFont, 130, ShelterSkin.Cream, TextAnchor.MiddleCenter);
            Skin.Place(eDay.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1400, 170));
            eThermo = Thermometer.Create(root, Vector2.zero);
            Skin.Place((RectTransform)eThermo.transform, new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(-104, -42), new Vector2(28, 64));
            eThermo.transform.localScale = Vector3.one * 1.25f;
            eTemp = Skin.Label("Temperature", root, emberFont, 46, ShelterSkin.Cream, TextAnchor.MiddleLeft);
            Skin.Place(eTemp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-84, -42), new Vector2(600, 60));
            eLine = Skin.Label("StormLine", root, emberFont, 32, ShelterSkin.Dim, TextAnchor.MiddleCenter);
            eLine.fontStyle = FontStyle.Italic;
            Skin.Place(eLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(1600, 50));
            root.SetAsLastSibling();
            root.gameObject.SetActive(false);
            return;
        }

        bannerDay = BigText(root, "DayNumber", "DAY 1", 150, Pale, new Vector2(0, 60));
        bannerDay.characterSpacing = 18f;
        bannerTemp = BigText(root, "Temperature", "", 44, Warm, new Vector2(0, -60));
        bannerLine = BigText(root, "StormLine", "", 34, new Color(Pale.r, Pale.g, Pale.b, .7f), new Vector2(0, -130));
        bannerLine.fontStyle = FontStyles.Italic;

        root.SetAsLastSibling();
        root.gameObject.SetActive(false);
    }

    public void ShowBanner(int day, Action onDone)
    {
        if (bannerGroup == null) { if (onDone != null) onDone(); return; }
        if (running != null) StopCoroutine(running);
        if (eDay != null)
        {
            int temp = TemperatureOn(day);
            float cold = Thermometer.Cold01(temp);
            eDay.text = "Day " + day;
            eTemp.text = temp + "\u00B0C outside";
            eTemp.color = Color.Lerp(ShelterSkin.Cream, ShelterSkin.Ice, cold);
            eThermo.Set(cold);
            eLine.text = StormLine(day);
        }
        else
        {
            bannerDay.text = "DAY " + day;
            bannerTemp.text = TemperatureOn(day) + "°C outside";
            bannerLine.text = StormLine(day);
        }
        running = StartCoroutine(Run(onDone));
    }

    IEnumerator Run(Action onDone)
    {
        var go = bannerGroup.gameObject;
        go.transform.SetAsLastSibling();
        go.SetActive(true);
        bannerGroup.alpha = 0f;

        if (windClip != null) { audioSource.clip = windClip; audioSource.volume = 0f; audioSource.loop = true; audioSource.Play(); }
        bool stamped = false;

        float total = FadeIn + Hold + FadeOut;
        for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
        {
            float a = t < FadeIn ? t / FadeIn : t < FadeIn + Hold ? 1f : 1f - (t - FadeIn - Hold) / FadeOut;
            bannerGroup.alpha = Mathf.Clamp01(a);
            if (windClip != null) audioSource.volume = 0.55f * Mathf.Clamp01(a);
            if (!stamped && t >= FadeIn * 0.8f)
            {
                stamped = true;
                if (stampClip != null) audioSource.PlayOneShot(stampClip, 0.5f);
            }
            // the day number settles in slightly as it appears
            var dayRect = eDay != null ? eDay.rectTransform : bannerDay.rectTransform;
            dayRect.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, Mathf.Clamp01(t / (FadeIn + 0.4f)));
            yield return null;
        }

        bannerGroup.alpha = 0f;
        go.SetActive(false);
        if (windClip != null) audioSource.Stop();
        running = null;
        if (onDone != null) onDone();
    }

    // ---------------------------------------------------------------- helpers

    static RectTransform NewRect(string name, Transform parent)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        return rt;
    }

    TMP_Text Label(RectTransform parent, string s, float size, Color c)
    {
        var rt = NewRect("Label", parent);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s; t.fontSize = size; t.color = c;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    TMP_Text BigText(RectTransform parent, string name, string s, float size, Color c, Vector2 pos)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
        rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1600f, size * 1.4f);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s; t.fontSize = size; t.color = c;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
