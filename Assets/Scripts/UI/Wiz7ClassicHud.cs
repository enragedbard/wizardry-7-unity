using UnityEngine;

public class Wiz7ClassicHud : MonoBehaviour
{
    [SerializeField] private DungeonBuilder dungeonBuilder;
    [SerializeField] private Wiz7PartyState partyState;

    private Texture2D[] portraits;
    private Texture2D bgDarkTex;
    private Texture2D panelTex;
    private Texture2D borderGoldTex;
    private Texture2D barBgTex;
    private Texture2D hpTex;
    private Texture2D stamTex;
    private Texture2D mpTex;

    private GUIStyle headerStyle;
    private GUIStyle logStyle;
    private GUIStyle charNameStyle;
    private GUIStyle charStatStyle;
    private GUIStyle btnStyle;
    private Vector2 logScroll;
    private int lastLogCount;
    private int currentMapId = 14;

    // Classic Wizardry 7 viewport proportions (top-left framed 3D window)
    private const float ViewLeftFrac = 0.015f;
    private const float ViewTopFrac = 0.065f;
    private const float ViewWidthFrac = 0.54f;
    private const float ViewHeightFrac = 0.58f;

    private void Awake()
    {
        if (dungeonBuilder == null) dungeonBuilder = FindObjectOfType<DungeonBuilder>();
        if (partyState == null) partyState = FindObjectOfType<Wiz7PartyState>();
        if (partyState == null) partyState = gameObject.AddComponent<Wiz7PartyState>();

        bgDarkTex = MakeTex(new Color(0.08f, 0.08f, 0.11f, 1f));
        panelTex = MakeTex(new Color(0.13f, 0.14f, 0.18f, 1f));
        borderGoldTex = MakeTex(new Color(0.62f, 0.50f, 0.24f, 1f));
        barBgTex = MakeTex(new Color(0.05f, 0.05f, 0.07f, 1f));
        hpTex = MakeTex(new Color(0.78f, 0.18f, 0.18f, 1f));
        stamTex = MakeTex(new Color(0.78f, 0.64f, 0.16f, 1f));
        mpTex = MakeTex(new Color(0.22f, 0.48f, 0.86f, 1f));
    }

    private void Update()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            float camY = 1f - (ViewTopFrac + ViewHeightFrac);
            cam.rect = new Rect(ViewLeftFrac, camY, ViewWidthFrac, ViewHeightFrac);
        }

        if (portraits == null && Wiz7GameDataManager.Instance != null && Wiz7GameDataManager.Instance.IsLoaded)
        {
            portraits = Wiz7PortraitLoader.LoadPortraits(Wiz7GameDataManager.Instance.GameDataPath);
        }
    }

    private void OnDisable()
    {
        Camera cam = Camera.main;
        if (cam != null) cam.rect = new Rect(0f, 0f, 1f, 1f);
    }

    private void InitStyles()
    {
        if (headerStyle != null) return;

        headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.95f, 0.84f, 0.48f) }
        };

        logStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            wordWrap = true,
            normal = { textColor = new Color(0.90f, 0.88f, 0.80f) }
        };

        charNameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.96f, 0.86f, 0.52f) }
        };

        charStatStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            normal = { textColor = new Color(0.86f, 0.88f, 0.92f) }
        };

        btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold
        };
    }

    private void GetPartyGridInfo(out string facingName, out Vector2Int gridPos)
    {
        facingName = "NORTH";
        gridPos = Vector2Int.zero;

        Camera cam = Camera.main;
        if (cam == null) return;

        float cellSize = dungeonBuilder != null ? dungeonBuilder.CellSize : 3f;
        Vector3 p = cam.transform.position;
        gridPos = new Vector2Int(
            Mathf.RoundToInt(p.x / cellSize),
            Mathf.RoundToInt(-p.z / cellSize)
        );

        float yaw = Mathf.Repeat(cam.transform.eulerAngles.y, 360f);
        if (yaw >= 315f || yaw < 45f) facingName = "NORTH";
        else if (yaw < 135f) facingName = "EAST";
        else if (yaw < 225f) facingName = "SOUTH";
        else facingName = "WEST";
    }

    private void SwitchMap(int targetMapId)
    {
        currentMapId = (targetMapId + 32) % 32;
        if (dungeonBuilder == null) return;

        dungeonBuilder.BuildMap(currentMapId);
        if (dungeonBuilder.CurrentMap != null && dungeonBuilder.CurrentMap.cells.Count > 0)
        {
            foreach (var kvp in dungeonBuilder.CurrentMap.cells)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 world = dungeonBuilder.GridToWorld(kvp.Key.x, kvp.Key.y);
                    cam.transform.position = new Vector3(world.x, cam.transform.position.y, world.z);
                }
                break;
            }
        }
    }

    private void OnGUI()
    {
        InitStyles();

        float sw = Screen.width;
        float sh = Screen.height;

        float vx = sw * ViewLeftFrac;
        float vy = sh * ViewTopFrac;
        float vw = sw * ViewWidthFrac;
        float vh = sh * ViewHeightFrac;

        // 1. Frame the screen around the 3D viewport
        DrawRect(new Rect(0, 0, sw, vy), bgDarkTex);
        DrawRect(new Rect(0, vy, vx, vh), bgDarkTex);
        DrawRect(new Rect(vx + vw, vy, sw - (vx + vw), vh), bgDarkTex);
        DrawRect(new Rect(0, vy + vh, sw, sh - (vy + vh)), bgDarkTex);
        DrawBorder(new Rect(vx - 3, vy - 3, vw + 6, vh + 6), 3f, borderGoldTex);

        // 2. Top Header Bar
        if (dungeonBuilder != null && dungeonBuilder.CurrentMap != null)
            currentMapId = dungeonBuilder.CurrentMap.id;

        string mapTitle = (currentMapId >= 0 && currentMapId < DungeonBuilder.MapNames.Length)
            ? DungeonBuilder.MapNames[currentMapId]
            : $"Map {currentMapId:D2}";

        GetPartyGridInfo(out string facing, out Vector2Int pos);

        GUI.Label(new Rect(vx, 8, vw, 28), mapTitle, headerStyle);
        GUI.Label(new Rect(vx + vw + 16, 8, 250, 28), $"FACING: {facing}   ({pos.x}, {pos.y})", headerStyle);

        if (GUI.Button(new Rect(sw - 220, 7, 100, 26), "< Prev Map", btnStyle))
        {
            SwitchMap(currentMapId - 1);
            partyState.AddLog($"Traveled to {DungeonBuilder.MapNames[currentMapId]}.");
        }
        if (GUI.Button(new Rect(sw - 112, 7, 100, 26), "Next Map >", btnStyle))
        {
            SwitchMap(currentMapId + 1);
            partyState.AddLog($"Traveled to {DungeonBuilder.MapNames[currentMapId]}.");
        }

        // 3. Right Panel: Action Commands + Scrolling Message Log
        float rx = vx + vw + 14;
        float rw = sw - rx - 14;
        float cmdH = 74f;
        DrawFramedBox(new Rect(rx, vy, rw, cmdH));

        float bw = (rw - 24f) / 3f;
        if (GUI.Button(new Rect(rx + 6, vy + 6, bw, 28), "Search", btnStyle))
            partyState.AddLog("You search the area carefully... nothing unusual found yet.");
        if (GUI.Button(new Rect(rx + 12 + bw, vy + 6, bw, 28), "Look", btnStyle))
            partyState.AddLog($"You look {facing.ToLower()} across {mapTitle}.");
        if (GUI.Button(new Rect(rx + 18 + bw * 2, vy + 6, bw, 28), "Camp / Rest", btnStyle))
        {
            foreach (var m in partyState.Members)
            {
                m.currentHp = m.maxHp;
                m.currentStamina = m.maxStamina;
                m.currentMp = m.maxMp;
            }
            partyState.AddLog("The party rests briefly and recovers HP, Stamina, and MP.");
        }

        if (GUI.Button(new Rect(rx + 6, vy + 40, bw, 28), "Inspect Party", btnStyle))
        {
            var sel = partyState.Members[partyState.SelectedMemberIndex];
            partyState.AddLog($"{sel.name}: Lvl {sel.level} {sel.race} {sel.profession} | AC {sel.ac} | Gold {sel.gold}");
        }
        if (GUI.Button(new Rect(rx + 12 + bw, vy + 40, bw, 28), "Toggle Music", btnStyle))
        {
            var music = FindObjectOfType<Wiz7MusicPlayer>();
            if (music != null)
            {
                music.enabled = !music.enabled;
                partyState.AddLog(music.enabled ? "Music resumed." : "Music paused.");
            }
        }
        if (GUI.Button(new Rect(rx + 18 + bw * 2, vy + 40, bw, 28), "Clear Log", btnStyle))
        {
            partyState.MessageLog.Clear();
        }

        float logY = vy + cmdH + 10f;
        float logH = vh - cmdH - 10f;
        DrawFramedBox(new Rect(rx, logY, rw, logH));

        if (partyState.MessageLog.Count != lastLogCount)
        {
            lastLogCount = partyState.MessageLog.Count;
            logScroll.y = 99999f;
        }

        GUILayout.BeginArea(new Rect(rx + 10, logY + 8, rw - 20, logH - 16));
        logScroll = GUILayout.BeginScrollView(logScroll);
        foreach (string msg in partyState.MessageLog)
        {
            GUILayout.Label("> " + msg, logStyle);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // 4. Bottom 6-Character Party Strip (Portraits + Stats)
        float py = vy + vh + 12f;
        float ph = sh - py - 12f;
        int count = partyState.Members.Count;
        float gap = 8f;
        float cardW = (sw - 28f - gap * (count - 1)) / count;

        for (int i = 0; i < count; i++)
        {
            Wiz7Character m = partyState.Members[i];
            float cx = 14f + i * (cardW + gap);
            Rect cardRect = new Rect(cx, py, cardW, ph);

            bool selected = (i == partyState.SelectedMemberIndex);
            DrawFramedBox(cardRect, selected);

            if (GUI.Button(cardRect, GUIContent.none, GUIStyle.none))
                partyState.SelectedMemberIndex = i;

            float portH = Mathf.Min(ph - 16f, 90f);
            float portW = portH * (26f / 30f);
            Rect portRect = new Rect(cx + 8f, py + 8f, portW, portH);
            DrawBorder(new Rect(portRect.x - 2, portRect.y - 2, portRect.width + 4, portRect.height + 4), 2f, borderGoldTex);

            if (portraits != null && portraits.Length > 0)
            {
                int pIdx = Mathf.Clamp(m.portraitIndex, 0, portraits.Length - 1);
                GUI.DrawTexture(portRect, portraits[pIdx], ScaleMode.StretchToFill);
            }

            float tx = portRect.xMax + 10f;
            float tw = cardW - (portW + 24f);
            GUI.Label(new Rect(tx, py + 6f, tw, 20f), $"{i + 1}. {m.name}", charNameStyle);
            GUI.Label(new Rect(tx, py + 23f, tw, 18f), $"{m.race} {m.profession}", charStatStyle);
            GUI.Label(new Rect(tx, py + 39f, tw, 18f), $"LVL {m.level}   AC {m.ac}", charStatStyle);

            float barY = py + 60f;
            DrawVitalBar(new Rect(tx, barY, tw, 14f), "HP", m.currentHp, m.maxHp, hpTex);
            DrawVitalBar(new Rect(tx, barY + 17f, tw, 14f), "ST", m.currentStamina, m.maxStamina, stamTex);
            if (m.maxMp > 0)
                DrawVitalBar(new Rect(tx, barY + 34f, tw, 14f), "MP", m.currentMp, m.maxMp, mpTex);
        }
    }

    private void DrawVitalBar(Rect rect, string label, int cur, int max, Texture2D fillTex)
    {
        DrawRect(rect, barBgTex);
        float frac = max > 0 ? Mathf.Clamp01((float)cur / max) : 0f;
        if (frac > 0f)
            DrawRect(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * frac, rect.height - 2), fillTex);
        GUI.Label(new Rect(rect.x + 4, rect.y - 2, rect.width, 18), $"{label} {cur}/{max}", charStatStyle);
    }

    private void DrawFramedBox(Rect rect, bool highlight = false)
    {
        DrawRect(rect, panelTex);
        DrawBorder(rect, highlight ? 2.5f : 1.5f, borderGoldTex);
    }

    private static void DrawBorder(Rect r, float t, Texture2D tex)
    {
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), tex);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), tex);
        GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), tex);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), tex);
    }

    private static void DrawRect(Rect r, Texture2D tex) => GUI.DrawTexture(r, tex);

    private static Texture2D MakeTex(Color col)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
