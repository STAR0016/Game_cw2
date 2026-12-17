using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>A searchable spot painted in the background (fridge, wardrobe, boxes...).</summary>
    public class LootContainer : MonoBehaviour
    {
        public string displayName = "Cupboard";
        public Sprite icon;
        public int floor;
        public float halfWidth = 0.7f;

        [Header("Loot")]
        public string[] lootPool = new string[0];
        public int minItems = 1;
        public int maxItems = 3;
        [Range(0f, 1f)] public float emptyChance = 0.15f;
        public int gridCols = 4;
        public int gridRows = 3;

        [Header("Visuals")]
        public LightFlicker glow;
        public SpriteRenderer searchedMark;
        public float idleIntensity = 0.4f;
        public float highlightIntensity = 0.85f;
        public float searchedIntensity = 0.12f;

        public Inventory Contents { get; private set; }
        public bool Searched { get; private set; }

        // A handwritten note left here (set at runtime by ScavengeNotes; not saved in the scene).
        [System.NonSerialized] public string note;
        [System.NonSerialized] public string noteFlag;
        public bool HasNote => !string.IsNullOrEmpty(note);

        /// <summary>Nothing here any more (the note was read on an earlier trip).</summary>
        public void MakeEmpty(ItemDatabase db)
        {
            note = null;
            noteFlag = null;
            Contents = new Inventory(gridCols, gridRows, db);
            RefreshGlow();
        }

        /// <summary>Replaces whatever was rolled with a note, plus anything left beside it.</summary>
        public void SetNote(string text, string flag, string[] items, ItemDatabase db)
        {
            note = text;
            noteFlag = flag;
            Contents = new Inventory(gridCols, gridRows, db);
            if (items != null) foreach (var id in items) Contents.Add(id, 1);
            RefreshGlow();
        }

        bool highlighted;

        public void Generate(System.Random rng, ItemDatabase db)
        {
            Contents = new Inventory(gridCols, gridRows, db);
            Searched = false;
            if (searchedMark != null) searchedMark.enabled = false;
            if (lootPool.Length > 0 && rng.NextDouble() >= emptyChance)
            {
                int n = rng.Next(minItems, maxItems + 1);
                for (int i = 0; i < n; i++)
                    Contents.Add(lootPool[rng.Next(lootPool.Length)], 1);
            }
            RefreshGlow();
        }

        public void SetHighlighted(bool on)
        {
            if (highlighted == on) return;
            highlighted = on;
            RefreshGlow();
        }

        public void MarkSearched()
        {
            Searched = true;
            RefreshGlow();
        }

        /// <summary>Call after the loot window closes: an emptied container goes dark and gets a brush X.</summary>
        public void RefreshGlow()
        {
            bool empty = Contents == null || Contents.IsEmpty;
            if (searchedMark != null) searchedMark.enabled = Searched && empty;
            if (glow == null) return;
            if (Searched && empty) glow.targetIntensity = highlighted ? searchedIntensity : 0f;
            else if (highlighted) glow.targetIntensity = highlightIntensity;
            else glow.targetIntensity = Searched ? searchedIntensity : idleIntensity;
        }
    }
}
