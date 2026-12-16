using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Send a team" window, built at runtime by BunkerUI (nothing to set up in the scene).
// Pick a group by its portrait, how many go (1-2) and where; the cost and return day are shown before sending.
public class DispatchPanel : MonoBehaviour
{
    TMP_FontAsset font;
    GroupView[] groupViews;
    Action onChanged;

    GameObject root;
    readonly Image[] portraits = new Image[2];
    readonly Image[] groupFrames = new Image[2];
    readonly TMP_Text[] groupLabels = new TMP_Text[2];
    readonly Button[] groupButtons = new Button[2];
    readonly Button[] countButtons = new Button[Expedition.MaxTeam];
    readonly List<Button> siteButtons = new List<Button>();
    readonly List<TMP_Text> siteLabels = new List<TMP_Text>();
    TMP_Text summary;
    Button sendButton;

    int group = 1, count = 1, site = -1;

    static readonly Color Panel = new Color(.09f, .08f, .07f, .97f);
    static readonly Color Ink = new Color(.92f, .89f, .83f);
    static readonly Color Dim = new Color(.92f, .89f, .83f, .35f);
    static readonly Color Warm = new Color(1f, .72f, .38f);
    static readonly Color ButtonOff = new Color(.22f, .20f, .18f);
    static readonly Color ButtonOn = new Color(.55f, .36f, .16f);

    public bool IsOpen { get { return root != null && root.activeSelf; } }

    public void Init(Canvas canvas, TMP_FontAsset f, GroupView[] views, Action changed)
    {
        font = f;
        groupViews = views;
        onChanged = changed;
        Build(canvas.transform);
        root.SetActive(false);
    }

    // ---------------------------------------------------------------- build

    void Build(Transform parent)
    {
        root = Rect("DispatchPanel", parent).gameObject;
        Stretch((RectTransform)root.transform);
        var dim = root.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, .6f);                 // blocks clicks to the shelter underneath

        var box = Rect("Box", root.transform);
        box.anchorMin = new Vector2(.2f, .1f); box.anchorMax = new Vector2(.8f, .9f);
        box.offsetMin = box.offsetMax = Vector2.zero;
        box.gameObject.AddComponent<Image>().color = Panel;

        Label(box, "SEND A TEAM", 48, Ink, .04f, .9f, .96f, .98f, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
        Label(box, "They scavenge on their own and come back later. You can still go out yourself.", 24, Dim, .04f, .85f, .96f, .9f, TextAlignmentOptions.Left);

        // who
        Label(box, "WHO", 26, Warm, .04f, .79f, .3f, .84f, TextAlignmentOptions.Left);
        string[] traits = { "Reliable, but careful.\nThey bring back less.", "They push further and bring back more.\nWill they come back?" };
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            float x0 = i == 0 ? .04f : .52f, x1 = i == 0 ? .48f : .96f;
            var b = MakeButton(box, "Group" + i, x0, .52f, x1, .79f, () => { group = idx; Clamp(); Refresh(); });
            groupButtons[i] = b;
            groupFrames[i] = b.GetComponent<Image>();
            var pr = Rect("Portrait", b.transform);
            pr.anchorMin = new Vector2(.03f, .06f); pr.anchorMax = new Vector2(.36f, .94f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            portraits[i] = pr.gameObject.AddComponent<Image>();
            portraits[i].preserveAspect = true;
            portraits[i].raycastTarget = false;
            groupLabels[i] = Label(b.transform, "", 26, Ink, .4f, .52f, .97f, .94f, TextAlignmentOptions.TopLeft);
            Label(b.transform, traits[i], 20, Dim, .4f, .06f, .97f, .5f, TextAlignmentOptions.BottomLeft);
        }

        // how many
        Label(box, "HOW MANY", 26, Warm, .04f, .45f, .3f, .5f, TextAlignmentOptions.Left);
        for (int i = 0; i < Expedition.MaxTeam; i++)
        {
            int n = i + 1;
            countButtons[i] = MakeButton(box, "Count" + n, .3f + i * .1f, .44f, .38f + i * .1f, .51f, () => { count = n; Refresh(); });
            Label(countButtons[i].transform, n.ToString(), 30, Ink, 0, 0, 1, 1, TextAlignmentOptions.Center);
        }

        // where
        Label(box, "WHERE", 26, Warm, .04f, .37f, .3f, .42f, TextAlignmentOptions.Left);
        for (int i = 0; i < Expedition.Sites.Length; i++)
        {
            int idx = i;
            float y1 = .37f - i * .055f, y0 = y1 - .05f;
            var b = MakeButton(box, "Site" + i, .04f, y0, .96f, y1, () => { site = idx; Refresh(); });
            siteButtons.Add(b);
            siteLabels.Add(Label(b.transform, "", 22, Ink, .02f, 0, .98f, 1, TextAlignmentOptions.Left));
        }

        summary = Label(box, "", 24, Ink, .04f, .02f, .62f, .09f, TextAlignmentOptions.Left);
        sendButton = MakeButton(box, "Send", .64f, .02f, .8f, .09f, Send);
        Label(sendButton.transform, "SEND", 28, Ink, 0, 0, 1, 1, TextAlignmentOptions.Center);
        var cancel = MakeButton(box, "Cancel", .81f, .02f, .96f, .09f, Close);
        Label(cancel.transform, "CANCEL", 28, Ink, 0, 0, 1, 1, TextAlignmentOptions.Center);
    }

    // ---------------------------------------------------------------- open / refresh

    public void Open()
    {
        if (Expedition.CantSendReason() != null) return;
        group = Expedition.MaxSendable(1) > 0 ? 1 : 0;
        count = 1;
        site = -1;
        root.transform.SetAsLastSibling();
        root.SetActive(true);
        Refresh();
    }

    public void Close() { root.SetActive(false); }

    void Clamp()
    {
        int max = Expedition.MaxSendable(group);
        count = Mathf.Clamp(count, 1, Mathf.Max(1, max));
    }

    void Refresh()
    {
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            int max = Expedition.MaxSendable(i);
            groupButtons[i].interactable = max > 0;
            groupFrames[i].color = i == group ? ButtonOn : ButtonOff;
            groupLabels[i].text = (i == 0 ? "FAMILY" : "OUTSIDERS") + "\n<size=75%>" + Expedition.Healthy(g) + " fit to go</size>";
            groupLabels[i].color = max > 0 ? Ink : Dim;
            Sprite s = null;
            if (groupViews != null && i < groupViews.Length && groupViews[i] != null && groupViews[i].stateSprites != null)
            {
                int st = GroupView.StateOf(g);
                if (st < groupViews[i].stateSprites.Length) s = groupViews[i].stateSprites[st];
                if (s == null && groupViews[i].stateSprites.Length > 0) s = groupViews[i].stateSprites[0];
            }
            portraits[i].sprite = s;
            portraits[i].color = s != null ? (max > 0 ? Color.white : new Color(1, 1, 1, .35f)) : new Color(0, 0, 0, 0);
        }

        int maxCount = Expedition.MaxSendable(group);
        for (int i = 0; i < countButtons.Length; i++)
        {
            countButtons[i].interactable = i + 1 <= maxCount;
            countButtons[i].GetComponent<Image>().color = i + 1 == count ? ButtonOn : ButtonOff;
        }

        for (int i = 0; i < Expedition.Sites.Length; i++)
        {
            var s = Expedition.Sites[i];
            string why = Expedition.Blocked(s, count);
            if (why != null && site == i) site = -1;
            siteButtons[i].interactable = why == null;
            siteButtons[i].GetComponent<Image>().color = i == site ? ButtonOn : ButtonOff;
            string when = s.days == 1 ? "back tomorrow" : "back in 2 days";
            siteLabels[i].text = why == null
                ? "<b>" + s.name.ToUpperInvariant() + "</b>    " + when + "    <color=#B8B0A2>" + s.loot + "</color>"
                : "<color=#8A847A><b>" + s.name.ToUpperInvariant() + "</b>    " + why + "</color>";
        }

        if (site < 0)
        {
            summary.text = "Choose where to send them.";
            sendButton.interactable = false;
        }
        else
        {
            var s = Expedition.Sites[site];
            summary.text = "They take <color=#FFB861>" + Expedition.FoodCost(s, count) + " food</color> with them. Back on <color=#FFB861>Day " + (GameState.Day + s.days) + "</color>.";
            sendButton.interactable = true;
        }
    }

    void Send()
    {
        if (site < 0) return;
        var s = Expedition.Sites[site];
        if (Expedition.Blocked(s, count) != null || count > Expedition.MaxSendable(group)) return;
        Expedition.Send(group, count, s);
        Close();
        if (onChanged != null) onChanged();
    }

    // ---------------------------------------------------------------- helpers

    static RectTransform Rect(string name, Transform parent)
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

    TMP_Text Label(Transform parent, string s, float size, Color c, float x0, float y0, float x1, float y1, TextAlignmentOptions align)
    {
        var rt = Rect("Text", parent);
        rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s; t.fontSize = size; t.color = c;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static Button MakeButton(Transform parent, string name, float x0, float y0, float x1, float y1, UnityEngine.Events.UnityAction onClick)
    {
        var rt = Rect(name, parent);
        rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = ButtonOff;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var c = b.colors;
        c.normalColor = new Color(.85f, .85f, .85f); c.highlightedColor = Color.white; c.selectedColor = new Color(.85f, .85f, .85f); c.pressedColor = new Color(.7f, .7f, .7f);
        c.disabledColor = new Color(.6f, .6f, .6f, .5f); c.colorMultiplier = 1f;
        b.colors = c;
        b.onClick.AddListener(onClick);
        return b;
    }
}
