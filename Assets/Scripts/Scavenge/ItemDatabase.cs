using System.Collections.Generic;
using UnityEngine;

namespace CW2.Scavenge
{
    public enum ItemCategory { Food, Medicine }

    [System.Serializable]
    public class ItemDef
    {
        public string id;
        public string displayName;
        public ItemCategory category;
        [Tooltip("Food: fullness, every 10 is one Food back at the shelter. Medicine: not used (each item is 1 Medicine, or 1 Medical kit if it takes two cells).")]
        public int value;
        [Tooltip("Cells the item takes up in a grid (width x height).")]
        public int width = 1;
        public int height = 1;
        [Tooltip("How many fit in one stack. 1 = never stacks.")]
        public int maxStack = 3;
        public Sprite icon;

        // The same units the shelter uses, so what the player sees out here is what arrives at home.
        public bool IsMedicalKit => category == ItemCategory.Medicine && width * height > 1;
        public int Food => category == ItemCategory.Food
            ? Mathf.Max(1, Mathf.FloorToInt(value / (float)GameConfig.FullnessPerRation + 0.5f)) : 0;
        public string KindLabel => category == ItemCategory.Food ? "Food" : IsMedicalKit ? "Medical kit" : "Medicine";
        public string ShelterEffect => category == ItemCategory.Food ? "+" + Food + " food"
            : IsMedicalKit ? "+1 medical kit (used up curing one severe fever)" : "+1 medicine";
    }

    [CreateAssetMenu(menuName = "CW2/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabase : ScriptableObject
    {
        public List<ItemDef> items = new List<ItemDef>();

        Dictionary<string, ItemDef> lookup;

        public ItemDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (lookup == null || lookup.Count != items.Count)
            {
                lookup = new Dictionary<string, ItemDef>();
                foreach (var item in items)
                    if (item != null && !string.IsNullOrEmpty(item.id)) lookup[item.id] = item;
            }
            lookup.TryGetValue(id, out var def);
            return def;
        }
    }
}
