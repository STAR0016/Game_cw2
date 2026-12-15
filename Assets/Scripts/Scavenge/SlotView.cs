using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CW2.Scavenge
{
    /// <summary>One inventory square. Double-click moves its stack to the other side.</summary>
    public class SlotView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public ScavengeUI ui;
        public int index;
        public bool isBackpack;
        public Image background;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && e.clickCount >= 2) ui.SlotDoubleClick(this);
        }

        public void OnPointerEnter(PointerEventData e) => ui.SlotHover(this, true);
        public void OnPointerExit(PointerEventData e) => ui.SlotHover(this, false);
    }
}
