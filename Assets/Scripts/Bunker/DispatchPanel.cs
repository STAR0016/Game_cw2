using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// "Send a team" window, built at runtime by BunkerUI (nothing to set up in the scene), in the Ember look.
// Pick a group by its portrait or name, how many go (1-2) and where; the cost and return day are shown before sending.
public class DispatchPanel : MonoBehaviour
{
    Font font;
    GroupView[] groupViews;
    Action onChanged;

    GameObject root;
    readonly Image[] portraits = new Image[2];
    readonly SkinButton[] groupButtons = new SkinButton[2];
    readonly Text[] groupInfo = new Text[2];
    readonly SkinButton[] countButtons = new SkinButton[Expedition.MaxTeam];
    readonly List<SkinButton> siteButtons = new List<SkinButton>();
    Text summary;
    SkinButton sendButton;
    RawImage backdrop;

    int group = 1, count = 1, site = -1;

    public bool IsOpen { get { return root != null && root.activeSelf; } }

    public void Init(Canvas canvas, Font f, GroupView[] views, Action changed)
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
        var rt = Skin.Rect("DispatchPanel", parent);
        Skin.Stretch(rt);
        root = rt.gameObject;
        backdrop = Skin.Backdrop(rt);

        var title = Skin.Label("Title", rt, font, 46, ShelterSkin.Cream, TextAnchor.UpperCenter);
        Skin.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(1200, 60));
        title.text = "Send a team";
        var sub = Skin.Label("Subtitle", rt, font, 24, ShelterSkin.Dim, TextAnchor.UpperCenter);
        Skin.Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(1500, 36));
        sub.text = "They scavenge on their own and come back later. You can still go out yourself.";

        // who
        string[] traits = { "Reliable, but careful. They bring back less.", "They push further and bring back more. Will they come back?" };
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            float x = i == 0 ? 0.32f : 0.68f;
            portraits[i] = Skin.Portrait(rt, new Vector2(x, 1), new Vector2(0, -270), new Vector2(170, 210));
            var maskImg = portraits[i].transform.parent.GetComponent<Image>();
            maskImg.raycastTarget = true;
            maskImg.gameObject.AddComponent<ClickCatcher>().onClick = () => Pick(idx);

            groupButtons[i] = SkinButton.Create(rt, font, i == 0 ? "The family" : "The outsiders", 34, () => Pick(idx));
            Skin.Place(groupButtons[i].Rect, new Vector2(x, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(10, 48));

            groupInfo[i] = Skin.Label("Info" + i, rt, font, 22, ShelterSkin.Dim, TextAnchor.UpperCenter);
            groupInfo[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            Skin.Place(groupInfo[i].rectTransform, new Vector2(x, 1), new Vector2(0.5f, 1), new Vector2(0, -430), new Vector2(560, 70));
            groupInfo[i].text = traits[i];
        }

        // how many
        var howMany = Skin.Label("HowMany", rt, font, 26, ShelterSkin.Dim, TextAnchor.MiddleRight);
        Skin.Place(howMany.rectTransform, new Vector2(0.5f, 1), new Vector2(1, 0.5f), new Vector2(-20, -535), new Vector2(400, 40));
        howMany.text = "how many";
        for (int i = 0; i < Expedition.MaxTeam; i++)
        {
            int n = i + 1;
            countButtons[i] = SkinButton.Create(rt, font, n.ToString(), 34, () => { count = n; Refresh(); });
            Skin.Place(countButtons[i].Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(30 + i * 70, -535), new Vector2(10, 46));
        }

        // where
        for (int i = 0; i < Expedition.Sites.Length; i++)
        {
            int idx = i;
            var b = SkinButton.Create(rt, font, "", 28, () => { site = idx; Refresh(); });
            Skin.Place(b.Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -600 - i * 48), new Vector2(10, 42));
            siteButtons.Add(b);
        }

        summary = Skin.Label("Summary", rt, font, 28, ShelterSkin.Cream, TextAnchor.MiddleCenter);
        Skin.Place(summary.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1600, 44));

        var cancel = SkinButton.Create(rt, font, "←  Cancel", 32, Close);
        Skin.Place(cancel.Rect, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 50), new Vector2(10, 50));
        sendButton = SkinButton.Create(rt, font, "Send them  →", 38, Send, ShelterSkin.Amber);
        Skin.Place(sendButton.Rect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 50), new Vector2(10, 56));
    }

    void Pick(int idx)
    {
        if (Expedition.MaxSendable(idx) <= 0) return;
        group = idx;
        Clamp();
        Refresh();
    }

    // ---------------------------------------------------------------- open / refresh

    public void Open()
    {
        if (Expedition.CantSendReason() != null) return;
        group = Expedition.MaxSendable(1) > 0 ? 1 : 0;
        count = 1;
        site = -1;
        Skin.FillBackdrop(backdrop);
        root.transform.SetAsLastSibling();
        root.SetActive(true);
        Refresh();
        Tips.Show("dispatch", "Sending a team",
            "The team takes food for the road and comes back in a day or two with whatever they find. Your family is careful and brings back less. "
          + "The outsiders push further, and now and then one of them doesn't come back.", font);
    }

    public void Close() { root.SetActive(false); }

    void Clamp()
    {
        int max = Expedition.MaxSendable(group);
        count = Mathf.Clamp(count, 1, Mathf.Max(1, max));
    }

    void Refresh()
    {
        string[] traits = { "Reliable, but careful. They bring back less.", "They push further and bring back more. Will they come back?" };
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            int max = Expedition.MaxSendable(i);
            groupButtons[i].Interactable = max > 0;
            groupButtons[i].Selected = i == group;
            groupInfo[i].text = Skin.Num(Expedition.Healthy(g)) + " fit to go.  " + traits[i];

            Sprite s = null;
            if (groupViews != null && i < groupViews.Length && groupViews[i] != null && groupViews[i].stateSprites != null)
            {
                int st = GroupView.StateOf(g);
                if (st < groupViews[i].stateSprites.Length) s = groupViews[i].stateSprites[st];
                if (s == null && groupViews[i].stateSprites.Length > 0) s = groupViews[i].stateSprites[0];
            }
            Skin.SetCover(portraits[i], s);
            // the chosen group is lit, the other one sits back in the dark
            portraits[i].color = i == group ? Color.white : max > 0 ? new Color(0.55f, 0.55f, 0.55f) : new Color(0.3f, 0.3f, 0.3f);
        }

        int maxCount = Expedition.MaxSendable(group);
        for (int i = 0; i < countButtons.Length; i++)
        {
            countButtons[i].Interactable = i + 1 <= maxCount;
            countButtons[i].Selected = i + 1 == count;
        }

        for (int i = 0; i < Expedition.Sites.Length; i++)
        {
            var s = Expedition.Sites[i];
            string why = Expedition.Blocked(s, count);
            if (why != null && site == i) site = -1;
            string when = s.days == 1 ? "back tomorrow" : "back in two days";
            siteButtons[i].SetText(why == null
                ? s.name + "     <size=22><color=#CDC4BA>" + when + "  ·  " + s.loot.ToLowerInvariant() + "</color></size>"
                : s.name + "     <size=22>" + why.ToLowerInvariant() + "</size>");
            siteButtons[i].Interactable = why == null;
            siteButtons[i].Selected = i == site;
        }

        if (site < 0)
        {
            summary.text = "<color=#CDC4BA>Choose where to send them.</color>";
            sendButton.Interactable = false;
        }
        else
        {
            var s = Expedition.Sites[site];
            summary.text = "They take <color=#EEB46E>" + Expedition.FoodCost(s, count) + " food</color> with them. Back on <color=#EEB46E>day " + (GameState.Day + s.days) + "</color>.";
            sendButton.Interactable = true;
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
}
