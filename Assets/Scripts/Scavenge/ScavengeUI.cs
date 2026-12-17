using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CW2.Scavenge
{
    /// <summary>
    /// All scavenging UI, built in code at start-up so the scene stays simple:
    /// HUD (location, backpack, timer), world prompts, search progress, the two-panel loot window,
    /// the last-minute warning and the end-of-trip result screen.
    /// </summary>
    public class ScavengeUI : MonoBehaviour
    {
        [Header("Fonts")]
        public Font titleFont;
        public Font bodyFont;
        public Font handFont;

        [Header("Icons")]
        public Sprite hourglassIcon;
        public Sprite backpackIcon;
        public Sprite exitIcon;
        public Sprite brushX;

        public const string MapSceneName = "Scavenge_Map";
        public const string ShelterSceneName = "Shelter";

        static readonly Color Ink = new Color(0.90f, 0.87f, 0.80f);
        static readonly Color InkDim = new Color(0.90f, 0.87f, 0.80f, 0.55f);
        static readonly Color Panel = new Color(0.07f, 0.07f, 0.08f, 0.94f);
        static readonly Color SlotBg = new Color(0.14f, 0.14f, 0.15f, 1f);
        static readonly Color SlotEdge = new Color(0.42f, 0.40f, 0.36f, 1f);
        static readonly Color Warn = new Color(0.85f, 0.18f, 0.12f);
        static readonly Color WarnBright = new Color(1f, 0.36f, 0.28f);
        static readonly Color ItemBg = new Color(0.22f, 0.21f, 0.19f, 1f);
        static readonly Color ItemBgHover = new Color(0.32f, 0.30f, 0.27f, 1f);
        static readonly Color FoodEdge = new Color(0.62f, 0.56f, 0.44f, 1f);
        static readonly Color MedEdge = new Color(0.66f, 0.36f, 0.32f, 1f);

        ScavengeGame game;
        ItemDatabase db;
        Sprite white, ring, vignette;
        RectTransform canvasRect;   // the 16:9 frame all UI lives in
        CanvasScaler scaler;
        Camera cam;

        Text timerText, backpackText, hintText, toastText;
        Image timerIcon, warningOverlay;
        Outline timerGlow;
        RectTransform containerSide, carryingSide; Text carryingText, lootHint;
        RectTransform prompt; Image promptIcon; Text promptText;
        RectTransform searchRoot; Image searchFill;
        GameObject lootRoot; Text containerTitle, backpackTitle, tooltipText;
        GridPanel backpackPanel, containerPanel;
        GameObject resultRoot;
        Inventory shownBackpack, shownContainer;
        float toastTimer;
        bool warning;

        // ------------------------------------------------------------------ setup

        public void Init(ScavengeGame g, ItemDatabase database, string locationName)
        {
            game = g;
            db = database;
            cam = Camera.main;
            white = MakeSprite(8, (x, y) => Color.white);
            ring = MakeSprite(128, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f));
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 52f) / 9f);
                return new Color(1, 1, 1, a);
            });
            vignette = MakeSprite(256, (x, y) =>
            {
                float dx = (x - 127.5f) / 127.5f, dy = (y - 127.5f) / 127.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, (d - 0.55f) / 0.6f));
            });

            EnsureEventSystem();
            var canvasGo = new GameObject("ScavengeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            // Everything is parented to a frame that matches the camera's 16:9 area.
            var frameGo = new GameObject("Frame16x9", typeof(RectTransform));
            canvasRect = (RectTransform)frameGo.transform;
            canvasRect.SetParent(canvasGo.transform, false);
            canvasRect.pivot = new Vector2(0.5f, 0.5f);
            AspectLock.FitUi(canvasRect, scaler, cam);

            BuildHud(locationName);
            BuildPrompt();
            BuildSearch();
            BuildLoot();
            BuildToast();
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        void BuildWarning()
        {
            warningOverlay = Img(canvasRect, "LastMinuteWarning", vignette, Warn);
            Stretch(warningOverlay.rectTransform);
            warningOverlay.raycastTarget = false;
            warningOverlay.color = new Color(Warn.r, Warn.g, Warn.b, 0f);
        }

        void BuildHud(string locationName)
        {
            var loc = Txt(canvasRect, "Location", titleFont, 58, Ink, TextAnchor.UpperLeft, locationName.ToUpperInvariant());
            Place(loc.rectTransform, new Vector2(0, 1), new Vector2(48, -30), new Vector2(800, 70));
            Shadow(loc.gameObject);

            var bpIcon = Img(canvasRect, "BackpackIcon", backpackIcon, Color.white);
            Place(bpIcon.rectTransform, new Vector2(0, 1), new Vector2(48, -104), new Vector2(46, 46));
            backpackText = Txt(canvasRect, "Backpack", bodyFont, 28, Ink, TextAnchor.MiddleLeft, "");
            Place(backpackText.rectTransform, new Vector2(0, 1), new Vector2(104, -106), new Vector2(500, 42));
            Shadow(backpackText.gameObject);

            timerIcon = Img(canvasRect, "TimerIcon", hourglassIcon, Color.white);
            Place(timerIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(-100, -30), new Vector2(64, 64));
            timerText = Txt(canvasRect, "Timer", titleFont, 76, Ink, TextAnchor.MiddleLeft, "0:00");
            Place(timerText.rectTransform, new Vector2(0.5f, 1), new Vector2(-24, -22), new Vector2(260, 80));
            Shadow(timerText.gameObject);
            timerGlow = timerText.gameObject.AddComponent<Outline>();
            timerGlow.effectDistance = new Vector2(3f, -3f);
            timerGlow.enabled = false;

            hintText = Txt(canvasRect, "Controls", bodyFont, 24, InkDim, TextAnchor.LowerCenter,
                "A / D  move     W / S  climb     F  search     Tab  backpack     Esc  close");
            Place(hintText.rectTransform, new Vector2(0.5f, 0), new Vector2(-600, 64), new Vector2(1200, 40));
        }

        void BuildPrompt()
        {
            prompt = NewRect(canvasRect, "Prompt");
            prompt.sizeDelta = new Vector2(700, 64);
            var bg = Img(prompt, "Back", white, new Color(0, 0, 0, 0.55f));
            Stretch(bg.rectTransform);
            promptIcon = Img(prompt, "Icon", white, Color.white);
            Place(promptIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(8, 26), new Vector2(52, 52));
            promptText = Txt(prompt, "Text", bodyFont, 30, Ink, TextAnchor.MiddleLeft, "");
            Place(promptText.rectTransform, new Vector2(0, 0.5f), new Vector2(72, 32), new Vector2(620, 64));
            prompt.gameObject.SetActive(false);
        }

        void BuildSearch()
        {
            searchRoot = NewRect(canvasRect, "SearchProgress");
            searchRoot.sizeDelta = new Vector2(110, 140);
            var back = Img(searchRoot, "Ring", ring, new Color(1, 1, 1, 0.18f));
            Place(back.rectTransform, new Vector2(0.5f, 1), new Vector2(-45, 0), new Vector2(90, 90));
            searchFill = Img(searchRoot, "Fill", ring, Ink);
            Place(searchFill.rectTransform, new Vector2(0.5f, 1), new Vector2(-45, 0), new Vector2(90, 90));
            searchFill.type = Image.Type.Filled;
            searchFill.fillMethod = Image.FillMethod.Radial360;
            searchFill.fillOrigin = (int)Image.Origin360.Top;
            searchFill.fillClockwise = true;
            var icon = Img(searchRoot, "Hourglass", hourglassIcon, Color.white);
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(-24, -21), new Vector2(48, 48));
            var label = Txt(searchRoot, "Label", bodyFont, 24, Ink, TextAnchor.UpperCenter, "searching...");
            Place(label.rectTransform, new Vector2(0.5f, 1), new Vector2(-100, -92), new Vector2(200, 36));
            Shadow(label.gameObject);
            searchRoot.gameObject.SetActive(false);
        }

        void BuildLoot()
        {
            lootRoot = new GameObject("LootWindow", typeof(RectTransform));
            var root = (RectTransform)lootRoot.transform;
            root.SetParent(canvasRect, false);
            Stretch(root);
            var dim = Img(root, "Dim", white, new Color(0, 0, 0, 0.55f));
            Stretch(dim.rectTransform);

            var panel = Img(root, "Panel", white, Panel);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-640, 330), new Vector2(1280, 680));
            var edge = panel.gameObject.AddComponent<Outline>();
            edge.effectColor = SlotEdge; edge.effectDistance = new Vector2(3, -3);
            var p = panel.rectTransform;

            backpackTitle = Txt(p, "BackpackTitle", titleFont, 50, Ink, TextAnchor.MiddleLeft, "BACKPACK");
            Place(backpackTitle.rectTransform, new Vector2(0, 1), new Vector2(60, -28), new Vector2(520, 60));
            // Right half: the container being looted, or (backpack view) a summary of what you carry.
            containerSide = NewRect(p, "ContainerSide"); Stretch(containerSide);
            carryingSide = NewRect(p, "CarryingSide"); Stretch(carryingSide);

            containerTitle = Txt(containerSide, "ContainerTitle", titleFont, 50, Ink, TextAnchor.MiddleLeft, "");
            Place(containerTitle.rectTransform, new Vector2(0, 1), new Vector2(700, -28), new Vector2(520, 60));

            backpackPanel = BuildGrid(p, new Vector2(60, -110), game.backpackCols, game.backpackRows, true);
            containerPanel = BuildGrid(containerSide, new Vector2(700, -110), 4, 3, false);

            var arrows = Txt(containerSide, "Arrows", titleFont, 64, InkDim, TextAnchor.MiddleCenter, "<  >");
            Place(arrows.rectTransform, new Vector2(0, 1), new Vector2(580, -200), new Vector2(120, 80));

            var carryTitle = Txt(carryingSide, "CarryingTitle", titleFont, 50, Ink, TextAnchor.MiddleLeft, "CARRYING");
            Place(carryTitle.rectTransform, new Vector2(0, 1), new Vector2(700, -28), new Vector2(520, 60));
            carryingText = Txt(carryingSide, "CarryingText", bodyFont, 30, Ink, TextAnchor.UpperLeft, "");
            Place(carryingText.rectTransform, new Vector2(0, 1), new Vector2(700, -110), new Vector2(520, 400));
            carryingText.supportRichText = true;

            lootHint = Txt(p, "Hint", handFont, 28, InkDim, TextAnchor.MiddleLeft, "double-click an item to move it");
            Place(lootHint.rectTransform, new Vector2(0, 1), new Vector2(60, -400), new Vector2(560, 50));

            // Two short lines under the backpack, kept clear of the buttons on the right.
            tooltipText = Txt(p, "Tooltip", bodyFont, 28, Ink, TextAnchor.UpperLeft, "");
            Place(tooltipText.rectTransform, new Vector2(0, 0), new Vector2(60, 175), new Vector2(600, 100));
            tooltipText.lineSpacing = 1.15f;

            Button(containerSide, "TakeAll", "TAKE ALL", new Vector2(700, 50), new Vector2(250, 70), () => game.TakeAll());
            Button(p, "Close", "CLOSE  [ESC]", new Vector2(970, 50), new Vector2(250, 70), () => game.CloseLoot());

            lootRoot.SetActive(false);
        }

        const float Cell = 118f, Gap = 14f;

        class GridPanel
        {
            public RectTransform layer;
            public bool isBackpack;
        }

        GridPanel BuildGrid(RectTransform parent, Vector2 topLeft, int cols, int rows, bool isBackpack)
        {
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    var bg = Img(parent, $"Cell{r}_{c}", white, SlotBg);
                    Place(bg.rectTransform, new Vector2(0, 1), topLeft + new Vector2(c * (Cell + Gap), -r * (Cell + Gap)), new Vector2(Cell, Cell));
                    var o = bg.gameObject.AddComponent<Outline>();
                    o.effectColor = SlotEdge; o.effectDistance = new Vector2(2, -2);
                    bg.raycastTarget = false;
                }
            var layer = NewRect(parent, isBackpack ? "BackpackItems" : "ContainerItems");
            Place(layer, new Vector2(0, 1), topLeft, new Vector2(cols * (Cell + Gap), rows * (Cell + Gap)));
            return new GridPanel { layer = layer, isBackpack = isBackpack };
        }

        void BuildToast()
        {
            toastText = Txt(canvasRect, "Toast", handFont, 40, Ink, TextAnchor.MiddleCenter, "");
            Place(toastText.rectTransform, new Vector2(0.5f, 0), new Vector2(-600, 110), new Vector2(1200, 60));
            Shadow(toastText.gameObject);
            toastText.raycastTarget = false;
        }

        // ------------------------------------------------------------------ runtime

        void Update()
        {
            if (game == null) return;
            AspectLock.FitUi(canvasRect, scaler, cam);
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                var c = toastText.color; c.a = Mathf.Clamp01(toastTimer / 0.6f); toastText.color = c;
            }
            if (warningOverlay != null)
            {
                float a = 0f; // the last-seconds warning is now only on the timer itself
                var c = warningOverlay.color;
                c.a = Mathf.MoveTowards(c.a, a, Time.deltaTime * 2f);
                warningOverlay.color = c;
            }
            if (game.Backpack != null)
                backpackText.text = $"{game.Backpack.UsedCells} / {game.Backpack.Capacity} space";
        }

        public void SetTimer(float secondsLeft, bool isWarning)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(secondsLeft));
            timerText.text = $"{s / 60}:{s % 60:00}";
            if (isWarning)
            {
                // Last seconds: the countdown itself glows red and pulses; the rest of the screen stays calm.
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                timerText.color = Color.Lerp(Warn, WarnBright, pulse);
                timerIcon.color = Color.Lerp(Color.white, WarnBright, 0.6f);
                timerGlow.enabled = true;
                timerGlow.effectColor = new Color(1f, 0.12f, 0.06f, 0.3f + 0.45f * pulse);
            }
            else
            {
                timerText.color = Ink;
                timerIcon.color = Color.white;
                timerGlow.enabled = false;
            }
            warning = isWarning;
        }

        public void ShowPrompt(Vector3 worldPos, Sprite icon, string text)
        {
            prompt.gameObject.SetActive(true);
            promptIcon.sprite = icon != null ? icon : white;
            promptText.text = text;
            prompt.sizeDelta = new Vector2(Mathf.Max(260f, promptText.preferredWidth + 96f), 64f);
            prompt.anchoredPosition = WorldToCanvas(worldPos) + new Vector2(-prompt.sizeDelta.x * 0.5f, prompt.sizeDelta.y);
        }

        public void HidePrompt() { if (prompt != null) prompt.gameObject.SetActive(false); }

        public void ShowSearchProgress(Vector3 worldPos, float t)
        {
            searchRoot.gameObject.SetActive(true);
            searchFill.fillAmount = Mathf.Clamp01(t);
            searchRoot.anchoredPosition = WorldToCanvas(worldPos) + new Vector2(-55f, 140f);
        }

        public void HideSearchProgress() { if (searchRoot != null) searchRoot.gameObject.SetActive(false); }

        public void Toast(string message)
        {
            toastText.text = message;
            toastTimer = 2.4f;
        }

        public void OpenLoot(Inventory backpack, Inventory container, string containerName)
        {
            shownBackpack = backpack; shownContainer = container;
            backpack.Changed -= Refresh; backpack.Changed += Refresh;
            container.Changed -= Refresh; container.Changed += Refresh;
            containerTitle.text = containerName.ToUpperInvariant();
            tooltipText.text = "";
            containerSide.gameObject.SetActive(true);
            carryingSide.gameObject.SetActive(false);
            lootHint.text = "double-click an item to move it";
            lootRoot.SetActive(true);
            Refresh();
            Tips.Show("scav_loot", "Searching",
                "Double-click an item to put it in your backpack, and double-click it again to take it back out. "
              + "Space is tight: nothing stacks out here, and big things like a first aid kit take two cells.", bodyFont);
        }

        /// <summary>Backpack only (Tab while exploring): what you carry and what it is worth back home.</summary>
        public void OpenBackpack(Inventory backpack)
        {
            shownBackpack = backpack; shownContainer = null;
            backpack.Changed -= Refresh; backpack.Changed += Refresh;
            tooltipText.text = "";
            containerSide.gameObject.SetActive(false);
            carryingSide.gameObject.SetActive(true);
            lootHint.text = "hover an item to see what it is      Tab / Esc  close";
            lootRoot.SetActive(true);
            Refresh();
        }

        string CarryingSummary(Inventory inv)
        {
            if (inv == null || inv.IsEmpty) return "Nothing yet.\n\n<color=#9a958a>Search the furniture with [F].</color>";
            var counts = new Dictionary<string, int>();
            var order = new List<string>();
            foreach (var it in inv.items)
            {
                if (!counts.ContainsKey(it.id)) { counts[it.id] = 0; order.Add(it.id); }
                counts[it.id] += it.count;
            }
            int food = 0, medicine = 0, kits = 0;
            var lines = new System.Text.StringBuilder();
            foreach (var id in order)
            {
                var def = db.Get(id);
                if (def == null) continue;
                if (def.category == ItemCategory.Food) food += def.Food * counts[id];
                else if (def.IsMedicalKit) kits += counts[id];
                else medicine += counts[id];
                lines.Append(def.displayName).Append("  x").Append(counts[id]).Append('\n');
            }
            return $"Food  +{food}\nMedicine  +{medicine}\nMedical kits  +{kits}\n<color=#9a958a>space used  {inv.UsedCells} / {inv.Capacity}</color>\n\n{lines}";
        }

        // ------------------------------------------------------------------ notes

        GameObject noteRoot;
        Text noteText;
        static readonly Color NoteInk = new Color(0.11f, 0.13f, 0.26f);   // blue-black pen

        public void ShowNote(string text)
        {
            if (noteRoot == null) BuildNote();
            noteText.text = text;
            noteRoot.SetActive(true);
            noteRoot.transform.SetAsLastSibling();
        }

        public void HideNote()
        {
            if (noteRoot != null) noteRoot.SetActive(false);
        }

        void BuildNote()
        {
            noteRoot = new GameObject("Note", typeof(RectTransform));
            var root = (RectTransform)noteRoot.transform;
            root.SetParent(canvasRect, false);
            Stretch(root);

            var dim = Img(root, "Dim", white, new Color(0f, 0f, 0f, 0.62f));
            Stretch(dim.rectTransform);
            var close = dim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() => game.CloseNote());   // a click anywhere puts it down

            var paper = Img(root, "Paper", PaperSprite(), Color.white);
            paper.raycastTarget = false;
            var prt = paper.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, 30f);
            prt.sizeDelta = new Vector2(880f, 720f);
            prt.localEulerAngles = new Vector3(0f, 0f, -1.6f);        // dropped on the table, not lined up

            noteText = Txt(prt, "Writing", handFont, 34, NoteInk, TextAnchor.UpperLeft, "");
            var trt = noteText.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.offsetMin = new Vector2(108f, 56f);
            trt.offsetMax = new Vector2(-64f, -62f);
            noteText.horizontalOverflow = HorizontalWrapMode.Wrap;
            noteText.verticalOverflow = VerticalWrapMode.Truncate;
            noteText.lineSpacing = 1.05f;
            noteText.resizeTextForBestFit = true;
            noteText.resizeTextMinSize = 22;
            noteText.resizeTextMaxSize = 34;
            noteText.raycastTarget = false;

            var hint = Txt(root, "Hint", bodyFont, 24, InkDim, TextAnchor.MiddleCenter, "[F] or click  to put it down");
            Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-400f, -350f), new Vector2(800f, 40f));
            noteRoot.SetActive(false);
        }

        // A sheet of lined paper: warm off-white with grain, faint stains, ruled lines, a margin, a fold and rough edges.
        static Sprite PaperSprite()
        {
            const int w = 512, h = 420;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float r = 0.93f, g = 0.895f, b = 0.80f;
                    uint hsh = (uint)(x * 374761393 + y * 668265263); hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
                    float grain = (((hsh ^ (hsh >> 16)) & 255) / 255f - 0.5f) * 0.035f;
                    float stain = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.012f + 3.1f, y * 0.012f + 7.7f) - 0.55f) * 0.18f;
                    r += grain - stain * 0.6f; g += grain - stain * 0.8f; b += grain - stain * 1.2f;

                    int ry = h - 1 - y;                                                    // from the top
                    if (ry > 64 && (ry - 64) % 24 == 0) { r -= 0.10f; g -= 0.06f; b += 0.02f; }   // ruled lines
                    if (x == 52 || x == 53) { r += 0.02f; g -= 0.10f; b -= 0.08f; }               // margin
                    if (Mathf.Abs(ry - h / 2) <= 1) { r -= 0.05f; g -= 0.05f; b -= 0.05f; }     // fold
                    else if (ry - h / 2 == 2) { r += 0.03f; g += 0.03f; b += 0.03f; }

                    // darker towards the edges, and a rough torn outline
                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    float shade = 1f - Mathf.Clamp01(edge / 36f);
                    r -= shade * 0.12f; g -= shade * 0.13f; b -= shade * 0.14f;
                    float rough = 2f + 5f * Mathf.PerlinNoise((x + y) * 0.07f, (x - y) * 0.05f);
                    byte a = edge < rough ? (byte)0 : (byte)255;

                    px[y * w + x] = new Color32((byte)(Mathf.Clamp01(r) * 255f), (byte)(Mathf.Clamp01(g) * 255f), (byte)(Mathf.Clamp01(b) * 255f), a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        public void CloseLoot()
        {
            if (shownBackpack != null) shownBackpack.Changed -= Refresh;
            if (shownContainer != null) shownContainer.Changed -= Refresh;
            shownContainer = null;
            lootRoot.SetActive(false);
        }

        void Refresh()
        {
            Fill(backpackPanel, shownBackpack);
            Fill(containerPanel, shownContainer);
            if (carryingSide != null && carryingSide.gameObject.activeSelf) carryingText.text = CarryingSummary(shownBackpack);
            if (shownBackpack != null)
                backpackTitle.text = $"BACKPACK   {shownBackpack.UsedCells}/{shownBackpack.Capacity}";
        }

        void Fill(GridPanel panel, Inventory inv)
        {
            for (int i = panel.layer.childCount - 1; i >= 0; i--) Destroy(panel.layer.GetChild(i).gameObject);
            if (inv == null) return;
            for (int i = 0; i < inv.items.Count; i++)
            {
                var it = inv.items[i];
                var def = db.Get(it.id);
                var size = new Vector2(it.w * Cell + (it.w - 1) * Gap, it.h * Cell + (it.h - 1) * Gap);
                var bg = Img(panel.layer, $"Item{i}", white, ItemBg);
                Place(bg.rectTransform, new Vector2(0, 1), new Vector2(it.x * (Cell + Gap), -it.y * (Cell + Gap)), size);
                bg.raycastTarget = true;
                var o = bg.gameObject.AddComponent<Outline>();
                o.effectColor = def != null && def.category == ItemCategory.Medicine ? MedEdge : FoodEdge;
                o.effectDistance = new Vector2(2, -2);
                float iconSize = Mathf.Min(size.x, size.y) - 26f;
                var icon = Img(bg.rectTransform, "Icon", def != null ? def.icon : white, Color.white);
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-iconSize / 2f, iconSize / 2f), new Vector2(iconSize, iconSize));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var count = Txt(bg.rectTransform, "Count", titleFont, 34, Ink, TextAnchor.LowerRight, it.count > 1 ? it.count.ToString() : "");
                Place(count.rectTransform, new Vector2(1, 0), new Vector2(-60, 44), new Vector2(54, 44));
                Shadow(count.gameObject);
                var view = bg.gameObject.AddComponent<SlotView>();
                view.ui = this; view.index = i; view.isBackpack = panel.isBackpack; view.background = bg;
            }
        }

        internal void SlotHover(SlotView v, bool enter)
        {
            if (v.background != null) v.background.color = enter ? ItemBgHover : ItemBg;
            if (!enter) { tooltipText.text = ""; return; }
            var inv = v.isBackpack ? shownBackpack : shownContainer;
            if (inv == null || v.index >= inv.items.Count) { tooltipText.text = ""; return; }
            var s = inv.items[v.index];
            var def = db.Get(s.id);
            if (def == null) return;
            tooltipText.text = $"{def.displayName}\n<color=#9a958a>{def.KindLabel}  ·  {def.ShelterEffect}  ·  {def.width}x{def.height}</color>";
        }

        internal void SlotDoubleClick(SlotView v)
        {
            tooltipText.text = "";
            if (v.isBackpack) game.MoveToContainer(v.index);
            else game.MoveToBackpack(v.index);
        }

        public void ShowResult(RaidResult r)
        {
            if (resultRoot != null) Destroy(resultRoot);
            resultRoot = new GameObject("Result", typeof(RectTransform));
            var root = (RectTransform)resultRoot.transform;
            root.SetParent(canvasRect, false);
            Stretch(root);
            var bg = Img(root, "Back", white, new Color(0.03f, 0.03f, 0.035f, 0.96f));
            Stretch(bg.rectTransform);

            string title = r.escaped ? "BACK AT THE SHELTER" : "CAUGHT OUT AFTER DARK";
            string sub = r.escaped
                ? $"You made it back from the {r.location.ToLowerInvariant()}."
                : "The storm closed in. You dropped half of what you carried, and the cold has given you a fever.";
            var t = Txt(root, "Title", titleFont, 110, r.escaped ? Ink : Warn, TextAnchor.MiddleCenter, title);
            Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(-900, -120), new Vector2(1800, 130));
            var st = Txt(root, "Sub", handFont, 40, InkDim, TextAnchor.MiddleCenter, sub);
            Place(st.rectTransform, new Vector2(0.5f, 1), new Vector2(-900, -250), new Vector2(1800, 60));

            int i = 0;
            foreach (var s in r.items)
            {
                var def = db.Get(s.id);
                if (def == null) continue;
                var slot = Img(root, "Item", white, SlotBg);
                float x = -((Mathf.Min(r.items.Count, 8) * 132f) - 14f) / 2f + (i % 8) * 132f;
                Place(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 110 - (i / 8) * 132f), new Vector2(118, 118));
                var icon = Img(slot.rectTransform, "Icon", def.icon, Color.white);
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-46, 46), new Vector2(92, 92));
                var c = Txt(slot.rectTransform, "Count", titleFont, 34, Ink, TextAnchor.LowerRight, s.count > 1 ? s.count.ToString() : "");
                Place(c.rectTransform, new Vector2(1, 0), new Vector2(-60, 44), new Vector2(54, 44));
                i++;
            }
            if (r.items.Count == 0)
            {
                var none = Txt(root, "Nothing", handFont, 46, InkDim, TextAnchor.MiddleCenter, "You came back empty-handed.");
                Place(none.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-600, 60), new Vector2(1200, 80));
            }
            var sum = Txt(root, "Summary", bodyFont, 34, Ink, TextAnchor.MiddleCenter,
                $"Food  +{Mathf.RoundToInt(r.totalFullness / GameConfig.FullnessPerRation)} rations          Medicine  +{r.medicineItems * GameConfig.MedicinePerItem}          Medical kits  +{r.bigMedicineItems}");
            Place(sum.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-700, -170), new Vector2(1400, 60));

            // Back to the shelter, where the loot becomes supplies; falls back to the map if the shelter isn't built in.
            bool shelter = Application.CanStreamedLevelBeLoaded(ShelterSceneName);
            Button(root, "Continue", shelter ? "BACK TO THE SHELTER" : "BACK TO THE MAP", new Vector2(-200, 70), new Vector2(400, 80),
                () => SceneManager.LoadScene(shelter ? ShelterSceneName
                    : Application.CanStreamedLevelBeLoaded(MapSceneName) ? MapSceneName : SceneManager.GetActiveScene().name),
                new Vector2(0.5f, 0));
        }

        // ------------------------------------------------------------------ helpers

        Vector2 WorldToCanvas(Vector3 world)
        {
            if (cam == null) cam = Camera.main;
            Vector2 screen = cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
            return local;
        }

        static Sprite MakeSprite(int size, System.Func<int, int, Color> f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) px[y * size + x] = f(x, y);
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = NewRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        Text Txt(Transform parent, string name, Font font, int size, Color color, TextAnchor anchor, string text)
        {
            var rt = NewRect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font != null ? font : bodyFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.text = text;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        void Button(Transform parent, string name, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, Vector2? anchor = null)
        {
            var bg = Img(parent, name, white, new Color(0.16f, 0.15f, 0.14f, 1f));
            Place(bg.rectTransform, anchor ?? new Vector2(0, 0), pos + new Vector2(0, size.y), size);
            var o = bg.gameObject.AddComponent<Outline>();
            o.effectColor = SlotEdge; o.effectDistance = new Vector2(2, -2);
            var b = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.5f, 1.45f, 1.35f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = colors;
            b.onClick.AddListener(() => { if (game != null && game.sfx) game.sfx.Click(); });
            b.onClick.AddListener(onClick);
            var t = Txt(bg.rectTransform, "Label", titleFont, 40, Ink, TextAnchor.MiddleCenter, label);
            Stretch(t.rectTransform);
        }

        /// <summary>Anchors <paramref name="rt"/> at <paramref name="anchor"/> with its top-left corner at <paramref name="topLeft"/>.</summary>
        static void Place(RectTransform rt, Vector2 anchor, Vector2 topLeft, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeft;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Shadow(GameObject go)
        {
            var s = go.AddComponent<UnityEngine.UI.Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.85f);
            s.effectDistance = new Vector2(2, -2);
        }
    }
}
