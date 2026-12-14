using UnityEngine;

public class Wiz7StartupUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PartyController partyController;
    [SerializeField] private int defaultStartMapId = 14;

    private bool isVisible = true;
    private string pathInput = "";
    private string statusMessage = "";
    private Color statusColor = new Color(0.85f, 0.85f, 0.9f);
    private bool isReady;

    private GUIStyle boxStyle;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle inputStyle;
    private GUIStyle buttonStyle;
    private GUIStyle statusStyle;

    private void Start()
    {
        if (partyController == null)
            partyController = FindFirstObjectByType<PartyController>();

        var mgr = Wiz7GameDataManager.Instance;
        if (mgr != null && !string.IsNullOrEmpty(mgr.GameDataPath))
        {
            pathInput = mgr.GameDataPath;
        }

        RefreshValidationState();
    }

    private void OnValidateClicked()
    {
        pathInput = pathInput.Trim().Trim('"');

        var mgr = Wiz7GameDataManager.Instance;
        if (mgr != null && mgr.SetAndLoadGameDataPath(pathInput))
        {
            statusMessage = $"Valid Wizardry 7 gamedata found! ({mgr.Maps.Count} maps, {mgr.Monsters.Count} monsters ready)";
            statusColor = new Color(0.35f, 0.95f, 0.45f);
            isReady = true;
        }
        else
        {
            statusMessage = "Invalid folder: Could not find SCENARIO.DBS, PALETTE.DEF, MSG.HDR, and MSG.DBS.";
            statusColor = new Color(1f, 0.4f, 0.4f);
            isReady = false;
        }
    }

    private void RefreshValidationState()
    {
        var mgr = Wiz7GameDataManager.Instance;
        isReady = mgr != null && mgr.IsLoaded;

        if (isReady)
        {
            statusMessage = $"Loaded gamedata from saved preferences ({mgr.Maps.Count} maps ready).";
            statusColor = new Color(0.35f, 0.95f, 0.45f);
        }
        else
        {
            statusMessage = "Paste or type the full path to your Wizardry 7 'gamedata' folder to begin.";
            statusColor = new Color(0.85f, 0.85f, 0.9f);
        }
    }

    private void OnStartGameClicked()
    {
        isVisible = false;

        if (partyController != null)
        {
            partyController.LoadMapAndSpawn(defaultStartMapId);
        }

        var music = FindFirstObjectByType<Wiz7MusicPlayer>();
        if (music != null)
        {
            music.PlayScore(0);
        }
    }

    public void OpenPreferences()
    {
        isVisible = true;
        RefreshValidationState();
    }

    private void InitStyles()
    {
        if (boxStyle != null) return;

        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = MakeTex(2, 2, new Color(0.12f, 0.14f, 0.18f, 0.98f));

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = Color.white;

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleLeft
        };
        labelStyle.normal.textColor = new Color(0.82f, 0.86f, 0.95f);

        inputStyle = new GUIStyle(GUI.skin.textField)
        {
            fontSize = 15,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(12, 12, 10, 10)
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold
        };

        statusStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Italic,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
    }

    private void OnGUI()
    {
        if (!isVisible) return;

        InitStyles();

        // Scale UI proportionally to a 720p virtual canvas so it looks large & crisp on 1440p/4K screens
        float scale = Mathf.Max(1f, Screen.height / 720f);
        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        float virtualW = Screen.width / scale;
        float virtualH = Screen.height / scale;

        // Dim full screen background
        GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.92f);
        GUI.DrawTexture(new Rect(0, 0, virtualW, virtualH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float w = Mathf.Min(920f, virtualW - 60f);
        float h = 360f;
        float x = (virtualW - w) * 0.5f;
        float y = (virtualH - h) * 0.5f;

        GUI.Box(new Rect(x, y, w, h), GUIContent.none, boxStyle);

        GUI.Label(new Rect(x + 24, y + 26, w - 48, 40), "WIZARDRY 7 UNITY — SETUP & PREFERENCES", titleStyle);
        GUI.Label(new Rect(x + 36, y + 88, w - 72, 28), "Wizardry 7 GameData Folder Path:", labelStyle);

        pathInput = GUI.TextField(new Rect(x + 36, y + 122, w - 72, 46), pathInput, inputStyle);

        statusStyle.normal.textColor = statusColor;
        GUI.Label(new Rect(x + 36, y + 182, w - 72, 44), statusMessage, statusStyle);

        float btnW = 240f;
        float btnH = 48f;
        float btnY = y + h - 78f;

        if (GUI.Button(new Rect(x + w * 0.5f - btnW - 18f, btnY, btnW, btnH), "Validate & Save Path", buttonStyle))
        {
            OnValidateClicked();
        }

        GUI.enabled = isReady;
        if (GUI.Button(new Rect(x + w * 0.5f + 18f, btnY, btnW, btnH), "Start Game", buttonStyle))
        {
            OnStartGameClicked();
        }
        GUI.enabled = true;

        GUI.matrix = prevMatrix;
    }

    private static Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; i++) pix[i] = col;
        var result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }
}
