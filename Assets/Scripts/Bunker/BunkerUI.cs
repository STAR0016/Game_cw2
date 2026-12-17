using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

// Connects the scene's UI objects to the game logic.
// You design the layout in the scene; this script only needs the references below.
// Any reference you leave empty is simply skipped, so you can delete parts of the layout freely.
public class BunkerUI : MonoBehaviour
{
    [Header("HUD")]
    public TMP_Text dayText;
    public TMP_Text foodText;
    public TMP_Text medicineText;
    [Tooltip("{0} is replaced by the number. Use just {0} if you show an icon next to it.")]
    public string foodFormat = "Food {0}";
    public string medicineFormat = "Medicine {0}";
    public string medicalKitFormat = "   Kits {0}";
    public TMP_Text reportText;
    public Button endDayButton;
    public Button scavengeButton;

    [Header("Groups: index 0 = Family, 1 = Outsiders")]
    public GroupView[] groups = new GroupView[2];

    [Header("Panels (can stay active in the scene while you design; they hide themselves on Play)")]
    public GroupCardView card;
    public EventPanelView eventPanel;
    public EndingPanelView endingPanel;

    [Header("Day display (calendar strip + new-day card)")]
    public AudioClip dayWindClip;
    public AudioClip dayStampClip;

    [Header("Debug panel (F1)")]
    public GameObject debugPanel;
    public TMP_Text debugText;

    public BunkerManager Manager { get; private set; }
    DayDisplay dayDisplay;
    ShelterSkin skin;   // the "Ember" look; when present it replaces the scene's HUD, buttons and panels

    // ====================== setup ======================

    public void Init(BunkerManager m)
    {
        Manager = m;
        SetupEventSystem();

        for (int i = 0; i < groups.Length; i++)
            if (groups[i] != null) groups[i].Init(this, m);

        if (card != null) { card.Init(m, groups); card.Hide(); }
        if (eventPanel != null) eventPanel.Hide();
        if (endingPanel != null)
        {
            endingPanel.Init(() => { endingPanel.Hide(); m.ReturnToMenu(); });
            endingPanel.Hide();
        }

        if (endDayButton != null) endDayButton.onClick.AddListener(m.EndDay);
        if (scavengeButton != null) scavengeButton.onClick.AddListener(m.GoScavenge);
        if (debugPanel != null) debugPanel.SetActive(false);

        Canvas canvas = dayText != null ? dayText.canvas : FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
            dayDisplay = gameObject.AddComponent<DayDisplay>();
            dayDisplay.Init(canvas, dayText, dayWindClip, dayStampClip, m.openingFont);
            BuildDispatch(canvas);

            if (m.openingFont != null)
            {
                skin = gameObject.AddComponent<ShelterSkin>();
                skin.Build(canvas, this, m, m.openingFont);
                if (dispatchButton != null) dispatchButton.gameObject.SetActive(false);
            }
        }
    }

    public void ShowIntro() { if (skin != null) skin.ShowIntro(); }
    public bool PauseAllowed { get { return !BannerShowing && !DispatchOpen && (skin == null || skin.PauseAllowed); } }
    public bool BannerShowing { get { return dayDisplay != null && dayDisplay.IsShowing; } }
    public bool DispatchOpen { get { return dispatchPanel != null && dispatchPanel.IsOpen; } }

    public void OpenDispatch()
    {
        if (card != null) card.Hide();
        if (skin != null) skin.HideCard();
        if (dispatchPanel != null) dispatchPanel.Open();
    }

    // ---- dispatch: a second button next to "Go Scavenging" and the runtime-built window ----
    DispatchPanel dispatchPanel;
    Button dispatchButton;
    TMP_Text dispatchLabel;

    void BuildDispatch(Canvas canvas)
    {
        if (scavengeButton == null) return;
        dispatchButton = Instantiate(scavengeButton, scavengeButton.transform.parent);
        dispatchButton.name = "DispatchButton";
        dispatchButton.onClick.RemoveAllListeners();
        var rt = (RectTransform)dispatchButton.transform;
        var src = (RectTransform)scavengeButton.transform;
        float w = src.anchorMax.x - src.anchorMin.x;
        rt.anchorMin = new Vector2(src.anchorMax.x + 0.01f, src.anchorMin.y);
        rt.anchorMax = new Vector2(src.anchorMax.x + 0.01f + w, src.anchorMax.y);
        dispatchLabel = dispatchButton.GetComponentInChildren<TMP_Text>(true);

        dispatchPanel = gameObject.AddComponent<DispatchPanel>();
        dispatchPanel.Init(canvas, Manager.openingFont, groups, Refresh);
        dispatchButton.onClick.AddListener(() => { if (card != null) card.Hide(); dispatchPanel.Open(); });
    }

    void RefreshDispatch()
    {
        if (dispatchButton == null) return;
        var away = GameState.Away;
        string reason = Expedition.CantSendReason();
        dispatchButton.interactable = reason == null && !Manager.GameOver;
        if (dispatchLabel != null)
            dispatchLabel.text = away != null
                ? "Team out <size=70%>(back Day " + away.returnDay + ")</size>"
                : "Send a Team";
    }

    // Full-screen "DAY n" card; calls onDone when it has faded out (immediately if there is no canvas).
    public void ShowDayBanner(int day, Action onDone = null)
    {
        if (dayDisplay != null) dayDisplay.ShowBanner(day, onDone);
        else if (onDone != null) onDone();
    }

    // Works with the old Input Manager, the new Input System, or both.
    void SetupEventSystem()
    {
        var es = EventSystem.current;
        if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();
        var go = es.gameObject;
#if ENABLE_INPUT_SYSTEM
        var old = go.GetComponent<StandaloneInputModule>();
        if (old != null) { old.enabled = false; Destroy(old); }
        if (go.GetComponent<InputSystemUIInputModule>() == null) go.AddComponent<InputSystemUIInputModule>();
#else
        if (go.GetComponent<StandaloneInputModule>() == null) go.AddComponent<StandaloneInputModule>();
#endif
    }

    static bool F1Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F1);
#endif
    }

    static bool F2Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F2);
#endif
    }

    static bool FPressed(int n)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        return n == 4 ? k.f4Key.wasPressedThisFrame : n == 5 ? k.f5Key.wasPressedThisFrame
             : n == 6 ? k.f6Key.wasPressedThisFrame : n == 7 && k.f7Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F1 + (n - 1));
#endif
    }

    static bool F3Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F3);
#endif
    }

    void Update()
    {
        if (Manager == null) return;
        if (!Application.isEditor) return;   // the debug panel and its shortcuts (F1-F7) only exist in the Unity editor, never in a build
        if (F1Pressed())
        {
            if (skin != null) skin.ToggleDebug();
            else if (debugPanel != null) debugPanel.SetActive(!debugPanel.activeSelf);
            Refresh();
        }
        if (F2Pressed() && DebugVisible) Manager.DebugAddFood();
        if (F3Pressed() && DebugVisible) Manager.DebugGoodEnding();
        for (int n = 4; n <= 7; n++)
            if (DebugVisible && FPressed(n)) Manager.DebugEnding(n);
    }

    // ====================== called by BunkerManager ======================

    public void SetReport(string s)
    {
        if (reportText != null) reportText.text = s;
        if (skin != null) skin.SetReport(s);
    }

    public void Refresh()
    {
        if (Manager == null || GameState.Family == null) return;

        if (dayText != null) dayText.text = "Day " + GameState.Day + " / " + GameConfig.TotalDays
                                            + "   <size=70%><color=#FFB861>" + DayDisplay.TemperatureOn(GameState.Day) + "\u00B0C</color></size>";
        if (dayDisplay != null) dayDisplay.RefreshCalendar(GameState.Day);
        if (foodText != null) foodText.text = string.Format(foodFormat, GameState.Food);
        if (medicineText != null) medicineText.text = string.Format(medicineFormat, GameState.Medicine)
                                                    + string.Format(medicalKitFormat, GameState.MedicalKits);

        for (int i = 0; i < groups.Length && i < 2; i++)
            if (groups[i] != null) groups[i].Refresh(GameState.Group(i));

        if (scavengeButton != null) scavengeButton.interactable = !Manager.ScavengedToday && !Manager.GameOver;
        if (endDayButton != null) endDayButton.interactable = !Manager.GameOver;
        RefreshDispatch();

        if (card != null && card.IsOpen) card.Refresh(false);
        if (DebugVisible) RefreshDebug();
        if (skin != null) skin.Refresh();
    }

    public void OpenCard(int group)
    {
        if (Manager == null || Manager.GameOver) return;
        if (skin != null) { skin.OpenCard(group); return; }
        if (card == null) return;
        card.Open(group);
    }

    public void ShowEvent(EventCard c, Action onDone)
    {
        if (card != null) card.Hide();
        if (skin != null) { skin.ShowEvent(c, onDone); return; }
        if (eventPanel != null) eventPanel.Show(c, onDone, Refresh);
        else onDone();   // no panel in the scene: skip the event instead of getting stuck
    }

    public void ShowEnding(EndingResult e)
    {
        if (card != null) card.Hide();
        if (eventPanel != null) eventPanel.Hide();
        if (skin != null)
        {
            // Good ending: Continue -> credits -> main menu. Every other ending: "Play again" takes you to the main menu.
            if (e.id == "good") skin.ShowEnding(e, () => EndCredits.Show(Manager.ReturnToMenu), "Continue  →");
            else skin.ShowEnding(e, () => Manager.ReturnToMenu());
            return;
        }
        if (endingPanel != null) endingPanel.Show(e);
    }

    // ====================== debug ======================

    bool DebugVisible { get { return skin != null ? skin.DebugOpen : debugPanel != null && debugPanel.activeSelf; } }

    void RefreshDebug()
    {
        if (debugText == null && skin == null) return;
        var sb = new StringBuilder();
        sb.AppendLine("DEBUG  (F1 hide, F2 +15 food +1 medicine, F3 good ending, F4 Thaw, F5 Full House Cold Hearth, F6 The Wild Goats, F7 collapses in turn)");
        sb.AppendLine("Day " + GameState.Day + "/" + GameConfig.TotalDays + "   Food " + GameState.Food + "  Med " + GameState.Medicine + "  Kits " + GameState.MedicalKits);
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            sb.AppendLine(g.name + ": n=" + g.headcount + " full=" + g.fullness.ToString("F0") + " sat=" + g.satisfaction.ToString("F0") +
                          " lowDays=" + g.lowSatDays + " sick=" + g.sick + " severe=" + g.severe + " ration=" + g.ration);
        }
        sb.AppendLine("FavorDays=" + GameState.FavorDays + "  Wave=" + GameState.OutsiderWave);
        sb.Append("Flags: ");
        foreach (var f in GameState.AllFlags) sb.Append(f + "(" + GameState.FlagAge(f) + "d) ");
        if (skin != null) skin.SetDebug(sb.ToString());
        else debugText.text = sb.ToString();
    }
}
