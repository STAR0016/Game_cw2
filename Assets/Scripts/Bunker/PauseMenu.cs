using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Esc in the shelter or on the map: a small menu in the game's own look (dark panel, typewriter, amber on hover).
// Resume / Restart (asks first) / Main menu (the run is saved, and the main menu offers Continue).
// Not inside a scavenging site, and not while a night, an event, an ending or a tip is on screen.
public class PauseMenu : MonoBehaviour
{
    static PauseMenu instance;
    static Font font;                 // the typewriter face, handed over by the shelter when it first loads

    GameObject root, mainRow, confirmRow;
    public static bool IsOpen { get { return instance != null && instance.root != null && instance.root.activeSelf; } }

    public static void SetFont(Font f) { if (f != null) font = f; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PauseMenu>();
    }

    void Update()
    {
        if (!EscPressed()) return;
        if (IsOpen)
        {
            if (confirmRow != null && confirmRow.activeSelf) ShowConfirm(false);
            else Close();
            return;
        }
        if (CanOpen()) Open();
    }

    static bool CanOpen()
    {
        if (font == null) return false;
        if (TitleScreen.IsOpen || OpeningPlayer.Playing || Tips.IsOpen) return false;
        string scene = SceneManager.GetActiveScene().name;
        if (scene == GameConfig.MapScene) return GameState.Started;
        if (scene == GameConfig.ShelterScene)
            return BunkerManager.Instance != null && BunkerManager.Instance.CanPause;
        return false;   // inside a scavenging site Esc belongs to the backpack, the loot window and notes
    }

    void Open()
    {
        if (root == null) Build();
        ShowConfirm(false);
        root.SetActive(true);
        Time.timeScale = 0f;
    }

    void Close()
    {
        if (root != null) root.SetActive(false);
        Time.timeScale = 1f;
    }

    void ShowConfirm(bool on)
    {
        if (mainRow != null) mainRow.SetActive(!on);
        if (confirmRow != null) confirmRow.SetActive(on);
    }

    // ------------------------------------------------------------------ actions

    void MainMenu()
    {
        Close();
        SaveGame.Save();
        if (SceneManager.GetActiveScene().name == GameConfig.ShelterScene && BunkerManager.Instance != null)
            BunkerManager.Instance.ReturnToMenu();
        else
        {
            BunkerManager.MenuOnLoad = true;
            SceneManager.LoadScene(GameConfig.ShelterScene);
        }
    }

    void Restart()
    {
        Close();
        SaveGame.Delete();
        Tips.ResetAll();
        if (SceneManager.GetActiveScene().name == GameConfig.ShelterScene && BunkerManager.Instance != null)
            BunkerManager.Instance.RestartFromOpening();
        else
        {
            BunkerManager.RestartOnLoad = true;
            SceneManager.LoadScene(GameConfig.ShelterScene);
        }
    }

    // ------------------------------------------------------------------ look

    void Build()
    {
        var canvas = MenuUI.MakeCanvas(transform, 850);
        root = canvas.gameObject;

        var dim = Skin.Img("Dim", canvas, null);
        Skin.Stretch(dim.rectTransform);
        dim.color = new Color(0.01f, 0.008f, 0.006f, 0.72f);
        dim.raycastTarget = true;   // the game underneath can't be clicked while paused

        var glow = Skin.Img("Glow", canvas, Skin.SoftCircle);
        Skin.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1300, 900));
        glow.color = new Color(0.02f, 0.015f, 0.01f, 0.85f);
        glow.raycastTarget = false;

        var box = Skin.Box("Panel", canvas);
        Skin.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(640, 520));

        var label = Skin.Label("Small", canvas, font, 22, ShelterSkin.Dim, TextAnchor.MiddleCenter);
        Skin.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 196), new Vector2(600, 30));
        label.text = "the storm can wait";
        var title = Skin.Label("Title", canvas, font, 56, ShelterSkin.Amber, TextAnchor.MiddleCenter);
        Skin.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(600, 70));
        title.text = "Paused";
        var line = Skin.Img("Rule", canvas, null);
        line.color = new Color(ShelterSkin.Amber.r, ShelterSkin.Amber.g, ShelterSkin.Amber.b, 0.45f);
        line.raycastTarget = false;
        Skin.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 92), new Vector2(380, 2));

        // Resume / Restart / Main menu
        mainRow = Skin.Rect("Main", canvas).gameObject;
        Skin.Stretch((RectTransform)mainRow.transform);
        Button(mainRow.transform, "Resume", 0, 20, Close, ShelterSkin.Amber);
        Button(mainRow.transform, "Restart", 0, -60, () => ShowConfirm(true), ShelterSkin.Cream);
        Button(mainRow.transform, "Main menu", 0, -140, MainMenu, ShelterSkin.Cream);
        var hint = Skin.Label("Hint", mainRow.transform, font, 20, ShelterSkin.Dim, TextAnchor.MiddleCenter);
        Skin.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -215), new Vector2(600, 30));
        hint.text = "Main menu keeps this run. Continue from there.";

        // Restart asks first: it throws this run away
        confirmRow = Skin.Rect("Confirm", canvas).gameObject;
        Skin.Stretch((RectTransform)confirmRow.transform);
        var ask = Skin.Label("Ask", confirmRow.transform, font, 28, ShelterSkin.Cream, TextAnchor.MiddleCenter);
        ask.horizontalOverflow = HorizontalWrapMode.Wrap;
        Skin.Place(ask.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(560, 110));
        ask.text = "Start again from the first night?\nThis run will be lost.";
        Button(confirmRow.transform, "Yes, start over", -140, -130, Restart, ShelterSkin.Amber);
        Button(confirmRow.transform, "No", 170, -130, () => ShowConfirm(false), ShelterSkin.Dim);

        root.SetActive(false);
    }

    static void Button(Transform parent, string text, float x, float y, System.Action click, Color color)
    {
        var b = SkinButton.Create(parent, font, text, 36, click, color);
        var rt = b.Rect;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
    }

    static bool EscPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
