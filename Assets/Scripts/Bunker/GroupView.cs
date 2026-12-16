using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Put this on the sprite (an Image) that represents a group.
// Hovering highlights it, clicking opens that group's stat card.
// Everything except "portrait" is optional: leave a field empty and that feature is skipped.
public class GroupView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Tooltip("0 = Family, 1 = Outsiders")]
    public int groupIndex;

    [Header("The sprite that represents the group")]
    public Image portrait;
    [Tooltip("Optional art per trust state: 0 = normal, 1 = trusting, 2 = angry. Missing states fall back to a colour tint.")]
    public Sprite[] stateSprites = new Sprite[3];

    [Header("Hover / click")]
    public GameObject hoverHighlight;
    public float hoverScale = 1.05f;
    [Tooltip("Only the non-transparent pixels of the sprite react to the mouse. The sprite's texture needs Read/Write enabled.")]
    public bool pixelPerfectClick;
    [Tooltip("Tick this when this object is an invisible area laid over a picture (e.g. over the people in your background). The script keeps it invisible and never scales or recolours it; only the hover highlight shows.")]
    public bool invisibleHitArea;
    [Tooltip("Optional extra button (e.g. a small '?' icon) that also opens the card.")]
    public Button infoButton;

    [Header("Warning")]
    public GameObject warningIcon;

    [Header("Optional text")]
    public TMP_Text nameText;
    public TMP_Text countText;

    [Header("Ration buttons (optional): None, Half, Full")]
    public Button[] rationButtons = new Button[3];
    [Tooltip("Objects shown on the ration that is currently selected (a glow, an underline, a tick...)")]
    public GameObject[] rationSelectedMarkers = new GameObject[3];

    // Lets the new HUD light up this group's name while the mouse is over the people in the picture.
    public System.Action<bool> onHover;

    BunkerUI ui;
    Vector3 baseScale = Vector3.one;
    Sprite baseSprite;

    void Awake()
    {
        if (portrait != null) baseSprite = portrait.sprite;
        baseScale = transform.localScale;
    }

    public void Init(BunkerUI owner, BunkerManager mgr)
    {
        ui = owner;
        baseScale = transform.localScale;
        if (hoverHighlight != null) hoverHighlight.SetActive(false);
        if (portrait != null && pixelPerfectClick) portrait.alphaHitTestMinimumThreshold = 0.1f;
        if (portrait != null && invisibleHitArea)
        {
            portrait.raycastTarget = true;              // still catches the mouse...
            var c = portrait.color; c.a = 0f;           // ...but draws nothing
            portrait.color = c;
        }

        if (infoButton != null) infoButton.onClick.AddListener(() => ui.OpenCard(groupIndex));

        for (int k = 0; k < rationButtons.Length; k++)
        {
            if (rationButtons[k] == null) continue;
            int kk = k;
            rationButtons[k].onClick.AddListener(() => mgr.SetRation(groupIndex, (Ration)kk));
        }
    }

    // ---------- pointer events ----------
    public void OnPointerEnter(PointerEventData e)
    {
        if (hoverHighlight != null) hoverHighlight.SetActive(true);
        if (!invisibleHitArea) transform.localScale = baseScale * hoverScale;
        if (onHover != null) onHover(true);
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (hoverHighlight != null) hoverHighlight.SetActive(false);
        transform.localScale = baseScale;
        if (onHover != null) onHover(false);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (ui != null) ui.OpenCard(groupIndex);
    }

    void OnDisable()
    {
        transform.localScale = baseScale;
    }

    // ---------- shared rules ----------
    public static bool IsWarning(GroupData g)
    {
        return g.headcount > 0 && (g.fullness < GameConfig.WarnFullness || g.satisfaction < GameConfig.WarnSatisfaction);
    }

    // Portrait state is driven by trust (satisfaction) only: 0 = normal, 1 = trusting, 2 = angry
    public static int StateOf(GroupData g)
    {
        if (g.satisfaction < GameConfig.AngryBelow) return 2;
        if (g.satisfaction >= GameConfig.TrustingFrom) return 1;
        return 0;
    }

    // Applies the right sprite / tint to any Image (used for this sprite and for the card portrait).
    public void ApplyTo(Image img, GroupData g)
    {
        if (img == null) return;
        int state = StateOf(g);
        Sprite s = (stateSprites != null && state < stateSprites.Length) ? stateSprites[state] : null;

        if (s != null)
        {
            img.sprite = s;
            img.color = Color.white;
        }
        else
        {
            if (baseSprite != null) img.sprite = baseSprite;
            img.color = state == 1 ? new Color(1f, .95f, .80f) : state == 2 ? new Color(1f, .55f, .55f) : Color.white;
        }

        if (g.headcount <= 0) img.color = new Color(.4f, .4f, .4f, .5f);
    }

    // ---------- refresh ----------
    public void Refresh(GroupData g)
    {
        if (nameText != null) nameText.text = g.name;
        if (countText != null) countText.text = g.headcount > 0 ? g.headcount + " people" : "(none left)";
        if (warningIcon != null) warningIcon.SetActive(IsWarning(g));
        if (!invisibleHitArea) ApplyTo(portrait, g);

        for (int k = 0; k < rationSelectedMarkers.Length; k++)
            if (rationSelectedMarkers[k] != null)
                rationSelectedMarkers[k].SetActive((int)g.ration == k);
    }
}
