using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card shared by both groups: only the data changes.
// Put this on the card's root object. Bars show length only (no numbers).
public class GroupCardView : MonoBehaviour
{
    [Header("Content")]
    public Image portrait;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text sickText;

    [Header("Bars (each fill must be a child of its bar frame, stretched to fill it)")]
    public RectTransform fullnessFill;
    public RectTransform satisfactionFill;
    [Tooltip("Untick if you want your own bar art/colours and don't want the script to recolour the bars.")]
    public bool recolorBars = true;
    public Color fullnessColor = new Color(.35f, .75f, .40f);
    public Color satisfactionColor = new Color(.40f, .65f, .90f);
    public Color warningColor = new Color(.85f, .20f, .20f);

    [Header("Buttons")]
    public Button treatButton;
    public Button closeButton;

    BunkerManager mgr;
    GroupView[] groups;
    int current = -1;

    public bool IsOpen { get { return gameObject.activeSelf && current >= 0; } }

    public void Init(BunkerManager manager, GroupView[] groupViews)
    {
        mgr = manager;
        groups = groupViews;
        if (treatButton != null) treatButton.onClick.AddListener(() => { if (current >= 0) mgr.TreatSick(current); });
        if (closeButton != null) closeButton.onClick.AddListener(Hide);
    }

    public void Open(int group)
    {
        current = group;
        gameObject.SetActive(true);
        Refresh(true);
    }

    public void Hide()
    {
        current = -1;
        gameObject.SetActive(false);
    }

    // newText = pick a fresh description line (only when the card is opened)
    public void Refresh(bool newText)
    {
        if (current < 0 || GameState.Family == null) return;
        var g = GameState.Group(current);

        if (titleText != null) titleText.text = g.name;

        if (portrait != null && groups != null && current < groups.Length && groups[current] != null)
            groups[current].ApplyTo(portrait, g);

        SetBar(fullnessFill, g.fullness, fullnessColor, g.fullness < GameConfig.WarnFullness);
        SetBar(satisfactionFill, g.satisfaction, satisfactionColor, g.satisfaction < GameConfig.WarnSatisfaction);

        if (newText && descriptionText != null)
            descriptionText.text = "\"" + DescriptionPool.Get(g, current) + "\"";

        if (sickText != null) sickText.text = g.sick > 0 ? "Sick: " + g.sick : "";

        int usable = Mathf.Min(g.sick, GameState.Medicine);
        if (treatButton != null)
        {
            treatButton.gameObject.SetActive(g.sick > 0);
            treatButton.interactable = usable > 0;
            var label = treatButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "Treat the sick (uses " + usable + " medicine)";
        }
    }

    void SetBar(RectTransform fill, float value, Color normal, bool warn)
    {
        if (fill == null) return;
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(Mathf.Clamp01(value / 100f), 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        if (recolorBars)
        {
            var img = fill.GetComponent<Image>();
            if (img != null) img.color = warn ? warningColor : normal;
        }
    }
}
