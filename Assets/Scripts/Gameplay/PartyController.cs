using System.Linq;
using UnityEngine;

public class PartyController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DungeonBuilder dungeonBuilder;
    [SerializeField] private Wiz7MusicPlayer musicPlayer;

    [Header("Startup Map & Movement")]
    [SerializeField] private int startMapId = 14;
    [SerializeField] private float eyeHeight = 1.4f;
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float turnSpeed = 360f;

    private int currentMapId;
    private Vector2Int gridPos;
    private int facing; // 0 = North, 1 = East, 2 = South, 3 = West
    private Vector3 targetWorldPos;
    private Quaternion targetWorldRot;
    private string statusBanner = "";
    private float statusTimer;

    private static readonly string[] DirNames = { "NORTH", "EAST", "SOUTH", "WEST" };
    private static readonly Vector2Int[] DirVectors =
    {
        new Vector2Int(0, -1), // North
        new Vector2Int(1, 0),  // East
        new Vector2Int(0, 1),  // South
        new Vector2Int(-1, 0)  // West
    };

    private void Start()
    {
        if (dungeonBuilder == null)
            dungeonBuilder = FindFirstObjectByType<DungeonBuilder>();

        var mgr = Wiz7GameDataManager.Instance;
        if (mgr != null && mgr.IsLoaded)
        {
            LoadMapAndSpawn(startMapId);
            if (musicPlayer != null)
                musicPlayer.PlayScore(0);
        }
    }

    public void LoadMapAndSpawn(int mapId)
    {
        currentMapId = Mathf.Clamp(mapId, 0, 31);
        dungeonBuilder.BuildMap(currentMapId);

        var map = dungeonBuilder.CurrentMap;
        if (map == null || map.cells.Count == 0) return;

        Wiz7MapCell spawnCell = map.cells.Values.FirstOrDefault(c =>
            c.north != Wiz7EdgeType.Open || c.south != Wiz7EdgeType.Open ||
            c.east != Wiz7EdgeType.Open || c.west != Wiz7EdgeType.Open) ?? map.cells.Values.First();
        gridPos = new Vector2Int(spawnCell.x, spawnCell.y);
        facing = 0;

        targetWorldPos = dungeonBuilder.GridToWorld(gridPos.x, gridPos.y) + Vector3.up * eyeHeight;
        targetWorldRot = Quaternion.Euler(0f, facing * 90f, 0f);
        transform.position = targetWorldPos;
        transform.rotation = targetWorldRot;

        ShowBanner($"Entered {GetMapLabel(currentMapId)}");
    }

    private void Update()
    {
        if (statusTimer > 0f)
            statusTimer -= Time.deltaTime;

        if (dungeonBuilder == null || dungeonBuilder.CurrentMap == null)
            return;

        transform.position = Vector3.Lerp(transform.position, targetWorldPos, Time.deltaTime * moveSpeed);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetWorldRot, Time.deltaTime * turnSpeed);

        if (Vector3.Distance(transform.position, targetWorldPos) > 0.05f ||
            Quaternion.Angle(transform.rotation, targetWorldRot) > 1f)
            return;

        if (IsActionPressed(Wiz7Action.TurnLeft, KeyCode.Q, KeyCode.LeftArrow))
            Turn(-1);
        else if (IsActionPressed(Wiz7Action.TurnRight, KeyCode.E, KeyCode.RightArrow))
            Turn(1);
        else if (IsActionPressed(Wiz7Action.MoveForward, KeyCode.W, KeyCode.UpArrow))
            TryStep(facing);
        else if (IsActionPressed(Wiz7Action.MoveBackward, KeyCode.S, KeyCode.DownArrow))
            TryStep((facing + 2) % 4);
        else if (IsActionPressed(Wiz7Action.StrafeLeft, KeyCode.A, KeyCode.None))
            TryStep((facing + 3) % 4);
        else if (IsActionPressed(Wiz7Action.StrafeRight, KeyCode.D, KeyCode.None))
            TryStep((facing + 1) % 4);
        else if (IsActionPressed(Wiz7Action.Interact, KeyCode.Space, KeyCode.Return))
            TryInteract();
    }

    private bool IsActionPressed(Wiz7Action action, KeyCode fallbackPrimary, KeyCode fallbackSecondary)
    {
        if (Wiz7InputManager.Instance != null)
            return Wiz7InputManager.Instance.GetActionDown(action);

        return (fallbackPrimary != KeyCode.None && Input.GetKeyDown(fallbackPrimary))
            || (fallbackSecondary != KeyCode.None && Input.GetKeyDown(fallbackSecondary));
    }

    private void Turn(int delta)
    {
        facing = (facing + delta + 4) % 4;
        targetWorldRot = Quaternion.Euler(0f, facing * 90f, 0f);
    }

    private void TryStep(int dir)
    {
        if (!dungeonBuilder.CurrentMap.cells.TryGetValue(gridPos, out Wiz7MapCell cell))
            return;

        Wiz7EdgeType edge = GetEdge(cell, dir);
        if (edge == Wiz7EdgeType.Wall)
            return;

        if (edge == Wiz7EdgeType.Door && !dungeonBuilder.IsDoorOpen(gridPos, dir))
        {
            ShowBanner("The door is closed. Press [Space] to open.");
            return;
        }

        Vector2Int next = gridPos + DirVectors[dir];
        if (!dungeonBuilder.CurrentMap.cells.ContainsKey(next))
            return;

        gridPos = next;
        targetWorldPos = dungeonBuilder.GridToWorld(gridPos.x, gridPos.y) + Vector3.up * eyeHeight;

        if (dungeonBuilder.CurrentMap.cells.TryGetValue(gridPos, out Wiz7MapCell entered) &&
            entered.feature != Wiz7FeatureType.None)
        {
            ShowBanner($"You see: {entered.feature} (Press [Space] to interact)");
        }
    }

    private void TryInteract()
    {
        if (!dungeonBuilder.CurrentMap.cells.TryGetValue(gridPos, out Wiz7MapCell cell))
            return;

        // 1. Check if facing a door
        if (GetEdge(cell, facing) == Wiz7EdgeType.Door)
        {
            bool wasOpen = dungeonBuilder.IsDoorOpen(gridPos, facing);
            if (dungeonBuilder.ToggleDoor(gridPos, facing))
            {
                ShowBanner(wasOpen ? "You close the door." : "You open the door.");
                PlaySfx(0);
                return;
            }
        }

        // 2. Check if standing on a map feature (stairs, fountain, switch, etc.)
        if (cell.feature != Wiz7FeatureType.None)
        {
            switch (cell.feature)
            {
                case Wiz7FeatureType.StairsUp:
                    LoadMapAndSpawn((currentMapId + 1) % 32);
                    break;
                case Wiz7FeatureType.StairsDown:
                    LoadMapAndSpawn((currentMapId + 31) % 32);
                    break;
                case Wiz7FeatureType.Fountain:
                    ShowBanner("You drink from the cool fountain. Party refreshed!");
                    PlaySfx(2);
                    break;
                default:
                    ShowBanner($"Activated {cell.feature}!");
                    PlaySfx(1);
                    break;
            }
        }
    }

    private void PlaySfx(int sfxIndex)
    {
        var mgr = Wiz7GameDataManager.Instance;
        if (mgr == null) return;
        AudioClip clip = mgr.GetSoundEffect(sfxIndex);
        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, transform.position, 0.8f);
    }

    private static Wiz7EdgeType GetEdge(Wiz7MapCell cell, int dir) => dir switch
    {
        0 => cell.north,
        1 => cell.east,
        2 => cell.south,
        _ => cell.west
    };

    private void ShowBanner(string text)
    {
        statusBanner = text;
        statusTimer = 3.5f;
    }

    private static string GetMapLabel(int id)
    {
        return (id >= 0 && id < DungeonBuilder.MapNames.Length) ? DungeonBuilder.MapNames[id] : $"Map {id:D2}";
    }

    private void OnGUI()
    {
        if (dungeonBuilder == null || dungeonBuilder.CurrentMap == null) return;

        float scale = Mathf.Max(1f, Screen.height / 720f);
        Matrix4x4 prev = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        float virtualW = Screen.width / scale;
        float virtualH = Screen.height / scale;

        // Top navigation & compass bar
        GUI.Box(new Rect(12, 10, virtualW - 24, 38), "");
        GUI.Label(new Rect(22, 16, 360, 26), $"<b>{GetMapLabel(currentMapId)}</b>");
        GUI.Label(new Rect(virtualW * 0.5f - 110, 16, 220, 26), $"Facing: <b>{DirNames[facing]}</b>  |  ({gridPos.x}, {gridPos.y})");

        if (GUI.Button(new Rect(virtualW - 210, 14, 90, 28), "< Prev Map"))
            LoadMapAndSpawn((currentMapId + 31) % 32);

        if (GUI.Button(new Rect(virtualW - 112, 14, 90, 28), "Next Map >"))
            LoadMapAndSpawn((currentMapId + 1) % 32);

        // Action / event banner at bottom center
        if (statusTimer > 0f && !string.IsNullOrEmpty(statusBanner))
        {
            float bw = 540f;
            GUI.Box(new Rect((virtualW - bw) * 0.5f, virtualH - 54, bw, 36), "");
            var centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            GUI.Label(new Rect((virtualW - bw) * 0.5f, virtualH - 50, bw, 28), statusBanner, centered);
        }

        GUI.matrix = prev;
    }
}
