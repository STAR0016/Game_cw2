using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CW2.Scavenge
{
    /// <summary>What the player brought home. The shelter (allocation) side reads ScavengeGame.LastResult.</summary>
    public class RaidResult
    {
        public string location;
        public bool escaped;
        public float secondsUsed;
        public List<ItemStack> items = new List<ItemStack>();
        public List<ItemStack> lost = new List<ItemStack>();
        public float totalFullness;   // kept food, in fullness (each item's Food x FullnessPerRation, so it divides exactly)
        public int medicineItems;     // number of kept ordinary (1-cell) medicine items
        public int bigMedicineItems;  // number of kept big (multi-cell) medicine items: first aid kit, IV drip
    }

    /// <summary>Runs one scavenging trip: timer, searching, looting, leaving.</summary>
    public class ScavengeGame : MonoBehaviour
    {
        public static RaidResult LastResult;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { LastResult = null; }

        public ScavengeLevel level;
        public ScavengePlayer player;
        public ScavengeUI ui;
        public ScavengeAudio sfx;
        public ItemDatabase database;

        [Header("Rules")]
        public float raidSeconds = 270f;   // overridden by RaidSecondsFor (one table for the map and the scenes)

        // Daylight on site follows the size of the building (floors, ladders and search spots), about 1.3x
        // the fastest possible full sweep, so a good run searches most of it but rarely all of it.
        public static float RaidSecondsFor(string location, float fallback)
        {
            switch (location)
            {
                case "Clinic":          return 90f;    // 2 floors,  8 spots
                case "Corner Store":    return 100f;   // 2 floors,  9 spots
                case "Apartment Block": return 120f;   // 3 floors, 10 spots
                case "School":          return 140f;   // 3 floors, 10 spots, long corridors
                case "Hospital":        return 170f;   // 4 floors, 12 spots
            }
            return fallback;
        }

        // How much of the daylight the cold takes today: none at -2C, up to 20% at -30C.
        public static float ColdFraction()
        {
            if (!GameState.Started) return 0f;
            float t = DayDisplay.TemperatureOn(GameState.Day);
            return 0.2f * Mathf.Clamp01((-t - 2f) / 28f);
        }

        // The cold's share for one place, in seconds, rounded to 5 so it reads cleanly on the map.
        public static int ColdPenaltySeconds(string location, float fallback)
        {
            return Mathf.RoundToInt(RaidSecondsFor(location, fallback) * ColdFraction() / 5f) * 5;
        }

        // What you actually get today: the place's daylight minus the cold.
        public static float RaidSecondsToday(string location, float fallback)
        {
            return Mathf.Max(45f, RaidSecondsFor(location, fallback) - ColdPenaltySeconds(location, fallback));
        }
        public float warningSeconds = 30f;
        public float searchSeconds = 3.5f;
        public int backpackCols = 4;
        public int backpackRows = 2;

        public Inventory Backpack { get; private set; }
        public float TimeLeft { get; private set; }

        enum State { Exploring, Searching, Looting, Backpack, Reading, Finished }
        State state = State.Exploring;
        public bool IsSearching => state == State.Searching;
        LootContainer[] containers;
        LootContainer focused;
        LootContainer active;
        float searchTimer;
        int lastTickSecond = -1;
        bool warned;

        void Start()
        {
            Backpack = new Inventory(backpackCols, backpackRows, database);
            containers = FindObjectsByType<LootContainer>();
            var rng = new System.Random(System.Environment.TickCount);
            foreach (var c in containers) c.Generate(rng, database);
            ScavengeNotes.Apply(level.locationName, containers, database);
            raidSeconds = RaidSecondsToday(level.locationName, raidSeconds);
            TimeLeft = raidSeconds;
            ui.Init(this, database, level.locationName);
            Tips.Show("scav_controls", "Out in the snow",
                "A / D to walk, W / S to climb the ladders. Walk up to furniture and press F to search it; Tab opens your backpack. "
              + "To go home, walk back to the broken wall on the left of the ground floor and press F. "
              + "The clock at the top is the daylight you have left.", ui.bodyFont);
        }

        void Update()
        {
            if (state == State.Finished) return;
            if (Tips.IsOpen) return;           // a tip is up: the game is paused and keys belong to the tip
            if (state == State.Reading)        // reading a note: the clock waits
            {
                var k = Keyboard.current;
                if (k != null && (k.fKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) CloseNote();
                return;
            }

            TimeLeft -= Time.deltaTime;
            bool warning = TimeLeft <= warningSeconds;
            ui.SetTimer(TimeLeft, warning);
            if (warning)
            {
                if (!warned)
                {
                    warned = true;
                    if (sfx) sfx.LastMinute();
                    Tips.Show("scav_dark", "It's getting dark",
                        "Get back to the broken wall on the left of the ground floor and press F. If the dark catches you out here, "
                      + "you'll drop half of what you're carrying on the way home, and spend tomorrow in bed with a fever.", ui.bodyFont);
                }
                int s = Mathf.CeilToInt(TimeLeft);
                if (s != lastTickSecond) { lastTickSecond = s; if (sfx) sfx.Tick(); }
            }
            if (TimeLeft <= 0f) { Finish(false); return; }

            var kb = Keyboard.current;
            bool interact = kb != null && kb.fKey.wasPressedThisFrame;
            bool cancel = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool bag = kb != null && kb.tabKey.wasPressedThisFrame;

            switch (state)
            {
                case State.Exploring:
                    if (bag && !player.IsClimbing) OpenBackpack();
                    else UpdateExploring(interact);
                    break;
                case State.Backpack:
                    if (cancel || bag || interact) CloseLoot();
                    break;
                case State.Searching: UpdateSearching(cancel); break;
                case State.Looting:
                    if (cancel || interact) CloseLoot();
                    break;
            }
        }

        void UpdateExploring(bool interact)
        {
            LootContainer nearest = null;
            if (!player.IsClimbing)
            {
                float best = float.MaxValue;
                float px = player.transform.position.x;
                foreach (var c in containers)
                {
                    if (c.floor != player.Floor) continue;
                    float d = Mathf.Abs(c.transform.position.x - px);
                    if (d <= c.halfWidth && d < best) { best = d; nearest = c; }
                }
            }
            if (nearest != focused)
            {
                if (focused != null) focused.SetHighlighted(false);
                focused = nearest;
                if (focused != null) focused.SetHighlighted(true);
            }

            bool atExit = !player.IsClimbing && level.IsAtExit(player.Floor, player.transform.position.x);

            if (focused != null)
            {
                bool noteOnly = focused.Searched && focused.HasNote && focused.Contents.IsEmpty;
                bool emptied = focused.Searched && focused.Contents.IsEmpty && !noteOnly;
                string text = !focused.Searched ? $"[F]  Search {focused.displayName}"
                    : noteOnly ? "[F]  Read the note"
                    : emptied ? $"Nothing left in the {focused.displayName}"
                    : $"[F]  Open {focused.displayName}";
                ui.ShowPrompt(focused.transform.position + Vector3.up * 2.1f, focused.icon, text);
                if (interact && !emptied)
                {
                    if (noteOnly) OpenNote(focused);
                    else if (focused.Searched) OpenLoot(focused);
                    else StartSearch(focused);
                }
            }
            else if (atExit)
            {
                ui.ShowPrompt(player.transform.position + Vector3.up * 2.3f, ui.exitIcon, "[F]  Return to the shelter");
                if (interact) Finish(true);
            }
            else ui.HidePrompt();
        }

        /// <summary>Starts searching the container the player is standing at (also used by tests).</summary>
        public void SearchFocused()
        {
            if (state == State.Exploring && focused != null && !focused.Searched) StartSearch(focused);
        }

        void StartSearch(LootContainer c)
        {
            active = c;
            state = State.Searching;
            searchTimer = 0f;
            player.InputLocked = true;
            ui.HidePrompt();
            if (sfx) sfx.SetRummaging(true);
        }

        void UpdateSearching(bool cancel)
        {
            if (cancel || ScavengePlayer.MovementKeyHeld())
            {
                state = State.Exploring;
                player.InputLocked = false;
                ui.HideSearchProgress();
                if (sfx) sfx.SetRummaging(false);
                active = null;
                return;
            }
            searchTimer += Time.deltaTime;
            ui.ShowSearchProgress(player.transform.position + Vector3.up * 2.2f, searchTimer / searchSeconds);
            if (searchTimer >= searchSeconds)
            {
                ui.HideSearchProgress();
                if (sfx) sfx.SetRummaging(false);
                active.MarkSearched();
                if (active.HasNote) OpenNote(active);
                else if (active.Contents.IsEmpty)
                {
                    ui.Toast($"The {active.displayName.ToLowerInvariant()} is empty.");
                    if (sfx) sfx.Empty();
                    active.RefreshGlow();
                    state = State.Exploring;
                    player.InputLocked = false;
                    active = null;
                }
                else OpenLoot(active);
            }
        }

        // A note found while searching: shown on paper, with the clock paused; anything left beside it opens after.
        void OpenNote(LootContainer c)
        {
            active = c;
            state = State.Reading;
            player.InputLocked = true;
            ui.HidePrompt();
            if (sfx) sfx.OpenContainer();
            if (!string.IsNullOrEmpty(c.noteFlag)) GameState.SetFlag(c.noteFlag);
            ui.ShowNote(c.note);
        }

        public void CloseNote()
        {
            if (state != State.Reading) return;
            ui.HideNote();
            var c = active;
            if (c != null && !c.Contents.IsEmpty) { OpenLoot(c); return; }
            state = State.Exploring;
            player.InputLocked = false;
            if (c != null) c.RefreshGlow();
            active = null;
        }

        void OpenLoot(LootContainer c)
        {
            active = c;
            state = State.Looting;
            player.InputLocked = true;
            ui.HidePrompt();
            if (sfx) sfx.OpenContainer();
            ui.OpenLoot(Backpack, c.Contents, c.displayName);
        }

        void OpenBackpack()
        {
            state = State.Backpack;
            player.InputLocked = true;
            ui.HidePrompt();
            if (focused != null) { focused.SetHighlighted(false); focused = null; }
            if (sfx) sfx.OpenContainer();
            ui.OpenBackpack(Backpack);
        }

        public void CloseLoot()
        {
            if (state == State.Backpack)
            {
                ui.CloseLoot();
                state = State.Exploring;
                player.InputLocked = false;
                return;
            }
            if (state != State.Looting) return;
            ui.CloseLoot();
            if (active != null) active.RefreshGlow();
            active = null;
            state = State.Exploring;
            player.InputLocked = false;
        }

        // ---- transfers, called by the UI (double-click / Take All) ----

        public void MoveToBackpack(int containerIndex)
        {
            if (active == null || containerIndex >= active.Contents.items.Count) return;
            var it = active.Contents.items[containerIndex];
            string id = it.id;
            int moved = Backpack.Add(id, it.count);
            if (moved > 0) { active.Contents.RemoveAt(containerIndex, moved); PlayMove(id); }
            else { ui.Toast("No room in your backpack."); if (sfx) sfx.Full(); }
        }

        public void MoveToContainer(int backpackIndex)
        {
            if (active == null || backpackIndex >= Backpack.items.Count) return;
            var it = Backpack.items[backpackIndex];
            string id = it.id;
            int moved = active.Contents.Add(id, it.count);
            if (moved > 0) { Backpack.RemoveAt(backpackIndex, moved); PlayMove(id); }
        }

        public void TakeAll()
        {
            if (active == null) return;
            bool any = false;
            for (int i = active.Contents.items.Count - 1; i >= 0; i--)
            {
                var it = active.Contents.items[i];
                int moved = Backpack.Add(it.id, it.count);
                if (moved > 0) { active.Contents.RemoveAt(i, moved); any = true; }
            }
            if (any && sfx) sfx.MoveItem(false);
            if (!active.Contents.IsEmpty) { ui.Toast("No room in your backpack."); if (sfx) sfx.Full(); }
        }

        void PlayMove(string id)
        {
            if (!sfx) return;
            var def = database.Get(id);
            sfx.MoveItem(def != null && def.category == ItemCategory.Medicine);
        }

        void Finish(bool escaped)
        {
            if ((active != null && state == State.Looting) || state == State.Backpack) ui.CloseLoot();
            if (sfx) { sfx.SetRummaging(false); if (escaped) sfx.Exit(); else sfx.Caught(); }
            state = State.Finished;
            player.InputLocked = true;
            ui.HidePrompt();
            ui.HideSearchProgress();

            var result = new RaidResult
            {
                location = level.locationName,
                escaped = escaped,
                secondsUsed = raidSeconds - Mathf.Max(0f, TimeLeft)
            };
            // Merge stacks of the same item, keeping the order they were picked up in.
            var totals = new List<ItemStack>();
            foreach (var it in Backpack.items)
            {
                var existing = totals.Find(x => x.id == it.id);
                if (existing != null) existing.count += it.count;
                else totals.Add(new ItemStack(it.id, it.count));
            }
            foreach (var s in totals)
            {
                // Caught out after dark: half of everything is dropped while fleeing.
                int kept = escaped ? s.count : s.count / 2;
                if (kept > 0)
                {
                    result.items.Add(new ItemStack(s.id, kept));
                    var def = database.Get(s.id);
                    if (def != null && def.category == ItemCategory.Medicine)
                    {
                        if (def.width * def.height > 1) result.bigMedicineItems += kept;
                        else result.medicineItems += kept;
                    }
                    else if (def != null) result.totalFullness += def.Food * GameConfig.FullnessPerRation * kept;
                }
                if (s.count - kept > 0) result.lost.Add(new ItemStack(s.id, s.count - kept));
            }
            LastResult = result;
            ui.ShowResult(result);
        }
    }
}
