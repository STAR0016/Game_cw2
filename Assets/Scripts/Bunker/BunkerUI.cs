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
    public TMP_Text waterText;
    public TMP_Text medicineText;
    [Tooltip("{0} is replaced by the number. Use just {0} if you show an icon next to it.")]
    public string foodFormat = "Food {0}";
    public string waterFormat = "Water {0}";
    public string medicineFormat = "Medicine {0}";
    public TMP_Text reportText;
    public Button endDayButton;
    public Button scavengeButton;

    [Header("Groups: index 0 = Family, 1 = Outsiders")]
    public GroupView[] groups = new GroupView[2];

    [Header("Panels (can stay active in the scene while you design; they hide themselves on Play)")]
    public GroupCardView card;
    public EventPanelView eventPanel;
    public EndingPanelView endingPanel;

    [Header("Debug panel (F1)")]
    public GameObject debugPanel;
    public TMP_Text debugText;

    public BunkerManager Manager { get; private set; }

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
            endingPanel.Init(() => { endingPanel.Hide(); m.NewGame(); });
            endingPanel.Hide();
        }

        if (endDayButton != null) endDayButton.onClick.AddListener(m.EndDay);
        if (scavengeButton != null) scavengeButton.onClick.AddListener(m.DemoScavenge);
        if (debugPanel != null) debugPanel.SetActive(false);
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

    void Update()
    {
        if (Manager == null) return;
        if (F1Pressed() && debugPanel != null)
        {
            debugPanel.SetActive(!debugPanel.activeSelf);
            Refresh();
        }
        if (F2Pressed()) Manager.DebugAddFood();
    }

    // ====================== called by BunkerManager ======================

    public void SetReport(string s)
    {
        if (reportText != null) reportText.text = s;
    }

    public void Refresh()
    {
        if (Manager == null || GameState.Family == null) return;

        if (dayText != null) dayText.text = "Day " + GameState.Day + " / " + GameConfig.TotalDays;
        if (foodText != null) foodText.text = string.Format(foodFormat, GameState.Food);
        if (waterText != null) waterText.text = string.Format(waterFormat, GameState.Water);
        if (medicineText != null) medicineText.text = string.Format(medicineFormat, GameState.Medicine);

        for (int i = 0; i < groups.Length && i < 2; i++)
            if (groups[i] != null) groups[i].Refresh(GameState.Group(i));

        if (scavengeButton != null) scavengeButton.interactable = !Manager.ScavengedToday && !Manager.GameOver;
        if (endDayButton != null) endDayButton.interactable = !Manager.GameOver;

        if (card != null && card.IsOpen) card.Refresh(false);
        if (debugPanel != null && debugPanel.activeSelf) RefreshDebug();
    }

    public void OpenCard(int group)
    {
        if (card == null || Manager == null || Manager.GameOver) return;
        card.Open(group);
    }

    public void ShowEvent(EventCard c, Action onDone)
    {
        if (card != null) card.Hide();
        if (eventPanel != null) eventPanel.Show(c, onDone, Refresh);
        else onDone();   // no panel in the scene: skip the event instead of getting stuck
    }

    public void ShowEnding(EndingResult e)
    {
        if (card != null) card.Hide();
        if (eventPanel != null) eventPanel.Hide();
        if (endingPanel != null) endingPanel.Show(e);
    }

    // ====================== debug ======================

    void RefreshDebug()
    {
        if (debugText == null) return;
        var sb = new StringBuilder();
        sb.AppendLine("DEBUG  (F1 hide, F2 +20 food +1 medicine)");
        sb.AppendLine("Day " + GameState.Day + "/" + GameConfig.TotalDays + "   Food " + GameState.Food + "  Water " + GameState.Water + "  Med " + GameState.Medicine);
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            sb.AppendLine(g.name + ": n=" + g.headcount + " full=" + g.fullness.ToString("F0") + " sat=" + g.satisfaction.ToString("F0") +
                          " lowDays=" + g.lowSatDays + " sick=" + g.sick + " ration=" + g.ration);
        }
        sb.AppendLine("FavorDays=" + GameState.FavorDays + "  Wave=" + GameState.OutsiderWave);
        sb.Append("Flags: ");
        foreach (var f in GameState.AllFlags) sb.Append(f + "(" + GameState.FlagAge(f) + "d) ");
        debugText.text = sb.ToString();
    }
}
