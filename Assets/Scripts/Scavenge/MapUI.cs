using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CW2.Scavenge
{
    [System.Serializable]
    public class MapLocation
    {
        public string displayName;
        public string sceneName;          // empty = not scouted yet (locked)
        public Sprite preview;
        [Tooltip("Marker position on the map (on the building's roof), 0..1 from the bottom-left corner.")]
        public Vector2 mapPosition;
        public string distance;           // "Near" / "Medium" / "Far"
        public string danger;             // "Low" / "Medium" / "High"
        public string likelyLoot;
        public float minutesOnSite;
        [TextArea] public string note;
    }

    /// <summary>Night map: pick where to scavenge, then go. Built in code like the scavenging UI.</summary>
    public class MapUI : MonoBehaviour
    {
        public Sprite mapSprite;
        public Sprite shelterIcon;
        public Sprite lockedIcon;
        public Font titleFont, bodyFont, handFont;
        public AudioClip clickSound;
        [Tooltip("Where the circled shelter house is drawn on the map, 0..1 from the bottom-left corner.")]
        public Vector2 shelterPosition = new Vector2(0.4625f, 0.278f);
        public List<MapLocation> locations = new List<MapLocation>();

        static readonly Color Ink = new Color(0.90f, 0.87f, 0.80f);
        static readonly Color InkDim = new Color(0.90f, 0.87f, 0.80f, 0.6f);
        static readonly Color Dark = new Color(0.07f, 0.07f, 0.08f, 0.94f);
        static readonly Color Edge = new Color(0.42f, 0.40f, 0.36f, 1f);
        static readonly Color Warm = new Color(1f, 0.7f, 0.38f);
        // Text written straight onto the paper map: charcoal ink with a faint paper-coloured halo.
        static readonly Color PaperInk = new Color(0.10f, 0.09f, 0.08f);
        static readonly Color PaperInkDim = new Color(0.10f, 0.09f, 0.08f, 0.55f);
        static readonly Color PaperHalo = new Color(0.86f, 0.85f, 0.82f, 0.85f);

        Camera cam;
        CanvasScaler scaler;
        RectTransform frame, mapRect;
        Sprite white, dot, pencilRing;
        readonly List<Image> scribbles = new List<Image>();
        readonly List<Text> labels = new List<Text>();
        static readonly Color NameInk = new Color(0.02f, 0.02f, 0.02f);
        float drawT = 1f;
        const float DrawSeconds = 0.35f;
        Image previewImg;
        Text nameText, infoText, noteText, goLabel;
        Button goButton;
        AudioSource audioSource;
        readonly List<Image> markers = new List<Image>();
        int selected = -1;

        void Start()
        {
            cam = Camera.main;
            white = MakeSprite(8, (x, y) => Color.white);
            dot = MakeSprite(64, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                return new Color(1, 1, 1, Mathf.Clamp01((30f - d) / 2f));
            });
            pencilRing = MakePencilRing();
            audioSource = gameObject.AddComponent<AudioSource>();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("MapCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            frame = Rect(canvasGo.transform, "Frame16x9");
            frame.pivot = new Vector2(0.5f, 0.5f);
            AspectLock.FitUi(frame, scaler, cam);

            // The hand-drawn map fills the whole screen; its empty right-hand snowfield sits under the panel.
            var map = Img(frame, "Map", mapSprite, new Color(0.92f, 0.92f, 0.93f));
            Place(map.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(1920, 1080), new Vector2(0, 0));
            mapRect = map.rectTransform;

            // Day number and temperature come from the shelter's state (absent when the map is played on its own).
            string titleText = GameState.Started ? $"DAY {GameState.Day}  \u2014  WHERE TO TODAY?" : "WHERE TO TODAY?";
            var title = Txt(frame, "Title", titleFont, 72, PaperInk, TextAnchor.UpperLeft, titleText);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(46, -26), new Vector2(700, 90), new Vector2(0, 1));
            Halo(title.gameObject, 2);
            string temp = GameState.Started ? $"{DayDisplay.TemperatureOn(GameState.Day)}\u00B0C outside.  " : "";
            int coldPct = Mathf.RoundToInt(ScavengeGame.ColdFraction() * 100f);
            string subText = coldPct > 0
                ? temp + "The cold cuts your daylight by " + coldPct + "%. Pick one place."
                : temp + "Be back before dark. Pick one place.";
            var sub = Txt(frame, "Sub", handFont, 32, PaperInk, TextAnchor.UpperLeft, subText);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(50, -108), new Vector2(760, 44), new Vector2(0, 1));
            Halo(sub.gameObject, 1.5f);

            BuildShelterAndMarkers();
            BuildPanel();
            BuildBackButton();
            ShowLastTrip();

            int first = locations.FindIndex(l => !string.IsNullOrEmpty(l.sceneName));
            if (first >= 0) Select(first);

            Tips.Show("map", "Choosing where to go",
                "Click a place on the map to see what's there, how dangerous it is and how much daylight you'll have, then press SET OUT. "
              + "Bigger buildings hold more and give you more time to search them, and the colder it gets, the earlier the dark comes. "
              + "Changed your mind? Use Back to the shelter, bottom left.", bodyFont);
        }

        void Update()
        {
            AspectLock.FitUi(frame, scaler, cam);
            if (drawT < 1f && selected >= 0 && selected < scribbles.Count)
            {
                drawT = Mathf.Min(1f, drawT + Time.unscaledDeltaTime / DrawSeconds);
                scribbles[selected].fillAmount = 1f - (1f - drawT) * (1f - drawT); // quick start, soft finish
            }
        }

        // ---- hand-drawn marks, generated once so there are no extra image files ----

        static float Grain(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 1023) / 1023f;
        }

        static void Stamp(Color[] px, int w, int h, float cx, float cy, float r, float strength)
        {
            int x0 = Mathf.Max(0, (int)(cx - r - 1)), x1 = Mathf.Min(w - 1, (int)(cx + r + 1));
            int y0 = Mathf.Max(0, (int)(cy - r - 1)), y1 = Mathf.Min(h - 1, (int)(cy + r + 1));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float a = Mathf.Clamp01(r - d + 0.5f) * strength * (0.55f + 0.45f * Grain(x, y));
                    int i = y * w + x;
                    if (a > px[i].a) px[i].a = a;
                }
        }

        static Sprite FromPixels(Color[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>A thin, slightly uneven charcoal circle (white; tinted by the Image colour).</summary>
        static Sprite MakePencilRing()
        {
            const int S = 96;
            var px = new Color[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
            var rnd = new System.Random(7);
            float phase = (float)rnd.NextDouble() * 6f;
            for (int k = 0; k <= 700; k++)
            {
                float a = k / 700f * Mathf.PI * 2.08f;
                float r = 40f * (1f + 0.035f * Mathf.Sin(3f * a + phase));
                Stamp(px, S, S, S / 2f + r * Mathf.Sin(a), S / 2f + r * Mathf.Cos(a), 1.4f, 0.9f);
            }
            return FromPixels(px, S, S);
        }

        /// <summary>
        /// Red pencil circled round a name: three thin strokes going over each other, pressure that comes and
        /// goes, and graphite that only catches the paper's tooth. Drawn clockwise from the top, so a radial
        /// fill "draws" it. Generated at its on-screen size so the grain is not scaled away.
        /// </summary>
        static Sprite MakeRedScribble(int W, int H, int seed)
        {
            var px = new Color[W * H];
            var red = new Color(0.70f, 0.11f, 0.09f, 0f);
            for (int i = 0; i < px.Length; i++) px[i] = red;
            var rnd = new System.Random(seed);
            float[] turnsOf = { 2.0f, 1.15f, 0.9f }, startOf = { 0f, 0.35f, 1.1f }, ampOf = { 1f, 0.7f, 0.55f };
            for (int strand = 0; strand < 3; strand++)
            {
                var p = new float[6];
                for (int j = 0; j < 6; j++) p[j] = (float)rnd.NextDouble() * 6f;
                float turns = turnsOf[strand], start = startOf[strand], amp = ampOf[strand];
                int steps = (int)((700 + (W + H) * 5) * turns / 2f);
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    float a = (start + t * turns) * Mathf.PI * 2f;
                    float shrink = 1f - 0.05f * (start + t * turns);
                    float jit = 1f + 0.018f * Mathf.Sin(a * 7f + p[2]) + 0.012f * Mathf.Sin(a * 19f + p[3]);
                    float rx = (W / 2f - 5f) * shrink * (1f + 0.04f * Mathf.Sin(2f * a + p[0])) * jit;
                    float ry = (H / 2f - 5f) * shrink * (1f + 0.08f * Mathf.Sin(3f * a + p[1])) * jit;
                    float cx = W / 2f + 0.025f * W * Mathf.Sin(a * 0.5f + p[4]);
                    float cy = H / 2f + 0.04f * H * Mathf.Sin(a * 0.37f + p[5]);
                    float press = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(a * 1.7f + p[2]));
                    float taper = Mathf.Clamp01(t * 10f) * Mathf.Clamp01((1f - t) * 8f);
                    float r = (0.8f + 1.0f * press) * taper + 0.4f;
                    PencilDab(px, W, H, cx + rx * Mathf.Sin(a), cy + ry * Mathf.Cos(a), r, amp * press, seed);
                }
            }
            return FromPixels(px, W, H);
        }

        static void PencilDab(Color[] px, int w, int h, float cx, float cy, float r, float strength, int seed)
        {
            int x0 = Mathf.Max(0, (int)(cx - r - 1)), x1 = Mathf.Min(w - 1, (int)(cx + r + 1));
            int y0 = Mathf.Max(0, (int)(cy - r - 1)), y1 = Mathf.Min(h - 1, (int)(cy + r + 1));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float cov = Mathf.Clamp01(r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) + 0.5f);
                    if (cov <= 0f) continue;
                    // paper tooth: fine grain mixed with a 2-pixel coarse grain, so it reads at any size
                    float g = 0.5f * Grain(x + seed * 31, y) + 0.5f * Grain((x >> 1) + seed * 7, (y >> 1) + 977);
                    float v = cov * strength * Mathf.Pow(Mathf.Max(0f, (g - 0.18f) / 0.82f), 1.3f);
                    int i = y * w + x;
                    px[i].a = Mathf.Min(0.9f, 1f - (1f - px[i].a) * (1f - v * 0.8f)); // passes build up like graphite
                }
        }

        Vector2 MapPos(Vector2 n) => new Vector2(n.x * 1920f, n.y * 1080f);

        void BuildShelterAndMarkers()
        {
            // The shelter (circled in charcoal) and the routes to each place are already drawn on the map.
            Vector2 shelter = MapPos(shelterPosition);
            var homeLabel = Txt(mapRect, "ShelterLabel", titleFont, 30, PaperInk, TextAnchor.UpperCenter, "SHELTER");
            Place(homeLabel.rectTransform, Vector2.zero, shelter + new Vector2(0, -78), new Vector2(240, 40), new Vector2(0.5f, 1f));
            Halo(homeLabel.gameObject, 1.5f);

            for (int i = 0; i < locations.Count; i++)
            {
                var l = locations[i];
                bool locked = string.IsNullOrEmpty(l.sceneName);
                // Quiet marker: a small charcoal dot in a faint pencil ring. The (invisible) ring image is the click area.
                var ring = Img(mapRect, "Marker " + l.displayName, white, new Color(1f, 1f, 1f, 0f));
                Place(ring.rectTransform, Vector2.zero, MapPos(l.mapPosition), new Vector2(64, 64), new Vector2(0.5f, 0.5f));
                var circle = Img(ring.rectTransform, "PencilRing", pencilRing, new Color(0.10f, 0.09f, 0.08f, locked ? 0.35f : 0.6f));
                Place(circle.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34), new Vector2(0.5f, 0.5f));
                circle.raycastTarget = false;
                var inner = Img(ring.rectTransform, "Dot", dot, new Color(0.10f, 0.09f, 0.08f, locked ? 0.45f : 0.85f));
                Place(inner.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11), new Vector2(0.5f, 0.5f));
                inner.raycastTarget = false;
                if (locked && lockedIcon != null)
                {
                    inner.sprite = lockedIcon; inner.color = new Color(0.25f, 0.24f, 0.22f, 0.7f);
                    inner.rectTransform.sizeDelta = new Vector2(30, 30);
                }
                // Selected: circled in red pencil (hidden until chosen, then "drawn" with a radial fill).
                var scribble = Img(mapRect, "RedPencil " + l.displayName, null, Color.white);
                // (placed around the name once the label exists, below)
                scribble.type = Image.Type.Filled;
                scribble.fillMethod = Image.FillMethod.Radial360;
                scribble.fillOrigin = (int)Image.Origin360.Top;
                scribble.fillClockwise = true;
                scribble.raycastTarget = false;
                scribble.gameObject.SetActive(false);
                scribbles.Add(scribble);
                // Place names: larger and in black ink, so the map reads at a glance.
                var label = Txt(mapRect, "Label", titleFont, 38, locked ? PaperInkDim : NameInk, TextAnchor.LowerCenter, locked ? "?  " + l.displayName.ToUpperInvariant() : l.displayName.ToUpperInvariant());
                Place(label.rectTransform, Vector2.zero, MapPos(l.mapPosition) + new Vector2(0, 28), new Vector2(420, 48), new Vector2(0.5f, 0f));
                // The red pencil circles the whole name (drawn under the text so the name stays readable).
                float nameW = Mathf.Min(label.preferredWidth, 420f);
                int sw = Mathf.RoundToInt(nameW + 150f), sh = 112;
                scribble.sprite = MakeRedScribble(sw, sh, 3 + i * 17); // drawn at its real size, so the pencil grain survives
                Place(scribble.rectTransform, Vector2.zero, MapPos(l.mapPosition) + new Vector2(0, 28 + 24), new Vector2(sw, sh), new Vector2(0.5f, 0.5f));
                Halo(label.gameObject, 1.5f);
                labels.Add(label);

                int index = i;
                var b = ring.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { Click(); Select(index); });
                // Generous click area: the whole building under the marker plus its name above it.
                var hit = Img(mapRect, "HitArea " + l.displayName, white, new Color(1f, 1f, 1f, 0f));
                Place(hit.rectTransform, Vector2.zero, MapPos(l.mapPosition) + new Vector2(0, -25), new Vector2(Mathf.Max(nameW + 80f, 240f), 220f), new Vector2(0.5f, 0.5f));
                var hb = hit.gameObject.AddComponent<Button>();
                hb.transition = Selectable.Transition.None;
                hb.onClick.AddListener(() => { Click(); Select(index); });
                markers.Add(ring);
            }
        }

        void BuildPanel()
        {
            var panel = Img(frame, "Panel", white, Dark);
            Place(panel.rectTransform, new Vector2(1, 0), Vector2.zero, new Vector2(540, 1080), new Vector2(1, 0));
            var edge = panel.gameObject.AddComponent<Outline>();
            edge.effectColor = Edge; edge.effectDistance = new Vector2(3, 0);
            var p = panel.rectTransform;

            previewImg = Img(p, "Preview", white, Color.white);
            Place(previewImg.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(476, 268), new Vector2(0.5f, 1));
            previewImg.preserveAspect = true;
            var frameEdge = previewImg.gameObject.AddComponent<Outline>();
            frameEdge.effectColor = Edge; frameEdge.effectDistance = new Vector2(2, -2);

            nameText = Txt(p, "Name", titleFont, 64, Ink, TextAnchor.UpperLeft, "");
            Place(nameText.rectTransform, new Vector2(0, 1), new Vector2(32, -340), new Vector2(480, 80), new Vector2(0, 1));
            infoText = Txt(p, "Info", bodyFont, 30, Ink, TextAnchor.UpperLeft, "");
            Place(infoText.rectTransform, new Vector2(0, 1), new Vector2(34, -430), new Vector2(480, 260), new Vector2(0, 1));
            infoText.lineSpacing = 1.25f;
            noteText = Txt(p, "Note", handFont, 32, InkDim, TextAnchor.UpperLeft, "");
            Place(noteText.rectTransform, new Vector2(0, 1), new Vector2(34, -620), new Vector2(470, 260), new Vector2(0, 1));
            noteText.horizontalOverflow = HorizontalWrapMode.Wrap;

            var go = Img(p, "Go", white, new Color(0.18f, 0.16f, 0.14f, 1f));
            Place(go.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(476, 100), new Vector2(0.5f, 0));
            var o = go.gameObject.AddComponent<Outline>();
            o.effectColor = Warm * 0.8f; o.effectDistance = new Vector2(2, -2);
            goButton = go.gameObject.AddComponent<Button>();
            var colors = goButton.colors;
            colors.highlightedColor = new Color(1.6f, 1.5f, 1.35f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            goButton.colors = colors;
            goButton.onClick.AddListener(Go);
            goLabel = Txt(go.rectTransform, "Label", titleFont, 54, Ink, TextAnchor.MiddleCenter, "SET OUT");
            Stretch(goLabel.rectTransform);
        }

        void ShowLastTrip()
        {
            var r = ScavengeGame.LastResult;
            if (r == null) return;
            int n = 0; foreach (var s in r.items) n += s.count;
            string text = r.escaped
                ? $"Last trip: {r.location}, brought back {n} item{(n == 1 ? "" : "s")}."
                : $"Last trip: {r.location}, caught out after dark. Kept {n}.";
            var t = Txt(frame, "LastTrip", handFont, 32, PaperInk, TextAnchor.LowerLeft, text);
            Place(t.rectTransform, Vector2.zero, new Vector2(50, 128), new Vector2(1200, 50), Vector2.zero);
            Halo(t.gameObject, 1.5f);
        }

        void Select(int index)
        {
            selected = index;
            var l = locations[index];
            bool locked = string.IsNullOrEmpty(l.sceneName);
            for (int i = 0; i < scribbles.Count; i++)
            {
                bool on = i == index;
                scribbles[i].gameObject.SetActive(on);

                if (on)
                {
                    scribbles[i].fillAmount = 0f;
                    scribbles[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-10f, 10f));
                }
            }
            drawT = 0f;
            previewImg.sprite = l.preview != null ? l.preview : white;
            previewImg.color = l.preview != null ? (locked ? new Color(0.35f, 0.35f, 0.35f) : Color.white) : new Color(0.15f, 0.15f, 0.15f);
            nameText.text = l.displayName.ToUpperInvariant();
            if (locked)
            {
                infoText.text = "Not scouted yet.";
                noteText.text = l.note;
                goLabel.text = "LOCKED";
                goButton.interactable = false;
                return;
            }
            if (GameState.Away != null && GameState.Away.location == l.displayName)
            {
                infoText.text = "Your team is out here.\nBack on Day " + GameState.Away.returnDay + ".";
                noteText.text = l.note;
                goLabel.text = "TEAM OUT";
                goButton.interactable = false;
                return;
            }
            int secs = Mathf.RoundToInt(ScavengeGame.RaidSecondsToday(l.displayName, l.minutesOnSite * 60f));
            int cold = ScavengeGame.ColdPenaltySeconds(l.displayName, l.minutesOnSite * 60f);
            infoText.text =
                $"Distance   {l.distance}\n" +
                $"Danger     {l.danger}\n" +
                $"Loot       {l.likelyLoot}\n" +
                $"Time       {secs / 60}:{secs % 60:00} inside" +
                (cold > 0 ? $"\n               ({cold}s lost to the cold)" : "");
            noteText.text = l.note;
            goLabel.text = "SET OUT";
            goButton.interactable = true;
        }

        void Go()
        {
            if (selected < 0) return;
            var l = locations[selected];
            if (string.IsNullOrEmpty(l.sceneName)) return;
            Click();
            GameState.ScavengedToday = true;   // one trip per day (shelter side)
            GameState.TodayLocation = l.displayName;   // a dispatched team can't be sent here today
            SceneManager.LoadScene(l.sceneName);
        }

        // "Stay in tonight": back to the shelter without scavenging (only when the shelter scene is in the build).
        void BuildBackButton()
        {
            if (!Application.CanStreamedLevelBeLoaded(ShelterScene)) return;
            // Hand-written like the rest of the map, just bigger and bold; bottom left, away from the title.
            var back = Txt(frame, "BackToShelter", handFont, 46, PaperInk, TextAnchor.LowerLeft, "<  Back to the shelter");
            back.fontStyle = FontStyle.Bold;
            Place(back.rectTransform, Vector2.zero, new Vector2(50, 46), new Vector2(Mathf.Ceil(back.preferredWidth) + 8, 60), Vector2.zero);
            back.raycastTarget = true;
            Halo(back.gameObject, 1.5f);

            // grey pencil underline
            var line = Img(back.rectTransform, "Underline", white, new Color(0.35f, 0.34f, 0.32f, 0.85f));
            Place(line.rectTransform, Vector2.zero, new Vector2(0, -6), new Vector2(Mathf.Ceil(back.preferredWidth), 3), Vector2.zero);
            line.raycastTarget = false;

            var hover = back.gameObject.AddComponent<InkHover>();
            hover.text = back; hover.line = line;
            var amber = new Color(0.80f, 0.56f, 0.30f);   // the same amber as the SET OUT frame
            hover.normal = PaperInk; hover.lit = amber;
            hover.lineNormal = line.color; hover.lineLit = amber;

            var b = back.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Click(); SceneManager.LoadScene(ShelterScene); });
        }

        const string ShelterScene = "Shelter";

        void Click()
        {
            if (clickSound != null) audioSource.PlayOneShot(clickSound, 0.6f);
        }

        // ------------------------------------------------------------------ helpers

        static Sprite MakeSprite(int size, System.Func<int, int, Color> f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) px[y * size + x] = f(x, y);
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static RectTransform Rect(Transform parent, string name)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color)
        {
            var img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color;
            return img;
        }

        Text Txt(Transform parent, string name, Font font, int size, Color color, TextAnchor anchor, string text)
        {
            var t = Rect(parent, name).gameObject.AddComponent<Text>();
            t.font = font != null ? font : bodyFont;
            t.fontSize = size; t.color = color; t.alignment = anchor; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Halo(GameObject go, float d)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = PaperHalo;
            o.effectDistance = new Vector2(d, -d);
        }

        static void Shadow(GameObject go, float d)
        {
            var s = go.AddComponent<UnityEngine.UI.Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.9f);
            s.effectDistance = new Vector2(d, -d);
        }
    }

    // Ink that lights up amber under the mouse, with its underline, and grows a touch.
    public class InkHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Text text;
        public Image line;
        public Color normal, lit, lineNormal, lineLit;

        public void OnPointerEnter(PointerEventData e) { Set(true); }
        public void OnPointerExit(PointerEventData e) { Set(false); }
        void OnDisable() { Set(false); }

        void Set(bool on)
        {
            if (text != null) text.color = on ? lit : normal;
            if (line != null) line.color = on ? lineLit : lineNormal;
            transform.localScale = Vector3.one * (on ? 1.05f : 1f);
        }
    }
}
