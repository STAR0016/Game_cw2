using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The ending screen. Put this on the panel's root object.
public class EndingPanelView : MonoBehaviour
{
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public Button restartButton;

    public void Init(Action onRestart)
    {
        if (restartButton != null) restartButton.onClick.AddListener(() => onRestart());
    }

    public void Show(EndingResult e)
    {
        gameObject.SetActive(true);
        if (titleText != null) titleText.text = e.title + "  [" + e.tier + "]";
        if (bodyText != null) bodyText.text = e.body;
    }

    public void Hide() { gameObject.SetActive(false); }
}
