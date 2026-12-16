using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The night-event popup. Put this on the panel's root object.
// Up to 3 option buttons; each button needs a TMP text child for its label.
public class EventPanelView : MonoBehaviour
{
    public TMP_Text bodyText;
    public Button[] optionButtons = new Button[3];

    public void Hide() { gameObject.SetActive(false); }

    public void Show(EventCard card, Action onDone, Action onChanged)
    {
        gameObject.SetActive(true);
        if (bodyText != null) bodyText.text = card.text;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            var b = optionButtons[i];
            if (b == null) continue;
            b.onClick.RemoveAllListeners();

            if (i < card.options.Count)
            {
                int idx = i;
                b.gameObject.SetActive(true);
                SetLabel(b, card.options[i].label);
                b.onClick.AddListener(() => Choose(card, idx, onDone, onChanged));
            }
            else b.gameObject.SetActive(false);
        }
    }

    void Choose(EventCard card, int idx, Action onDone, Action onChanged)
    {
        var opt = card.options[idx];
        if (opt.apply != null) opt.apply();
        if (bodyText != null) bodyText.text = opt.result;

        for (int i = 1; i < optionButtons.Length; i++)
            if (optionButtons[i] != null) optionButtons[i].gameObject.SetActive(false);

        var first = optionButtons[0];
        if (first != null)
        {
            first.gameObject.SetActive(true);
            SetLabel(first, "Continue");
            first.onClick.RemoveAllListeners();
            first.onClick.AddListener(() => { Hide(); onDone(); });
        }
        if (onChanged != null) onChanged();
    }

    static void SetLabel(Button b, string s)
    {
        var t = b.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.text = s;
    }
}
