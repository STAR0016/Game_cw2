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
        [Tooltip("Food: fullness restored. Medicine: health restored.")]
        public int value;
        [Tooltip("Cells the item takes up in a grid (width x height).")]
        public int width = 1;
        public int height = 1;
        [Tooltip("How many fit in one stack. 1 = never stacks.")]
        public int maxStack = 3;
        public Sprite icon;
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
