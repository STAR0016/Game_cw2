#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor helper: Bunker > Create UI Skeleton
// Builds a starter hierarchy of REAL scene objects (canvas, group sprites, card, panels) and wires every
// reference on BunkerUI for you. After that, restyle / move / replace anything you like in the editor.
// Put this file in a folder called "Editor" (e.g. Assets/Scripts/Bunker/Editor/).
public static class BunkerUISkeleton
{
    [MenuItem("Bunker/Create UI Skeleton")]
    public static void Create()
    {
        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro needed",
                "Import the TMP essentials first (Window > TextMeshPro > Import TMP Essential Resources), then run this menu item again.",
                "OK");
            return;
        }

        var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");   // round placeholder, not a box

        // ---------- canvas ----------
        var canvasGO = new GameObject("BunkerCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Bunker UI");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGO.transform;

        // ---------- game object with the logic ----------
        var game = new GameObject("BunkerGame");
        Undo.RegisterCreatedObjectUndo(game, "Create Bunker UI");
        game.AddComponent<BunkerManager>();            // also adds BunkerUI (RequireComponent)
        var ui = game.GetComponent<BunkerUI>();

        // ---------- background (replace the sprite with your shelter art) ----------
        var bg = Img("Background", root, 0, 0, 1, 1, new Color(.10f, .11f, .14f));
        bg.raycastTarget = false;

        // ---------- HUD ----------
        ui.dayText = Txt("DayText", root, .02f, .92f, .35f, .99f, "Day 1 / 10", 44, TextAlignmentOptions.Left, Color.white);
        var res = new Color(.9f, .85f, .6f);
        ui.foodText = Txt("FoodText", root, .62f, .93f, .75f, .99f, "Food", 32, TextAlignmentOptions.Right, res);
        ui.waterText = Txt("WaterText", root, .75f, .93f, .87f, .99f, "Water", 32, TextAlignmentOptions.Right, res);
        ui.medicineText = Txt("MedicineText", root, .87f, .93f, .99f, .99f, "Medicine", 32, TextAlignmentOptions.Right, res);
        ui.reportText = Txt("ReportText", root, .25f, .82f, .75f, .92f, "", 28, TextAlignmentOptions.Top, new Color(.8f, .8f, .85f));

        // ---------- groups: a sprite you click, plus name, count and ration buttons ----------
        ui.groups = new GroupView[2];
        ui.groups[0] = MakeGroup(root, 0, "Family", .08f, .38f, new Color(.35f, .50f, .65f), knob);
        ui.groups[1] = MakeGroup(root, 1, "Outsiders", .62f, .92f, new Color(.45f, .60f, .45f), knob);

        // ---------- bottom buttons ----------
        ui.scavengeButton = Btn("ScavengeButton", root, .03f, .03f, .17f, .09f, "[Demo] Scavenge", new Color(.35f, .35f, .45f), 26);
        ui.endDayButton = Btn("EndDayButton", root, .80f, .03f, .97f, .12f, "End Day", new Color(.70f, .45f, .15f), 40);

        // ---------- panels (created inactive: tick them on in the Hierarchy to edit them) ----------
        ui.card = MakeCard(root);
        ui.eventPanel = MakeEventPanel(root);
        ui.endingPanel = MakeEndingPanel(root);

        var dbg = R("DebugPanel", root, 0, .15f, .30f, .90f).gameObject;
        ui.debugText = Txt("DebugText", dbg.transform, 0, 0, 1, 1, "", 22, TextAlignmentOptions.TopLeft, new Color(.5f, 1f, .5f));
        ui.debugPanel = dbg;
        dbg.SetActive(false);

        ui.card.gameObject.SetActive(false);
        ui.eventPanel.gameObject.SetActive(false);
        ui.endingPanel.gameObject.SetActive(false);

        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGO;
        Debug.Log("Bunker UI skeleton created. Restyle it freely; delete any old BunkerGame object from earlier versions.");
    }

    // ====================== builders ======================

    static GroupView MakeGroup(Transform canvas, int index, string name, float x0, float x1, Color tint, Sprite knob)
    {
        // container so the whole group can be moved together
        var container = R(name + "Group", canvas, 0, 0, 1, 1);

        var sprite = Img(name + "Sprite", container, x0, .22f, x1, .82f, tint);
        sprite.sprite = knob;
        var gv = sprite.gameObject.AddComponent<GroupView>();
        gv.groupIndex = index;
        gv.portrait = sprite;
        gv.stateSprites = new Sprite[3];

        var hl = Img("HoverHighlight", sprite.transform, 0, 0, 1, 1, new Color(1, 1, 1, .18f));
        hl.sprite = knob;
        hl.raycastTarget = false;
        hl.gameObject.SetActive(false);
        gv.hoverHighlight = hl.gameObject;

        var bang = Txt("WarningIcon", sprite.transform, .78f, .80f, 1.02f, 1.05f, "!", 90, TextAlignmentOptions.Center, new Color(.9f, .2f, .2f));
        bang.fontStyle = FontStyles.Bold;
        bang.gameObject.SetActive(false);
        gv.warningIcon = bang.gameObject;

        gv.nameText = Txt("NameText", container, x0, .15f, x1, .21f, name, 44, TextAlignmentOptions.Center, Color.white);
        gv.countText = Txt("CountText", container, x0, .10f, x1, .15f, "", 30, TextAlignmentOptions.Center, new Color(.75f, .75f, .8f));

        // ration buttons: None / Half / Full
        string[] labels = { "None", "Half", "Full" };
        float w = (x1 - x0 - 0.03f) / 3f;
        gv.rationButtons = new Button[3];
        gv.rationSelectedMarkers = new GameObject[3];
        for (int k = 0; k < 3; k++)
        {
            float bx = x0 + k * (w + 0.015f);
            var b = Btn("Ration" + labels[k], container, bx, .03f, bx + w, .09f, labels[k], new Color(.30f, .30f, .35f), 28);
            var marker = Img("SelectedMarker", b.transform, 0, 0, 1, 1, new Color(.85f, .65f, .2f, .7f));
            marker.raycastTarget = false;
            marker.transform.SetAsFirstSibling();   // draw under the label
            gv.rationButtons[k] = b;
            gv.rationSelectedMarkers[k] = marker.gameObject;
        }
        return gv;
    }

    static GroupCardView MakeCard(Transform canvas)
    {
        var panel = Img("GroupCard", canvas, .22f, .15f, .78f, .85f, new Color(.07f, .07f, .09f, .96f));
        var cv = panel.gameObject.AddComponent<GroupCardView>();
        var t = panel.transform;

        var portrait = Img("Portrait", t, .03f, .10f, .33f, .90f, new Color(.5f, .5f, .6f));
        portrait.raycastTarget = false;
        cv.portrait = portrait;

        cv.titleText = Txt("Title", t, .36f, .82f, .97f, .95f, "Family", 48, TextAlignmentOptions.Left, Color.white);

        Txt("FullnessLabel", t, .36f, .70f, .52f, .79f, "Fullness", 30, TextAlignmentOptions.Left, Color.white);
        var fb = Img("FullnessBar", t, .52f, .72f, .97f, .78f, new Color(.2f, .2f, .22f));
        fb.raycastTarget = false;
        var ff = Img("Fill", fb.transform, 0, 0, .8f, 1, cv.fullnessColor);
        ff.raycastTarget = false;
        cv.fullnessFill = ff.rectTransform;

        Txt("SatisfactionLabel", t, .36f, .58f, .52f, .67f, "Satisfaction", 30, TextAlignmentOptions.Left, Color.white);
        var sb = Img("SatisfactionBar", t, .52f, .60f, .97f, .66f, new Color(.2f, .2f, .22f));
        sb.raycastTarget = false;
        var sf = Img("Fill", sb.transform, 0, 0, .5f, 1, cv.satisfactionColor);
        sf.raycastTarget = false;
        cv.satisfactionFill = sf.rectTransform;

        cv.descriptionText = Txt("Description", t, .36f, .26f, .97f, .54f, "\"A line of description appears here.\"", 32, TextAlignmentOptions.TopLeft, new Color(.9f, .9f, .85f));
        cv.descriptionText.fontStyle = FontStyles.Italic;
        cv.sickText = Txt("SickText", t, .36f, .17f, .97f, .25f, "", 28, TextAlignmentOptions.Left, new Color(.9f, .6f, .6f));
        cv.treatButton = Btn("TreatButton", t, .36f, .04f, .68f, .15f, "Treat the sick", new Color(.25f, .45f, .35f), 26);
        cv.closeButton = Btn("CloseButton", t, .74f, .04f, .97f, .15f, "Close", new Color(.4f, .3f, .3f), 30);
        return cv;
    }

    static EventPanelView MakeEventPanel(Transform canvas)
    {
        var dim = Img("EventPanel", canvas, 0, 0, 1, 1, new Color(0, 0, 0, .75f));
        var ev = dim.gameObject.AddComponent<EventPanelView>();
        var box = Img("EventBox", dim.transform, .20f, .20f, .80f, .80f, new Color(.09f, .09f, .12f));
        ev.bodyText = Txt("BodyText", box.transform, .05f, .42f, .95f, .94f, "Event text", 34, TextAlignmentOptions.TopLeft, Color.white);
        float[,] ys = { { .28f, .38f }, { .15f, .25f }, { .02f, .12f } };
        ev.optionButtons = new Button[3];
        for (int i = 0; i < 3; i++)
            ev.optionButtons[i] = Btn("Option" + (i + 1), box.transform, .06f, ys[i, 0], .94f, ys[i, 1], "Option " + (i + 1), new Color(.30f, .35f, .50f), 30);
        return ev;
    }

    static EndingPanelView MakeEndingPanel(Transform canvas)
    {
        var dim = Img("EndingPanel", canvas, 0, 0, 1, 1, new Color(0, 0, 0, .92f));
        var ep = dim.gameObject.AddComponent<EndingPanelView>();
        ep.titleText = Txt("EndingTitle", dim.transform, .10f, .80f, .90f, .94f, "Ending", 60, TextAlignmentOptions.Center, Color.white);
        ep.bodyText = Txt("EndingBody", dim.transform, .15f, .22f, .85f, .78f, "", 32, TextAlignmentOptions.TopLeft, new Color(.9f, .9f, .85f));
        ep.restartButton = Btn("RestartButton", dim.transform, .38f, .06f, .62f, .16f, "Play Again", new Color(.35f, .45f, .35f), 36);
        return ep;
    }

    // ====================== tiny helpers ======================

    static RectTransform R(string name, Transform parent, float x0, float y0, float x1, float y1)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image Img(string name, Transform parent, float x0, float y0, float x1, float y1, Color c)
    {
        var im = R(name, parent, x0, y0, x1, y1).gameObject.AddComponent<Image>();
        im.color = c;
        return im;
    }

    static TextMeshProUGUI Txt(string name, Transform parent, float x0, float y0, float x1, float y1, string s, float size, TextAlignmentOptions a, Color c)
    {
        var t = R(name, parent, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = s;
        t.fontSize = size;
        t.alignment = a;
        t.color = c;
        t.raycastTarget = false;
        return t;
    }

    static Button Btn(string name, Transform parent, float x0, float y0, float x1, float y1, string label, Color c, float size)
    {
        var im = Img(name, parent, x0, y0, x1, y1, c);
        var b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        var cb = b.colors;
        cb.normalColor = new Color(.85f, .85f, .85f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(.65f, .65f, .65f);
        cb.disabledColor = new Color(.4f, .4f, .4f, .6f);
        b.colors = cb;
        Txt("Label", im.transform, 0, 0, 1, 1, label, size, TextAlignmentOptions.Center, Color.white);
        return b;
    }
}
#endif
