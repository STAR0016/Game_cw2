using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CW2.Scavenge.EditorTools
{
    /// <summary>
    /// Builds the scavenging scenes from data, so a new location is: one background painting
    /// + a list of floors, ladders and containers. Menu: CW2 / Build Apartment Scavenge Scene.
    /// </summary>
    public static class ScavengeSceneBuilder
    {
        const string Art = "Assets/Art";
        const string IconRoot = Art + "/Icons";

        struct ContainerSpec
        {
            public string name, icon; public float x; public int floor;
            public string[] pool; public int min, max; public float empty;
            public ContainerSpec(string name, string icon, float x, int floor, string[] pool, int min, int max, float empty)
            { this.name = name; this.icon = icon; this.x = x; this.floor = floor; this.pool = pool; this.min = min; this.max = max; this.empty = empty; }
        }

        static ClimbLink Ladder(float x, int lower, int upper, bool painted = false) =>
            new ClimbLink { name = painted ? "Painted ladder" : "Ladder", x = x, lowerFloor = lower, upperFloor = upper, painted = painted };

        static string[] P(params string[] ids) => ids;

        [MenuItem("CW2/Build All Scavenge Scenes")]
        public static string BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return ""; }
            // The map is built last so it becomes the first scene in Build Settings.
            return BuildApartment() + "\n" + BuildStore() + "\n" + BuildClinic() + "\n" + BuildSchool() + "\n" +
                   BuildHospital() + "\n" + BuildMap();
        }

        /// <summary>
        /// Converts pixels measured on the 2560x1440 backgrounds (origin top-left) into world units.
        /// The painting is drawn at 100 px per unit, centred on the origin, then scaled by <see cref="s"/>
        /// so that one storey is roughly 3.9 units tall in every building (the player is 1.78 units).
        /// </summary>
        readonly struct Px
        {
            public readonly float s;
            public Px(float scale) { s = scale; }
            public float X(float px) => (px - 1280f) / 100f * s;
            public float Y(float py) => (720f - py) / 100f * s;
        }

        static Floor F(Px p, string name, float py, float xMinPx, float xMaxPx) =>
            new Floor { name = name, y = p.Y(py), xMin = p.X(xMinPx), xMax = p.X(xMaxPx) };

        static ContainerSpec C(Px p, string name, string icon, float px, int floor, string[] pool, int min, int max, float empty) =>
            new ContainerSpec(name, icon, p.X(px), floor, pool, min, max, empty);

        // Floor lines are where the feet go: about a third of the way back from the front edge of each slab.
        // Ladders stand in the broken holes painted in each slab.

        [MenuItem("CW2/Build Scene: Apartment Block")]
        public static string BuildApartment()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return ""; }
            Prepare(out var db);
            var p = new Px(0.9f);
            var floors = new[]
            {
                F(p, "Ground floor", 1270f, 420f, 2150f),
                F(p, "First floor",  840f,  490f, 2150f),
                F(p, "Top floor",    475f,  490f, 2200f),
            };
            var links = new[] { Ladder(p.X(1760f), 0, 1), Ladder(p.X(620f), 1, 2) };
            var containers = new[]
            {
                C(p, "Fridge",            "fridge",        776f,  0, P("milk_carton", "potato", "canned_food", "water_bottle", "sausage", "carrots"), 1, 3, 0.10f),
                C(p, "Kitchen Cupboards", "desk",          1024f, 0, P("canned_food", "canned_fish", "bread", "water_bottle", "instant_noodles", "honey_jar", "flour_sack"), 1, 3, 0.15f),
                C(p, "Dining Table",      "desk",          1536f, 0, P("bread", "chocolate_bar", "biscuits", "water_bottle"), 1, 1, 0.50f),
                C(p, "Wardrobe",          "lockers",       776f,  1, P("bandage", "chocolate_bar", "first_aid_kit", "water_bottle"), 1, 2, 0.25f),
                C(p, "Chest of Drawers",  "desk",          1048f, 1, P("pills", "pill_bottle", "chocolate_bar", "bandage"), 1, 2, 0.15f),
                C(p, "Sofa",              "cardboard_box", 1424f, 1, P("chocolate_bar", "pills"), 1, 1, 0.65f),
                C(p, "Bookshelf",         "bookshelf",     1830f, 1, P("chocolate_bar", "pills"), 1, 1, 0.55f),
                C(p, "Bed and Suitcase",  "cardboard_box", 848f,  2, P("bandage", "water_bottle", "canned_fish"), 1, 2, 0.20f),
                C(p, "Old Trunk",         "wooden_crate",  1232f, 2, P("canned_food", "canned_fish", "potato", "first_aid_kit"), 1, 3, 0.15f),
                C(p, "Stacked Boxes",     "cardboard_box", 1424f, 2, P("canned_food", "water_bottle", "bandage", "water_jug", "instant_noodles"), 1, 3, 0.20f),
            };
            return BuildScene("Apartment Block", "BG_Apartment", "Scavenge_Apartment", db, floors, links, containers,
                spawnFloor: 0, spawnX: p.X(470f), exitFloor: 0, exitX: p.X(470f), indoorMin: p.X(600f), indoorMax: p.X(2160f),
                steps: "wood", raidSeconds: 120f, bgScale: p.s);
        }

        [MenuItem("CW2/Build Scene: Corner Store")]
        public static string BuildStore()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return ""; }
            Prepare(out var db);
            var p = new Px(0.74f);
            var floors = new[]
            {
                F(p, "Shop floor", 1240f, 120f, 2380f),
                F(p, "Stockroom",  712f,  510f, 2380f),
            };
            var links = new[] { Ladder(p.X(2160f), 0, 1) };
            var containers = new[]
            {
                C(p, "Shop Counter",    "desk",          944f,  0, P("chocolate_bar", "water_bottle", "biscuits"), 1, 1, 0.55f),
                C(p, "Front Shelf",     "bookshelf",     1320f, 0, P("canned_food", "canned_fish", "instant_noodles", "biscuits"), 1, 2, 0.30f),
                C(p, "Toppled Shelf",   "bookshelf",     1600f, 0, P("canned_fish", "bread", "canned_food", "honey_jar"), 1, 2, 0.30f),
                C(p, "Torn Sacks",      "cardboard_box", 1780f, 0, P("potato", "flour_sack", "carrots"), 1, 2, 0.30f),
                C(p, "Drinks Cooler",   "fridge",        2260f, 0, P("water_bottle", "milk_carton", "water_jug"), 1, 2, 0.25f),
                C(p, "Stock Shelves",   "bookshelf",     800f,  1, P("canned_food", "canned_fish", "bread", "chocolate_bar", "instant_noodles", "biscuits", "water_bottle"), 2, 4, 0.05f),
                C(p, "Stacked Crates",  "wooden_crate",  1144f, 1, P("potato", "canned_fish", "canned_food", "flour_sack", "sausage"), 1, 3, 0.15f),
                C(p, "Prised Cabinet",  "lockers",       1384f, 1, P("pills", "bandage", "pill_bottle"), 1, 1, 0.35f),
                C(p, "Shopkeeper's Bed", "cardboard_box", 1780f, 1, P("water_bottle", "chocolate_bar", "water_jug", "biscuits"), 1, 2, 0.30f),
            };
            return BuildScene("Corner Store", "BG_Store", "Scavenge_Store", db, floors, links, containers,
                spawnFloor: 0, spawnX: p.X(200f), exitFloor: 0, exitX: p.X(230f), indoorMin: p.X(504f), indoorMax: p.X(2384f),
                steps: "wood", raidSeconds: 100f, bgScale: p.s);
        }

        [MenuItem("CW2/Build Scene: Clinic")]
        public static string BuildClinic()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return ""; }
            Prepare(out var db);
            var p = new Px(0.74f);
            var floors = new[]
            {
                F(p, "Waiting room", 1240f, 200f, 2260f),
                F(p, "Upstairs",     712f,  500f, 2200f),
            };
            var links = new[] { Ladder(p.X(2070f), 0, 1) };
            var containers = new[]
            {
                C(p, "Reception Desk",   "desk",          1264f, 0, P("bandage", "pills", "chocolate_bar"), 1, 2, 0.30f),
                C(p, "Spilled Supplies", "cardboard_box", 1696f, 0, P("canned_food", "water_bottle", "water_jug", "instant_noodles"), 1, 1, 0.40f),
                C(p, "Medicine Cabinet", "lockers",       1856f, 0, P("pill_bottle", "pills", "syringe"), 1, 3, 0.10f),
                C(p, "Instrument Trolley","toolbox",      952f,  1, P("syringe", "bandage"), 1, 2, 0.25f),
                C(p, "Doctor's Desk",    "desk",          1216f, 1, P("chocolate_bar", "water_bottle", "pills", "biscuits"), 1, 2, 0.20f),
                C(p, "Filing Cabinet",   "lockers",       1656f, 1, P("bandage"), 1, 1, 0.70f),
                C(p, "Medicine Fridge",  "fridge",        1824f, 1, P("pill_bottle", "syringe", "pills", "iv_drip"), 1, 3, 0.10f),
                C(p, "First Aid Case",   "toolbox",       1990f, 1, P("first_aid_kit"), 1, 1, 0.15f),
            };
            return BuildScene("Clinic", "BG_Clinic", "Scavenge_Clinic", db, floors, links, containers,
                spawnFloor: 0, spawnX: p.X(300f), exitFloor: 0, exitX: p.X(280f), indoorMin: p.X(500f), indoorMax: p.X(2270f),
                steps: "concrete", raidSeconds: 90f, bgScale: p.s);
        }

        [MenuItem("CW2/Build Scene: School")]
        public static string BuildSchool()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return ""; }
            Prepare(out var db);
            var p = new Px(1.1f);
            var floors = new[]
            {
                F(p, "Ground floor", 1288f, 150f, 2390f),
                F(p, "Classrooms",   960f,  520f, 2390f),
                F(p, "Library",      584f,  520f, 2390f),
            };
            var links = new[] { Ladder(p.X(2190f), 0, 1), Ladder(p.X(640f), 1, 2) };
            var containers = new[]
            {
                C(p, "Lockers",          "lockers",       816f,  0, P("chocolate_bar", "water_bottle", "biscuits"), 1, 2, 0.30f),
                C(p, "Serving Counter",  "desk",          1200f, 0, P("bread", "biscuits", "water_bottle"), 1, 1, 0.60f),
                C(p, "Kitchen Shelf",    "bookshelf",     1504f, 0, P("canned_food", "canned_fish", "flour_sack", "instant_noodles", "honey_jar"), 1, 3, 0.10f),
                C(p, "Chest Freezer",    "fridge",        1728f, 0, P("potato", "milk_carton", "sausage", "carrots"), 1, 2, 0.25f),
                C(p, "Teacher's Desk",   "desk",          770f,  1, P("chocolate_bar"), 1, 1, 0.70f),
                C(p, "Schoolbag",        "cardboard_box", 1232f, 1, P("chocolate_bar", "water_bottle", "biscuits"), 1, 1, 0.35f),
                C(p, "Supply Cabinet",   "lockers",       1776f, 1, P("bandage", "chocolate_bar"), 1, 1, 0.55f),
                C(p, "Nurse's Kit",      "toolbox",       2290f, 1, P("bandage", "pills"), 1, 2, 0.15f),
                C(p, "Bookshelves",      "bookshelf",     800f,  2, P("chocolate_bar"), 1, 1, 0.85f),
                C(p, "Survivor's Pack",  "cardboard_box", 2272f, 2, P("canned_fish", "bandage", "first_aid_kit", "water_jug", "sausage"), 1, 2, 0.10f),
            };
            return BuildScene("School", "BG_School", "Scavenge_School", db, floors, links, containers,
                spawnFloor: 0, spawnX: p.X(260f), exitFloor: 0, exitX: p.X(280f), indoorMin: p.X(520f), indoorMax: p.X(2400f),
                steps: "concrete", raidSeconds: 140f, bgScale: p.s);
        }

        [MenuItem("CW2/Build Scene: Hospital")]
        public static string BuildHospital()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return ""; }
            Prepare(out var db);
            var p = new Px(1.37f);
            var floors = new[]
            {
                F(p, "Pharmacy",    1370f, 540f, 2390f),
                F(p, "Surgery",     1085f, 510f, 2390f),
                F(p, "Ward",        802f,  510f, 2390f),
                F(p, "Supply room", 498f,  510f, 2200f),
            };
            var links = new[] { Ladder(p.X(1850f), 0, 1), Ladder(p.X(840f), 1, 2), Ladder(p.X(1860f), 2, 3) };
            var containers = new[]
            {
                C(p, "Reception Desk",    "desk",          976f,  0, P("bandage", "pills", "biscuits"), 1, 1, 0.40f),
                C(p, "Pharmacy Counter",  "desk",          1400f, 0, P("pills", "pill_bottle"), 1, 2, 0.25f),
                C(p, "Pharmacy Shelves",  "bookshelf",     1660f, 0, P("pill_bottle", "pills", "syringe"), 1, 3, 0.15f),
                C(p, "Corner Cabinet",    "lockers",       1980f, 0, P("bandage", "water_bottle", "biscuits"), 1, 1, 0.45f),
                C(p, "Glass Cabinet",     "lockers",       720f,  1, P("syringe", "pill_bottle", "bandage"), 1, 3, 0.10f),
                C(p, "Instrument Trolley","toolbox",       1408f, 1, P("syringe", "bandage"), 1, 2, 0.20f),
                C(p, "Supply Boxes",      "cardboard_box", 1640f, 1, P("bandage", "pills", "canned_food", "water_jug"), 1, 2, 0.20f),
                C(p, "Bedside Cabinet",   "desk",          992f,  2, P("pills", "chocolate_bar", "water_bottle", "biscuits", "honey_jar"), 1, 2, 0.30f),
                C(p, "Ward Locker",       "lockers",       2024f, 2, P("pills", "bandage", "canned_fish"), 1, 2, 0.30f),
                C(p, "Supply Shelves",    "bookshelf",     900f,  3, P("bandage", "pills", "pill_bottle", "syringe", "iv_drip"), 2, 4, 0.05f),
                C(p, "First Aid Kits",    "toolbox",       1392f, 3, P("first_aid_kit", "iv_drip"), 1, 2, 0.05f),
                C(p, "Medicine Cabinet",  "lockers",       1632f, 3, P("pill_bottle", "syringe"), 1, 2, 0.15f),
            };
            return BuildScene("Hospital", "BG_Hospital", "Scavenge_Hospital", db, floors, links, containers,
                spawnFloor: 0, spawnX: p.X(600f), exitFloor: 0, exitX: p.X(600f), indoorMin: p.X(670f), indoorMax: p.X(2392f),
                steps: "concrete", raidSeconds: 170f, bgScale: p.s);
        }

        [MenuItem("CW2/Build Scene: Night Map")]
        public static string BuildMap()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CW2] Stop Play mode first, then run this menu again."); return ""; }
            ConfigureImporters();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.055f, 0.065f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            AddLetterbox(camGo);

            var map = new GameObject("Night Map").AddComponent<MapUI>();
            map.mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Map/CityMap.png");
            map.shelterIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "/UI/circle/shelter_house.png");
            map.lockedIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "/UI/circle/padlock.png");
            map.titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/BebasNeue-Regular.ttf");
            map.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SpecialElite-Regular.ttf");
            map.handFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PatrickHand-Regular.ttf");
            map.clickSound = Clip("click_002");
            var mapMusic = map.gameObject.AddComponent<MusicCue>();
            mapMusic.clip = FirstClip("Assets/Audio/Music/Map");
            mapMusic.volume = 0.4f;
            // Panel previews: each building already composited over the far city (the scene backgrounds have a see-through sky).
            Sprite Bg(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/Map/Previews/{n.Replace("BG_", "Preview_")}.png");
            // Marker positions sit on each building's roof on the hand-drawn map (0..1 from the bottom-left).
            map.shelterPosition = new Vector2(0.4625f, 0.278f);
            map.locations.Add(new MapLocation { displayName = "Apartment Block", sceneName = "Scavenge_Apartment", preview = Bg("BG_Apartment"),
                mapPosition = new Vector2(0.328f, 0.396f), distance = "Near", danger = "Low", likelyLoot = "Food, some medicine", minutesOnSite = 2f,
                note = "Three floors of burnt-out flats round the corner. Kitchens, wardrobes, a trunk upstairs." });
            map.locations.Add(new MapLocation { displayName = "Corner Store", sceneName = "Scavenge_Store", preview = Bg("BG_Store"),
                mapPosition = new Vector2(0.603f, 0.323f), distance = "Near", danger = "Low", likelyLoot = "Food", minutesOnSite = 1.67f,
                note = "Picked over once already. Nobody has been up to the stockroom yet." });
            map.locations.Add(new MapLocation { displayName = "Clinic", sceneName = "Scavenge_Clinic", preview = Bg("BG_Clinic"),
                mapPosition = new Vector2(0.628f, 0.583f), distance = "Medium", danger = "Medium", likelyLoot = "Medicine", minutesOnSite = 1.5f,
                note = "Across the good bridge. The pipes burst and froze; mind the ice upstairs." });
            map.locations.Add(new MapLocation { displayName = "School", sceneName = "Scavenge_School", preview = Bg("BG_School"),
                mapPosition = new Vector2(0.231f, 0.722f), distance = "Medium", danger = "Medium", likelyLoot = "Food, a little medicine", minutesOnSite = 2.33f,
                note = "Over the broken bridge. Someone boarded up the windows and was living on the top floor." });
            map.locations.Add(new MapLocation { displayName = "Hospital", sceneName = "Scavenge_Hospital", preview = Bg("BG_Hospital"),
                mapPosition = new Vector2(0.434f, 0.917f), distance = "Far", danger = "High", likelyLoot = "Lots of medicine", minutesOnSite = 2.83f,
                note = "The far side of the city. The walk eats most of the night, but the supply room is on the top floor." });

            EnsureFolder("Assets/Scenes");
            const string path = "Assets/Scenes/Scavenge_Map.unity";
            EditorSceneManager.SaveScene(scene, path);
            AddToBuildSettings(path);
            return "Built " + path;
        }

        /// <summary>Locks the camera to 16:9 and adds a black camera behind it for the bars.</summary>
        static void AddLetterbox(GameObject mainCamera)
        {
            mainCamera.AddComponent<AspectLock>();
            var bars = new GameObject("Letterbox Bars").AddComponent<Camera>();
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = Color.black;
            bars.cullingMask = 0;
            bars.depth = -100;
            bars.orthographic = true;
        }

        static void Prepare(out ItemDatabase db)
        {
            ConfigureImporters();
            db = BuildItemDatabase();
        }

        static string BuildScene(string location, string background, string sceneName, ItemDatabase db,
            Floor[] floors, ClimbLink[] links, ContainerSpec[] containers, int spawnFloor, float spawnX, int exitFloor, float exitX,
            float indoorMin, float indoorMax, string steps, float raidSeconds, float bgOffsetX = 0f, float bgScale = 1f)
        {
            string backgroundPath = $"{Art}/Backgrounds/{background}.png";
            string scenePath = $"Assets/Scenes/{sceneName}.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.32f, 0.36f); // storm-grey, only seen if a layer ever runs short
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow2D>();
            AddLetterbox(camGo);

            // Cold, dim ambient light: only the searchable spots glow warm.
            var global = new GameObject("Global Light 2D").AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.intensity = 0.66f;
            global.color = new Color(0.74f, 0.80f, 0.92f);

            // Background painting
            var bg = new GameObject("Background").AddComponent<SpriteRenderer>();
            bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(backgroundPath);
            bg.sortingOrder = -100;
            bg.transform.position = new Vector3(bgOffsetX, 0f, 0f);
            bg.transform.localScale = Vector3.one * bgScale;
            // (the sky in each painting is transparent, so the far city and the blizzard show through)

            // Walkable layout
            var level = new GameObject("Level").AddComponent<ScavengeLevel>();
            level.locationName = location;
            level.floors.AddRange(floors);
            level.links.AddRange(links);
            level.spawnFloor = spawnFloor; level.spawnX = spawnX;
            level.exitFloor = exitFloor; level.exitX = exitX;
            level.indoorXMin = indoorMin; level.indoorXMax = indoorMax;
            if (bg.sprite != null)
            {
                var b = bg.bounds;
                level.cameraBounds = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            }

            // Player: the Mixamo character (3D, lit by the 2D lights), or the greybox silhouette if it is missing.
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(spawnX, floors[spawnFloor].y, 0f);
            var player = playerGo.AddComponent<ScavengePlayer>();
            player.level = level;
            var charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterSetup.PrefabPath);
            if (charPrefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab);
                model.name = "Body";
                model.transform.SetParent(playerGo.transform, false);
                model.transform.localRotation = Quaternion.Euler(0f, 105f, 0f);
                CharacterSetup.Pose(model, CharacterSetup.LoadClip(CharacterSetup.IdleFile), 1f); // saved in the idle pose
                player.body = model.transform;
                player.animateBody = false;
                player.walkSpeed = 3.0f;
                player.climbSpeed = 2.2f;
                var ca = playerGo.AddComponent<CharacterAnimator>();
                ca.player = player;
                ca.animator = model.GetComponent<Animator>();
                ca.model = model.transform;
            }
            else
            {
                var body = new GameObject("Body").AddComponent<SpriteRenderer>();
                body.transform.SetParent(playerGo.transform, false);
                body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Greybox/player_silhouette.png");
                body.color = new Color(0.05f, 0.05f, 0.06f);
                body.sortingOrder = 5;
                player.body = body.transform;
            }
            var lantern = new GameObject("Lantern").AddComponent<Light2D>();
            lantern.transform.SetParent(playerGo.transform, false);
            lantern.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            lantern.lightType = Light2D.LightType.Point;
            lantern.color = new Color(0.85f, 0.88f, 1f);
            lantern.intensity = 0.55f;
            lantern.pointLightInnerRadius = 0.3f;
            lantern.pointLightOuterRadius = 2.6f;

            follow.target = playerGo.transform;
            follow.level = level;

            // Searchable containers
            var brushX = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Greybox/brush_x.png");
            var containerRoot = new GameObject("Containers").transform;
            foreach (var spec in containers)
            {
                var go = new GameObject($"Container - {spec.name}");
                go.transform.SetParent(containerRoot, false);
                go.transform.position = new Vector3(spec.x, floors[spec.floor].y, 0f);
                var c = go.AddComponent<LootContainer>();
                c.displayName = spec.name;
                c.icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconRoot}/Containers/circle/{spec.icon}.png");
                c.floor = spec.floor;
                c.lootPool = spec.pool;
                c.minItems = spec.min; c.maxItems = spec.max; c.emptyChance = spec.empty;

                var glowGo = new GameObject("Glow");
                glowGo.transform.SetParent(go.transform, false);
                glowGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                var l = glowGo.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.blendStyleIndex = 1; // additive: reads as a warm glow even on very dark paint
                l.color = new Color(1f, 0.62f, 0.32f);
                l.intensity = 0.55f;
                l.pointLightInnerRadius = 0.05f;
                l.pointLightOuterRadius = 1.25f;
                l.falloffIntensity = 0.75f;
                c.glow = glowGo.AddComponent<LightFlicker>();

                var mark = new GameObject("SearchedMark").AddComponent<SpriteRenderer>();
                mark.transform.SetParent(go.transform, false);
                mark.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                mark.transform.localScale = Vector3.one * 0.8f;
                mark.sprite = brushX;
                mark.color = new Color(0.85f, 0.82f, 0.75f, 0.55f);
                mark.sortingOrder = -50;
                mark.enabled = false;
                c.searchedMark = mark;
            }

            // Ladders (none are painted into the new backgrounds, so every link gets a ladder sprite)
            var ladderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Greybox/ladder_tile.png");
            var ladderRoot = new GameObject("Ladders").transform;
            foreach (var l in links)
            {
                if (l.painted) continue;
                float y0 = floors[l.lowerFloor].y - 0.05f, y1 = floors[l.upperFloor].y + 0.6f;
                var sr = new GameObject($"Ladder x={l.x:0.0}").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(ladderRoot, false);
                sr.transform.position = new Vector3(l.x, y0, 0f);
                sr.sprite = ladderSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(0.8f, y1 - y0);
                sr.sortingOrder = -60;
                sr.color = new Color(0.68f, 0.66f, 0.62f); // sit back into the painting
            }

            // Exit: a cold light and the door icon where the player came in
            var exit = new GameObject("Exit");
            exit.transform.position = new Vector3(exitX, floors[exitFloor].y, 0f);
            var exitIcon = new GameObject("Icon").AddComponent<SpriteRenderer>();
            exitIcon.transform.SetParent(exit.transform, false);
            exitIcon.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            exitIcon.transform.localScale = Vector3.one * 0.32f;
            exitIcon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "/UI/circle/exit_door.png");
            exitIcon.color = new Color(1f, 1f, 1f, 0.8f);
            exitIcon.sortingOrder = -40;
            var exitLight = new GameObject("Light").AddComponent<Light2D>();
            exitLight.transform.SetParent(exit.transform, false);
            exitLight.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            exitLight.lightType = Light2D.LightType.Point;
            exitLight.color = new Color(0.7f, 0.82f, 1f);
            exitLight.intensity = 0.7f;
            exitLight.pointLightOuterRadius = 2.2f;

            // Game logic + UI
            var gameGo = new GameObject("Scavenge Game");
            var ui = gameGo.AddComponent<ScavengeUI>();
            ui.titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/BebasNeue-Regular.ttf");
            ui.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SpecialElite-Regular.ttf");
            ui.handFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PatrickHand-Regular.ttf");
            ui.hourglassIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "/UI/circle/time_hourglass.png");
            ui.backpackIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "/UI/circle/backpack.png");
            ui.exitIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "/UI/circle/exit_door.png");
            ui.brushX = brushX;
            var audio = gameGo.AddComponent<ScavengeAudio>();
            audio.player = player; audio.level = level;
            // Downloaded sounds go in Assets/Audio/Steps/<Folder>; until they exist the Kenney clips stand in.
            audio.indoorSteps = FolderClips($"Assets/Audio/Steps/{(steps == "wood" ? "Wood" : "Concrete")}", Clips($"footstep_{steps}_00", 5));
            audio.outdoorSteps = FolderClips("Assets/Audio/Steps/Snow", Clips("footstep_snow_00", 5));
            audio.ladderSteps = FolderClips("Assets/Audio/Steps/Ladder", Clips("impactWood_light_00", 5));
            audio.ladderGrips = FolderClips("Assets/Audio/Steps/LadderGrip", new[] { Clip("cloth1"), Clip("cloth2"), Clip("cloth3"), Clip("cloth4") });
            // Same track as the map, so it carries straight on into the location.
            audio.music = FirstClip("Assets/Audio/Music/Map");
            if (audio.music == null) Debug.LogWarning("[CW2] No music found in Assets/Audio/Music/Map.");
            audio.rummage = new[] { Clip("cloth1"), Clip("cloth2"), Clip("cloth3"), Clip("cloth4"), Clip("bookFlip1"), Clip("bookFlip2"), Clip("handleSmallLeather") };
            audio.openContainer = new[] { Clip("creak1"), Clip("creak3"), Clip("metalLatch") };
            audio.emptyContainer = Clip("creak2");
            audio.moveItem = new[] { Clip("beltHandle1"), Clip("beltHandle2"), Clip("handleSmallLeather2"), Clip("dropLeather") };
            audio.moveMedicine = new[] { Clip("handleCoins2") };
            audio.backpackFull = Clip("error_004");
            audio.uiClick = Clip("click_002");
            audio.tick = Clip("tick_001");
            audio.lastMinuteBell = Clip("impactBell_heavy_004");
            audio.exitDoor = Clip("doorOpen_1");
            audio.caughtBell = Clip("impactBell_heavy_000");
            audio.windLoop = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/Wind_Loop.ogg");

            var game = gameGo.AddComponent<ScavengeGame>();
            game.level = level; game.player = player; game.ui = ui; game.database = db; game.sfx = audio;
            game.raidSeconds = raidSeconds;

            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            // Weather + film look
            BuildBlizzard(cam, bg, floors[0].y);

            var vol = new GameObject("Post Processing").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = BuildVolumeProfile();

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
            AddToBuildSettings(scenePath);
            return $"Built {scenePath}: {containers.Length} containers, {floors.Length} floors, {links.Length} links";
        }

        /// <summary>
        /// Far ruined city (parallax), blowing snow haze and three layers of snow, all driven by one wind
        /// with gusts. Draw order, back to front: far city -120, haze -115, back snow -110,
        /// building -100, player and props, front snow 50, ground drift 55, big near flakes 60.
        /// </summary>
        static void BuildBlizzard(Camera cam, SpriteRenderer bg, float groundY)
        {
            var root = new GameObject("Blizzard");
            root.AddComponent<WindGusts>();
            var b = bg.bounds;

            var farSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Backgrounds/BG_FarView.png");
            if (farSprite != null)
            {
                var far = new GameObject("Far City").AddComponent<SpriteRenderer>();
                far.transform.SetParent(root.transform, false);
                far.sprite = farSprite;
                far.sortingOrder = -120;
                far.color = new Color(0.80f, 0.82f, 0.88f);
                Vector2 fs = farSprite.bounds.size;
                float scale = Mathf.Max(b.size.x * 1.35f / fs.x, b.size.y * 1.3f / fs.y);
                far.transform.localScale = Vector3.one * scale;
                float h = fs.y * scale;
                // put the painted horizon (about 73% down the image) a little above the building's ground floor
                float y = groundY + 1.2f + 0.23f * h;
                y = Mathf.Clamp(y, b.max.y - h * 0.5f + 0.5f, b.min.y + h * 0.5f - 0.5f);
                far.transform.position = new Vector3(b.center.x, y, 0f);
                var px = far.gameObject.AddComponent<ParallaxLayer>();
                px.cameraTransform = cam.transform;
                px.factor = 0.8f;
            }

            var particleMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");

            BlizzardFog Fog(string name, float y, float height, float alpha, float speed, float parallax, int order, int seed)
            {
                var f = new GameObject(name).AddComponent<BlizzardFog>();
                f.transform.SetParent(root.transform, false);
                f.followCamera = cam; f.worldY = y; f.height = height; f.alpha = alpha; f.speed = speed;
                f.parallax = parallax; f.sortingOrder = order; f.seed = seed;
                return f;
            }
            SnowFX Snow(string name, int order, float rate, Vector2 size, Vector2 opacity, Vector2 fall, float wind)
            {
                var s = new GameObject(name).AddComponent<SnowFX>();
                s.transform.SetParent(root.transform, false);
                s.followCamera = cam; s.particleMaterial = particleMat; s.sortingOrder = order;
                s.rate = rate; s.size = size; s.opacity = opacity; s.fall = fall; s.wind = wind;
                return s;
            }

            // behind the building
            Fog("Haze - horizon", groundY + 1.6f, 5.5f, 0.55f, 0.9f, 0.8f, -116, 1);
            Fog("Haze - high", groundY + 6.5f, 9f, 0.28f, 0.6f, 0.85f, -115, 2);
            Snow("Snow - back", -110, 160f, new Vector2(0.018f, 0.045f), new Vector2(0.25f, 0.6f), new Vector2(0.5f, 1.0f), -1.8f);
            // in front of the building
            Snow("Snow - front", 50, 85f, new Vector2(0.03f, 0.075f), new Vector2(0.35f, 0.8f), new Vector2(0.6f, 1.2f), -2.2f);
            Fog("Drift - ground", groundY + 0.35f, 1.8f, 0.16f, 2.4f, 0f, 55, 3);
            Snow("Snow - near flakes", 60, 14f, new Vector2(0.10f, 0.20f), new Vector2(0.10f, 0.28f), new Vector2(1.4f, 2.4f), -3.6f);
        }

        // ------------------------------------------------------------------ assets

        static void ConfigureImporters()
        {
            foreach (var p in Directory.GetFiles(Art + "/Backgrounds", "*.png"))
                SpriteImport(p.Replace('\\', '/'), 100f, 4096, null, TextureImporterCompression.CompressedHQ);
            foreach (var p in Directory.GetFiles(IconRoot, "*.png", SearchOption.AllDirectories))
                SpriteImport(p.Replace('\\', '/'), 100f, 256, null, TextureImporterCompression.Uncompressed);
            SpriteImport(Art + "/Greybox/player_silhouette.png", 180f, 512, new Vector2(0.5f, 0f), TextureImporterCompression.Uncompressed);
            SpriteImport(Art + "/Greybox/brush_x.png", 256f, 256, null, TextureImporterCompression.Uncompressed);
            SpriteImport(Art + "/Map/CityMap.png", 100f, 2048, null, TextureImporterCompression.CompressedHQ);
            if (Directory.Exists(Art + "/Map/Previews"))
                foreach (var p in Directory.GetFiles(Art + "/Map/Previews", "*.png"))
                    SpriteImport(p.Replace('\\', '/'), 100f, 2048, null, TextureImporterCompression.CompressedHQ);
            SpriteImport(Art + "/Greybox/ladder_tile.png", 120f, 256, new Vector2(0.5f, 0f), TextureImporterCompression.Uncompressed, TextureWrapMode.Repeat);
            SpriteImport(Art + "/Greybox/white.png", 8f, 32, null, TextureImporterCompression.Uncompressed);
        }

        static void SpriteImport(string path, float ppu, int maxSize, Vector2? pivot, TextureImporterCompression compression,
            TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogWarning($"[CW2] Missing texture: {path}"); return; }
            if (ti.textureType == TextureImporterType.Sprite && Mathf.Approximately(ti.spritePixelsPerUnit, ppu) &&
                ti.maxTextureSize == maxSize && ti.wrapMode == wrap && ti.textureCompression == compression) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = maxSize;
            ti.textureCompression = compression;
            ti.wrapMode = wrap;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            if (pivot.HasValue) { s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot.Value; }
            else s.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }

        static ItemDatabase BuildItemDatabase()
        {
            const string path = "Assets/Data/ItemDatabase.asset";
            EnsureFolder("Assets/Data");
            var db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(path);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(db, path);
            }
            db.items.Clear();
            //            id               name                category               value  w  h  stack
            Add(db, "canned_food",   "Canned Food",      ItemCategory.Food,     30, 1, 1, 3);
            Add(db, "canned_fish",   "Canned Fish",      ItemCategory.Food,     25, 1, 1, 3);
            Add(db, "bread",         "Stale Bread",      ItemCategory.Food,     20, 1, 1, 2);
            Add(db, "water_bottle",  "Bottled Water",    ItemCategory.Food,     10, 1, 1, 2);
            Add(db, "potato",        "Potatoes",         ItemCategory.Food,     15, 1, 1, 4);
            Add(db, "chocolate_bar", "Chocolate Bar",    ItemCategory.Food,     10, 1, 1, 4);
            Add(db, "milk_carton",   "Long-life Milk",   ItemCategory.Food,     15, 1, 1, 2);
            Add(db, "water_jug",     "Water Jug",        ItemCategory.Food,     25, 1, 1, 1);
            Add(db, "biscuits",      "Biscuits",         ItemCategory.Food,     12, 1, 1, 4);
            Add(db, "instant_noodles","Instant Noodles", ItemCategory.Food,     20, 1, 1, 3);
            Add(db, "honey_jar",     "Jar of Honey",     ItemCategory.Food,     25, 1, 1, 2);
            Add(db, "flour_sack",    "Sack of Flour",    ItemCategory.Food,     45, 2, 1, 1);
            Add(db, "sausage",       "Dried Sausage",    ItemCategory.Food,     30, 1, 1, 2);
            Add(db, "carrots",       "Frozen Carrots",   ItemCategory.Food,     12, 1, 1, 3);
            Add(db, "pills",         "Painkillers",      ItemCategory.Medicine, 15, 1, 1, 5);
            Add(db, "pill_bottle",   "Antibiotics",      ItemCategory.Medicine, 30, 1, 1, 2);
            Add(db, "bandage",       "Bandage",          ItemCategory.Medicine, 20, 1, 1, 3);
            Add(db, "first_aid_kit", "First Aid Kit",    ItemCategory.Medicine, 50, 2, 1, 1);
            Add(db, "syringe",       "Morphine Syringe", ItemCategory.Medicine, 40, 1, 1, 2);
            Add(db, "iv_drip",       "IV Drip",          ItemCategory.Medicine, 50, 1, 2, 1);   // big medicine, like the first aid kit
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        static void Add(ItemDatabase db, string id, string name, ItemCategory cat, int value, int w, int h, int stack)
        {
            string folder = cat == ItemCategory.Food ? "Food" : "Medicine";
            db.items.Add(new ItemDef
            {
                id = id, displayName = name, category = cat, value = value, width = w, height = h, maxStack = stack,
                icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconRoot}/{folder}/circle/{id}.png")
            });
        }

        static VolumeProfile BuildVolumeProfile()
        {
            const string path = "Assets/Settings/ScavengeVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            var vignette = Get<Vignette>(profile);
            vignette.intensity.Override(0.44f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Color.black);
            var grain = Get<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.4f);
            grain.response.Override(0.8f);
            var colour = Get<ColorAdjustments>(profile);
            colour.saturation.Override(-12f);
            colour.contrast.Override(12f);
            colour.colorFilter.Override(new Color(0.93f, 0.96f, 1f));
            var bloom = Get<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var existing)) return existing;
            var c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        static double lastAudioRefresh = -100.0;

        /// <summary>Every clip in a folder (sorted by name), or the fallback when the folder is empty or missing.</summary>
        static AudioClip[] FolderClips(string folder, AudioClip[] fallback)
        {
            // Pick up files that were added or renamed outside Unity since the last import (once per build).
            if (EditorApplication.timeSinceStartup - lastAudioRefresh > 10.0)
            {
                AssetDatabase.Refresh();
                lastAudioRefresh = EditorApplication.timeSinceStartup;
            }
            if (!AssetDatabase.IsValidFolder(folder)) return fallback;
            var paths = new System.Collections.Generic.List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder })) paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            if (paths.Count == 0) return fallback;
            paths.Sort(System.StringComparer.OrdinalIgnoreCase);
            var list = new AudioClip[paths.Count];
            int n = 0;
            foreach (var path in paths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) list[n++] = clip;
                else Debug.LogWarning($"[CW2] Could not load audio clip {path}");
            }
            if (n == 0) return fallback;
            System.Array.Resize(ref list, n);
            return list;
        }

        static AudioClip FirstClip(string folder)
        {
            var clips = FolderClips(folder, null);
            return clips != null && clips.Length > 0 ? clips[0] : null;
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{name}.ogg");

        static AudioClip[] Clips(string prefix, int count)
        {
            var list = new AudioClip[count];
            for (int i = 0; i < count; i++) list[i] = Clip(prefix + i);
            return list;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddToBuildSettings(string scenePath)
        {
            // Keep the existing order (the Shelter must stay first: the game starts there); only append new scenes.
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == scenePath)) return;
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
