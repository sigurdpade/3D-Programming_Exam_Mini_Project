using UnityEngine;
using UnityEngine.SceneManagement;

// Draws the start menu and passes the chosen floor dimensions and auto-bhop setting to the gameplay scene.
public sealed class StartMenu : MonoBehaviour
{
    public const string SceneName = "StartMenu";

    private const int MinimumTiles = 6;
    private const int MaximumTiles = 50;
    private const float MenuWidth = 350f;
    private const float MenuHeight = 324f;

    public static bool HasRunSettings { get; private set; }
    public static Vector2Int FloorSize { get; private set; } = new Vector2Int(25, 25);
    public static bool AutoBhop { get; private set; } = true;

    private GUIStyle title;
    private GUIStyle label;
    private GUIStyle playButton;
    private PlatformPreview platformPreview;

    // Reset the run settings when entering Play Mode, including when Unity skips domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSettings()
    {
        HasRunSettings = false;
        FloorSize = new Vector2Int(25, 25);
        AutoBhop = true;
    }

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        platformPreview = GetComponent<PlatformPreview>();
    }

    private void LateUpdate()
    {
        // Feed the current slider values to the top-down camera preview each frame.
        GetLayout(out _, out Rect previewArea, out _);
        platformPreview.Show(FloorSize, MaximumTiles, previewArea);
    }

    private void OnGUI()
    {
        InitializeStyles();
        GetLayout(out Rect menu, out _, out float scale);
        // Draw the floating controls in menu-local coordinates, scaled to the current screen layout.
        GUI.matrix = Matrix4x4.TRS(
            new Vector3(menu.x, menu.y),
            Quaternion.identity, new Vector3(scale, scale, 1f));

        DrawLabel(new Rect(0f, 0f, MenuWidth, 48f), "A Shot In The Dark", title);
        int columns = DrawDimension("Floor columns", FloorSize.x, 70f, 272f);
        int rows = DrawDimension("Floor rows", FloorSize.y, 127f, 228f);
        FloorSize = new Vector2Int(columns, rows);

        var toggleBounds = new Rect(0f, 184f, 205f, 25f);
        AutoBhop = GUI.Toggle(toggleBounds, AutoBhop, GUIContent.none);
        DrawLabel(new Rect(19f, toggleBounds.y, toggleBounds.width - 19f, toggleBounds.height),
            "Automatic bunny hopping", label);

        float currentVolume = GameAudio.Volume;
        string volumeLabel = $"Volume  {currentVolume:P0}";
        if (GameAudio.IsMuted)
            volumeLabel += " · Muted";
        DrawLabel(new Rect(0f, 222f, 190f, 23f), volumeLabel, label);
        float volume = GUI.HorizontalSlider(new Rect(0f, 249f, 173f, 18f), currentVolume, 0f, 1f);
        if (!Mathf.Approximately(volume, currentVolume))
            GameAudio.SetVolume(volume);

        var playBounds = new Rect(0f, 281f, 100f, 34f);
        DrawLabelShadow(playBounds, "Play", playButton);
        bool play = GUI.Button(playBounds, "Play", playButton);
        GUI.DrawTexture(new Rect(0f, playBounds.yMax, 60f, 2f), Texture2D.whiteTexture,
            ScaleMode.StretchToFill, true, 0f, new Color(0.83f, 0.74f, 1f), 0f, 1f);
        GUI.matrix = Matrix4x4.identity;
        // Mark the settings ready before gameplay loads. FallingTileFloor reads them in Awake.
        if (play)
        {
            PlayerPrefs.Save();
            HasRunSettings = true;
            SceneManager.LoadScene("WorkScene");
        }
    }

    private static void GetLayout(out Rect menu, out Rect preview, out float scale)
    {
        const float margin = 28f;
        // Stack the preview below the controls on narrow screens and place it to the right on wide screens.
        bool stacked = Screen.width < Screen.height * 1.15f;
        if (stacked)
        {
            scale = Mathf.Min(1.15f, (Screen.width - 2f * margin) / MenuWidth,
                (Screen.height * 0.48f - margin) / MenuHeight);
            float height = MenuHeight * scale;
            menu = new Rect(margin, margin, MenuWidth * scale, height);
            preview = Rect.MinMaxRect(margin, menu.yMax + margin, Screen.width - margin, Screen.height - margin);
        }
        else
        {
            scale = Mathf.Min(1.35f, (Screen.width * 0.36f - margin) / MenuWidth,
                (Screen.height - 2f * margin) / MenuHeight);
            float height = MenuHeight * scale;
            menu = new Rect(margin, margin, MenuWidth * scale, height);
            preview = Rect.MinMaxRect(menu.xMax + margin, margin, Screen.width - margin, Screen.height - margin);
        }
    }

    private int DrawDimension(string name, int value, float y, float width)
    {
        DrawLabel(new Rect(0f, y, width, 23f), $"{name}   {value}", label);
        return Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(0f, y + 27f, width, 18f), value, MinimumTiles, MaximumTiles));
    }

    private static void DrawLabel(Rect bounds, string text, GUIStyle style)
    {
        DrawLabelShadow(bounds, text, style);
        GUI.Label(bounds, text, style);
    }

    private static void DrawLabelShadow(Rect bounds, string text, GUIStyle style)
    {
        // Draw a small text shadow for legibility against the sky, then restore the GUI tint.
        Color previousColor = GUI.color;
        GUI.color = new Color(0.04f, 0.025f, 0.05f, 0.92f);
        bounds.position += new Vector2(1f, 2f);
        GUI.Label(bounds, text, style);
        GUI.color = previousColor;
    }

    private void InitializeStyles()
    {
        if (title != null)
            return;

        title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, padding = new RectOffset() };
        label = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleLeft, padding = new RectOffset() };
        playButton = new GUIStyle(GUIStyle.none)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 22,
            fontStyle = FontStyle.Bold
        };
        playButton.normal.textColor = Color.white;
        playButton.hover.textColor = Color.mediumOrchid;
        playButton.active.textColor = playButton.hover.textColor;
    }
}
