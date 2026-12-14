using System.Collections.Generic;
using UnityEngine;

public class DoorInstance
{
    public Transform hinge;
    public bool isOpen;
    public float currentAngle;
}

public class DungeonBuilder : MonoBehaviour
{
    [Header("Grid Dimensions")]
    [SerializeField] private float cellSize = 3f;
    [SerializeField] private float wallHeight = 2.6f;
    [SerializeField] private float wallThickness = 0.16f;

    [Header("Tileset Source")]
    [SerializeField] private string tilesetFileName = "MAZEDATA.VGA";

    private GameObject mapRoot;
    private Material floorMat;
    private Material ceilingMat;
    private Material wallMat;
    private Material windowWallMat;
    private Material doorMat;
    private Shader activeShader;

    private readonly Dictionary<(Vector2Int pos, int dir), DoorInstance> doors = new Dictionary<(Vector2Int, int), DoorInstance>();

    public float CellSize => cellSize;
    public Wiz7Map CurrentMap { get; private set; }

    public static readonly string[] MapNames =
    {
        "00: West of New City & Orchid Field",
        "01: Road to Nyctalinth",
        "02: Road to Nyctalinth, Rattkin & Orkogre",
        "03: Orkogre Forest",
        "04: East of New City & Munkharama Bridge",
        "05: Road from Munkharama to Ukpyr",
        "06: Road from Ukpyr to Mountains",
        "07: Mountain Steps",
        "08: Eryn River",
        "09: Sea of Sorrows Center",
        "10: Sea of Sorrows West",
        "11: Sea of Sorrows East",
        "12: Sea of Sorrows South",
        "13: Myrmideon Forest & Lesser Wilds",
        "14: New City",
        "15: Dane Tower",
        "16: Nyctalinth",
        "17: Beginners Dungeon & Orkogre Castle",
        "18: Rattkin Ruins",
        "19: Munkharama & Land of Dreams",
        "20: Sky City",
        "21: Ukpyr",
        "22: Witch, Giants & Sphinx Caves",
        "23: Munkharama Underground Temple",
        "24: Crypt (Hall of the Dead)",
        "25: Brombadeg Watery Cave",
        "26: Astral Dominae Tomb",
        "27: High Mountains",
        "28: Nyctalinth Dungeon",
        "29: Funhouse",
        "30: Old City, Abbey Cellar & Dane Top",
        "31: New City (T'Rang & Umpani)"
    };

    private void Update()
    {
        foreach (var kvp in doors)
        {
            DoorInstance d = kvp.Value;
            float target = d.isOpen ? 88f : 0f;
            if (Mathf.Abs(d.currentAngle - target) > 0.1f)
            {
                d.currentAngle = Mathf.MoveTowards(d.currentAngle, target, Time.deltaTime * 240f);
                d.hinge.localRotation = Quaternion.Euler(0f, d.currentAngle, 0f);
            }
        }
    }

    public void BuildMap(int mapId, string overrideTileset = null)
    {
        var mgr = Wiz7GameDataManager.Instance;
        if (mgr == null || !mgr.IsLoaded)
        {
            Debug.LogError("[DungeonBuilder] Wiz7GameDataManager is not loaded yet.");
            return;
        }

        mapId = Mathf.Clamp(mapId, 0, mgr.Maps.Count - 1);
        tilesetFileName = !string.IsNullOrEmpty(overrideTileset) ? overrideTileset : PickDefaultTilesetForMap(mapId);

        CurrentMap = mgr.Maps[mapId];
        CreateMaterials(mgr.GameDataPath);

        bool outdoor = IsOutdoorMap(mapId);
        ConfigureAtmosphere(outdoor);

        if (mapRoot != null)
            Destroy(mapRoot);

        doors.Clear();
        mapRoot = new GameObject($"Wiz7_Map_{mapId:D2}");
        mapRoot.transform.SetParent(transform, false);

        foreach (var kvp in CurrentMap.cells)
        {
            Wiz7MapCell cell = kvp.Value;
            Vector3 center = GridToWorld(cell.x, cell.y);

            CreateFloorAndCeiling(center, outdoor);
            BuildEdge(cell, 0, center, Vector3.forward, Quaternion.identity, cell.north);
            BuildEdge(cell, 2, center, Vector3.back, Quaternion.Euler(0f, 180f, 0f), cell.south);
            BuildEdge(cell, 1, center, Vector3.right, Quaternion.Euler(0f, 90f, 0f), cell.east);
            BuildEdge(cell, 3, center, Vector3.left, Quaternion.Euler(0f, -90f, 0f), cell.west);

            if (cell.feature != Wiz7FeatureType.None)
            {
                CreateFeatureProp(center, cell.feature);
            }
        }

        EnsurePartyTorch();
        Debug.Log($"[DungeonBuilder] Built Map {mapId:D2} ({CurrentMap.cells.Count} cells) using {tilesetFileName}.");
    }

    // Only wilderness roads, forests, rivers, seas, and mountains are open-sky; cities/dungeons/caves have ceilings
    private static bool IsOutdoorMap(int mapId) => mapId <= 13 || mapId == 20 || mapId == 27;

    private static string PickDefaultTilesetForMap(int mapId)
    {
        if (mapId == 14 || mapId == 21 || mapId == 31) return "OTWNDATA.VGA"; // New City & Ukpyr
        if (mapId == 22 || mapId == 25) return "OCAVDATA.VGA";               // Witch/Giants/Sphinx & Watery Caves
        if (mapId <= 13 || mapId == 27) return "TREEDATA.VGA";               // Forests, Roads & Mountains
        return "MAZEDATA.VGA";                                               // Dungeons, Towers, Crypts & Funhouse
    }

    private static void ConfigureAtmosphere(bool outdoor)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = outdoor
                ? new Color(0.16f, 0.28f, 0.48f)
                : new Color(0.05f, 0.05f, 0.07f);
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = outdoor
            ? new Color(0.16f, 0.28f, 0.48f)
            : new Color(0.05f, 0.05f, 0.07f);
        RenderSettings.fogStartDistance = 12f;
        RenderSettings.fogEndDistance = 36f;
    }

    public Vector3 GridToWorld(int gridX, int gridY)
    {
        return new Vector3(gridX * cellSize, 0f, -gridY * cellSize);
    }

    public bool IsDoorOpen(Vector2Int pos, int dir)
    {
        return doors.TryGetValue((pos, dir), out var d) && d.isOpen;
    }

    public bool ToggleDoor(Vector2Int pos, int dir)
    {
        bool toggled = false;
        if (doors.TryGetValue((pos, dir), out var d))
        {
            d.isOpen = !d.isOpen;
            toggled = true;
        }

        Vector2Int offset = dir switch
        {
            0 => new Vector2Int(0, -1),
            1 => new Vector2Int(1, 0),
            2 => new Vector2Int(0, 1),
            _ => new Vector2Int(-1, 0)
        };
        int oppDir = (dir + 2) % 4;
        if (doors.TryGetValue((pos + offset, oppDir), out var neighborDoor))
        {
            neighborDoor.isOpen = d != null ? d.isOpen : !neighborDoor.isOpen;
            toggled = true;
        }

        return toggled;
    }

    private void CreateMaterials(string gameDataPath)
    {
        activeShader = Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                    ?? Shader.Find("Standard");

        Sprite[] mazeTiles = Wiz7VgaLoader.LoadTileset(gameDataPath, "MAZEDATA.VGA");
        Texture2D stoneWall = (mazeTiles != null && mazeTiles.Length > 0) ? mazeTiles[0].texture : null;
        Texture2D stoneFloor = (mazeTiles != null && mazeTiles.Length > 1) ? mazeTiles[1].texture : stoneWall;

        wallMat = CreateMat(activeShader, new Color(0.72f, 0.72f, 0.75f));
        windowWallMat = null;
        doorMat = CreateMat(activeShader, Color.white);
        ApplyTexture(doorMat, BuildWoodenDoorTexture(), Color.white);

        floorMat = CreateMat(activeShader, new Color(0.35f, 0.35f, 0.38f));
        ceilingMat = CreateMat(activeShader, new Color(0.24f, 0.25f, 0.28f));

        if (tilesetFileName == "OTWNDATA.VGA" || tilesetFileName == "TOWNDATA.VGA")
        {
            // 1. Plain yellow New City cobblestone wall from OTWNDATA.VGA sprite 0 (112x75)
            Sprite[] otownTiles = Wiz7VgaLoader.LoadTileset(gameDataPath, "OTWNDATA.VGA");
            if (otownTiles != null && otownTiles.Length > 0)
            {
                Texture2D plainYellowWall = MakeOpaqueCopy(otownTiles[0].texture, new Color(0.84f, 0.70f, 0.34f));
                ApplyTexture(wallMat, plainYellowWall, Color.white);
            }

            // 2. Barred window wall accent from TOWNDATA.VGA sprite 65 (80x75)
            Sprite[] townTiles = Wiz7VgaLoader.LoadTileset(gameDataPath, "TOWNDATA.VGA");
            if (townTiles != null && townTiles.Length > 65)
            {
                windowWallMat = CreateMat(activeShader, Color.white);
                ApplyTexture(windowWallMat, MakeOpaqueCopy(townTiles[65].texture, new Color(0.84f, 0.70f, 0.34f)), Color.white);
            }

            // 3. Clean flat brown stone street floor (MAZEDATA sprite 1 tinted warm flagstone brown)
            if (stoneFloor != null)
            {
                ApplyTexture(floorMat, stoneFloor, new Color(0.76f, 0.58f, 0.40f));
            }
        }
        else if (tilesetFileName == "OCAVDATA.VGA" || tilesetFileName == "CAVEDATA.VGA")
        {
            Sprite[] caveTiles = Wiz7VgaLoader.LoadTileset(gameDataPath, "OCAVDATA.VGA");
            Texture2D caveWall = (caveTiles != null && caveTiles.Length > 0)
                ? MakeOpaqueCopy(caveTiles[0].texture, new Color(0.45f, 0.38f, 0.32f))
                : stoneWall;

            if (caveWall != null) ApplyTexture(wallMat, caveWall, Color.white);
            if (stoneFloor != null) ApplyTexture(floorMat, stoneFloor, new Color(0.55f, 0.48f, 0.42f));
        }
        else if (tilesetFileName == "TREEDATA.VGA")
        {
            Sprite[] treeTiles = Wiz7VgaLoader.LoadTileset(gameDataPath, "TREEDATA.VGA");
            Texture2D treeWall = (treeTiles != null && treeTiles.Length > 0)
                ? MakeOpaqueCopy(treeTiles[0].texture, new Color(0.18f, 0.34f, 0.16f))
                : stoneWall;
            Texture2D forestFloor = (treeTiles != null && treeTiles.Length > 34)
                ? MakeOpaqueCopy(treeTiles[34].texture, new Color(0.26f, 0.36f, 0.20f))
                : stoneFloor;

            if (treeWall != null) ApplyTexture(wallMat, treeWall, Color.white);
            if (forestFloor != null) ApplyTexture(floorMat, forestFloor, Color.white);
        }
        else
        {
            if (stoneWall != null) ApplyTexture(wallMat, stoneWall, Color.white);
            if (stoneFloor != null) ApplyTexture(floorMat, stoneFloor, Color.white);
        }
    }

    private static Texture2D BuildWoodenDoorTexture()
    {
        const int w = 32, h = 48;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32 frame = new Color32(58, 36, 18, 255);
        Color32 plankA = new Color32(118, 74, 36, 255);
        Color32 plankB = new Color32(104, 64, 30, 255);
        Color32 seam = new Color32(46, 28, 14, 255);
        Color32 iron = new Color32(72, 76, 82, 255);

        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (x < 2 || x >= w - 2 || y >= h - 2)
                    px[y * w + x] = frame;
                else if (x % 7 == 0)
                    px[y * w + x] = seam;
                else if (y == 10 || y == 36)
                    px[y * w + x] = iron;
                else
                    px[y * w + x] = ((x / 7) % 2 == 0) ? plankA : plankB;
            }
        }
        px[22 * w + 24] = new Color32(215, 175, 65, 255);
        px[23 * w + 24] = new Color32(215, 175, 65, 255);

        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeOpaqueCopy(Texture2D src, Color fillBg)
    {
        Color32 bg = fillBg;
        Color32[] px = src.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            if (px[i].a < 128) px[i] = bg;
        }
        var copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        copy.SetPixels32(px);
        copy.Apply();
        return copy;
    }

    private static Material CreateMat(Shader shader, Color color)
    {
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else mat.color = color;
        return mat;
    }

    private static void ApplyTexture(Material mat, Texture2D tex, Color tint)
    {
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;

        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        mat.mainTexture = tex;

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        else mat.color = tint;
    }

    private void EnsurePartyTorch()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        cam.nearClipPlane = 0.1f;
        if (cam.GetComponent<Light>() == null)
        {
            var torch = cam.gameObject.AddComponent<Light>();
            torch.type = LightType.Point;
            torch.range = cellSize * 6f;
            torch.intensity = 2.5f;
            torch.color = new Color(1f, 0.92f, 0.78f);
        }
    }

    private void CreateFloorAndCeiling(Vector3 center, bool outdoor)
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(mapRoot.transform, false);
        floor.transform.position = center + new Vector3(0f, -0.05f, 0f);
        floor.transform.localScale = new Vector3(cellSize, 0.1f, cellSize);
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        if (!outdoor)
        {
            var ceil = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceil.name = "Ceiling";
            ceil.transform.SetParent(mapRoot.transform, false);
            ceil.transform.position = center + new Vector3(0f, wallHeight + 0.05f, 0f);
            ceil.transform.localScale = new Vector3(cellSize, 0.1f, cellSize);
            ceil.GetComponent<Renderer>().sharedMaterial = ceilingMat;
        }
    }

    private void BuildEdge(Wiz7MapCell cell, int dirIndex, Vector3 center, Vector3 dir, Quaternion rot, Wiz7EdgeType edge)
    {
        if (edge == Wiz7EdgeType.Open || edge == Wiz7EdgeType.Passage)
            return;

        Vector3 edgePos = center + dir * (cellSize * 0.495f);

        if (edge == Wiz7EdgeType.Door)
        {
            var pivot = new GameObject($"DoorPivot_{cell.x}_{cell.y}_{dirIndex}");
            pivot.transform.SetParent(mapRoot.transform, false);
            pivot.transform.position = edgePos;
            pivot.transform.rotation = rot;

            var hinge = new GameObject("Hinge");
            hinge.transform.SetParent(pivot.transform, false);
            hinge.transform.localPosition = new Vector3(-cellSize * 0.45f, 0f, 0f);

            var doorPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorPanel.name = "DoorPanel";
            doorPanel.transform.SetParent(hinge.transform, false);
            doorPanel.transform.localPosition = new Vector3(cellSize * 0.45f, wallHeight * 0.5f, 0f);
            doorPanel.transform.localScale = new Vector3(cellSize * 0.9f, wallHeight * 0.92f, wallThickness * 0.6f);
            doorPanel.GetComponent<Renderer>().sharedMaterial = doorMat;

            doors[(new Vector2Int(cell.x, cell.y), dirIndex)] = new DoorInstance { hinge = hinge.transform };
            return;
        }

        var wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
        wall.name = "Wall";
        wall.transform.SetParent(mapRoot.transform, false);
        wall.transform.position = edgePos + Vector3.up * (wallHeight * 0.5f);
        wall.transform.rotation = rot;
        wall.transform.localScale = new Vector3(cellSize, wallHeight, 1f);

        // Plain yellow cobblestone on 85% of walls; barred window on occasional walls
        bool useWindow = windowWallMat != null && ((cell.x * 11 + cell.y * 17 + dirIndex) % 7 == 0);
        wall.GetComponent<Renderer>().sharedMaterial = useWindow ? windowWallMat : wallMat;
    }

    private void CreateFeatureProp(Vector3 center, Wiz7FeatureType feature)
    {
        var root = new GameObject($"Prop_{feature}");
        root.transform.SetParent(mapRoot.transform, false);
        root.transform.position = center;

        switch (feature)
        {
            case Wiz7FeatureType.StairsUp:
            case Wiz7FeatureType.StairsDown:
                Material stairMat = CreateMat(activeShader, feature == Wiz7FeatureType.StairsUp ? new Color(0.55f, 0.72f, 0.85f) : new Color(0.45f, 0.48f, 0.62f));
                for (int s = 0; s < 4; s++)
                {
                    var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    step.transform.SetParent(root.transform, false);
                    float stepH = (s + 1) * 0.22f;
                    step.transform.localPosition = new Vector3(0f, stepH * 0.5f, -0.45f + s * 0.3f);
                    step.transform.localScale = new Vector3(1.1f, stepH, 0.32f);
                    step.GetComponent<Renderer>().sharedMaterial = stairMat;
                }
                break;

            case Wiz7FeatureType.Fountain:
                var basin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                basin.transform.SetParent(root.transform, false);
                basin.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                basin.transform.localScale = new Vector3(1.1f, 0.25f, 1.1f);
                basin.GetComponent<Renderer>().sharedMaterial = CreateMat(activeShader, new Color(0.5f, 0.52f, 0.55f));

                var water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                water.transform.SetParent(root.transform, false);
                water.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                water.transform.localScale = new Vector3(0.85f, 0.1f, 0.85f);
                water.GetComponent<Renderer>().sharedMaterial = CreateMat(activeShader, new Color(0.1f, 0.78f, 0.92f));
                break;

            default:
                var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pedestal.transform.SetParent(root.transform, false);
                pedestal.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                pedestal.transform.localScale = new Vector3(0.45f, 0.9f, 0.45f);
                pedestal.GetComponent<Renderer>().sharedMaterial = CreateMat(activeShader, new Color(0.75f, 0.62f, 0.28f));
                break;
        }
    }
}
