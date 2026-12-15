using System;
using System.Collections.Generic;
using UnityEngine;

namespace CW2.Scavenge
{
    [Serializable]
    public class ItemStack
    {
        public string id;
        public int count;
        public ItemStack(string id, int count) { this.id = id; this.count = count; }
    }

    /// <summary>One stack placed in the grid. Big items (first aid kit) cover several cells.</summary>
    public class GridItem
    {
        public string id;
        public int count;
        public int x, y, w, h;
    }

    /// <summary>
    /// Grid inventory: every item has a size and a stack limit, so space really runs out.
    /// Items are placed automatically in the first free spot (no dragging).
    /// </summary>
    public class Inventory
    {
        public readonly int cols;
        public readonly int rows;
        public readonly List<GridItem> items = new List<GridItem>();
        public event Action Changed;

        readonly ItemDatabase db;
        /// <summary>
        /// While scavenging nothing stacks: every item takes its own cell. Stacking is only for the
        /// shelter's storage, which can turn this on.
        /// </summary>
        public bool stacking;

        public Inventory(int cols, int rows, ItemDatabase db)
        {
            this.cols = cols;
            this.rows = rows;
            this.db = db;
        }

        public int Capacity => cols * rows;
        public bool IsEmpty => items.Count == 0;

        public int UsedCells
        {
            get { int n = 0; foreach (var i in items) n += i.w * i.h; return n; }
        }

        public int TotalCount
        {
            get { int n = 0; foreach (var i in items) n += i.count; return n; }
        }

        void Shape(string id, out int w, out int h, out int max)
        {
            var def = db != null ? db.Get(id) : null;
            w = def != null ? Mathf.Max(1, def.width) : 1;
            h = def != null ? Mathf.Max(1, def.height) : 1;
            max = stacking && def != null ? Mathf.Max(1, def.maxStack) : 1;
        }

        /// <summary>Adds up to <paramref name="amount"/> items. Returns how many actually fit.</summary>
        public int Add(string id, int amount)
        {
            Shape(id, out int w, out int h, out int max);
            int added = 0;
            foreach (var it in items)
            {
                if (amount <= 0) break;
                if (it.id != id || it.count >= max) continue;
                int k = Mathf.Min(max - it.count, amount);
                it.count += k; amount -= k; added += k;
            }
            while (amount > 0 && FindSpot(w, h, out int fx, out int fy))
            {
                int k = Mathf.Min(max, amount);
                items.Add(new GridItem { id = id, count = k, x = fx, y = fy, w = w, h = h });
                amount -= k; added += k;
            }
            if (added > 0) Changed?.Invoke();
            return added;
        }

        /// <summary>Removes up to <paramref name="amount"/> from the item at <paramref name="index"/>. Returns how many were removed.</summary>
        public int RemoveAt(int index, int amount)
        {
            if (index < 0 || index >= items.Count || amount <= 0) return 0;
            var it = items[index];
            int k = Mathf.Min(it.count, amount);
            it.count -= k;
            if (it.count <= 0) items.RemoveAt(index);
            if (k > 0) Changed?.Invoke();
            return k;
        }

        public void Clear()
        {
            items.Clear();
            Changed?.Invoke();
        }

        bool FindSpot(int w, int h, out int fx, out int fy)
        {
            for (int y = 0; y + h <= rows; y++)
                for (int x = 0; x + w <= cols; x++)
                    if (IsFree(x, y, w, h)) { fx = x; fy = y; return true; }
            fx = fy = -1;
            return false;
        }

        bool IsFree(int x, int y, int w, int h)
        {
            foreach (var it in items)
                if (x < it.x + it.w && it.x < x + w && y < it.y + it.h && it.y < y + h) return false;
            return true;
        }
    }
}
