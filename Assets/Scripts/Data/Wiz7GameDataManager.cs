using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class Wiz7GameDataManager : MonoBehaviour
{
    public static Wiz7GameDataManager Instance { get; private set; }

    private const string PrefKeyGameDataPath = "Wiz7_GameDataPath";

    [Header("User Local Wizardry 7 gamedata/ Folder")]
    [SerializeField] private string gameDataPath = "";

    [Header("Scene References")]
    [SerializeField] private Wiz7MusicPlayer musicPlayer;

    public string GameDataPath => gameDataPath;
    public bool IsLoaded { get; private set; }

    public List<Wiz7Map> Maps { get; private set; }
    public List<Wiz7Monster> Monsters { get; private set; }
    public List<Wiz7Item> Items { get; private set; }
    public Wiz7MessageLoader Messages { get; private set; }
    public Sprite[] Portraits { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (string.IsNullOrEmpty(gameDataPath))
        {
            gameDataPath = PlayerPrefs.GetString(PrefKeyGameDataPath, "");
        }

        if (IsValidGameDataFolder(gameDataPath))
        {
            LoadAllGameData(gameDataPath);
        }
    }

    public static bool IsValidGameDataFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
            return false;

        return File.Exists(Path.Combine(path, "SCENARIO.DBS"))
            && File.Exists(Path.Combine(path, "PALETTE.DEF"))
            && File.Exists(Path.Combine(path, "MSG.HDR"))
            && File.Exists(Path.Combine(path, "MSG.DBS"));
    }

    public bool SetAndLoadGameDataPath(string path)
    {
        if (!IsValidGameDataFolder(path))
        {
            Debug.LogError($"[Wiz7GameDataManager] Invalid Wizardry 7 gamedata folder: {path}");
            return false;
        }

        gameDataPath = path;
        PlayerPrefs.SetString(PrefKeyGameDataPath, path);
        PlayerPrefs.Save();

        LoadAllGameData(path);
        return IsLoaded;
    }

    private void LoadAllGameData(string path)
    {
        byte[] scenarioBytes = File.ReadAllBytes(Path.Combine(path, "SCENARIO.DBS"));

        Wiz7Palette.LoadPalette(path);
        Maps = Wiz7ScenarioLoader.LoadAllMaps(scenarioBytes);
        Monsters = Wiz7ScenarioLoader.LoadMonsters(scenarioBytes);
        Items = Wiz7ScenarioLoader.LoadItems(scenarioBytes);
        Messages = Wiz7MessageLoader.Load(path);
        Portraits = Wiz7VgaLoader.LoadAllPortraits(path);

        if (musicPlayer != null)
        {
            musicPlayer.SetGameDataPath(path);
        }

        IsLoaded = true;
        Debug.Log($"[Wiz7GameDataManager] Loaded {Maps.Count} maps, {Monsters.Count} monsters, {Items.Count} items, {Portraits.Length} portraits.");
    }

    public Sprite[] GetMonsterSprites(int monsterId)
    {
        if (!IsLoaded || monsterId < 0 || monsterId >= Monsters.Count)
            return System.Array.Empty<Sprite>();

        int picIdx = Monsters[monsterId].spriteIndex;
        return (picIdx >= 0) ? Wiz7PicLoader.LoadMonsterSprites(gameDataPath, picIdx) : System.Array.Empty<Sprite>();
    }

    public AudioClip GetSoundEffect(int soundIndex)
    {
        return IsLoaded ? Wiz7SoundLoader.LoadSound(gameDataPath, soundIndex) : null;
    }
}
