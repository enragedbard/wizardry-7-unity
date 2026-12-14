using System;
using System.Collections.Generic;
using UnityEngine;

public enum Wiz7Action
{
    MoveForward,
    MoveBackward,
    StrafeLeft,
    StrafeRight,
    TurnLeft,
    TurnRight,
    Interact,
    CampMenu,
    MapScreen
}

[Serializable]
public class Wiz7KeyBinding
{
    public Wiz7Action action;
    public KeyCode primary;
    public KeyCode secondary;
}

public class Wiz7InputManager : MonoBehaviour
{
    public static Wiz7InputManager Instance { get; private set; }

    private const string PrefPrefix = "Wiz7_Keybind_";

    [Header("Default Control Bindings")]
    [SerializeField]
    private List<Wiz7KeyBinding> bindings = new List<Wiz7KeyBinding>
    {
        new Wiz7KeyBinding { action = Wiz7Action.MoveForward,  primary = KeyCode.W,     secondary = KeyCode.UpArrow },
        new Wiz7KeyBinding { action = Wiz7Action.MoveBackward, primary = KeyCode.S,     secondary = KeyCode.DownArrow },
        new Wiz7KeyBinding { action = Wiz7Action.StrafeLeft,   primary = KeyCode.A,     secondary = KeyCode.None },
        new Wiz7KeyBinding { action = Wiz7Action.StrafeRight,  primary = KeyCode.D,     secondary = KeyCode.None },
        new Wiz7KeyBinding { action = Wiz7Action.TurnLeft,     primary = KeyCode.Q,     secondary = KeyCode.LeftArrow },
        new Wiz7KeyBinding { action = Wiz7Action.TurnRight,    primary = KeyCode.E,     secondary = KeyCode.RightArrow },
        new Wiz7KeyBinding { action = Wiz7Action.Interact,     primary = KeyCode.Space, secondary = KeyCode.Return },
        new Wiz7KeyBinding { action = Wiz7Action.CampMenu,     primary = KeyCode.C,     secondary = KeyCode.Escape },
        new Wiz7KeyBinding { action = Wiz7Action.MapScreen,    primary = KeyCode.M,     secondary = KeyCode.Tab }
    };

    private readonly Dictionary<Wiz7Action, Wiz7KeyBinding> lookup = new Dictionary<Wiz7Action, Wiz7KeyBinding>();

    private Wiz7Action? listeningAction;
    private bool listeningSecondary;
    private Action<KeyCode> onRebindComplete;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        RebuildLookup();
        LoadSavedBindings();
    }

    private void RebuildLookup()
    {
        lookup.Clear();
        foreach (var b in bindings)
        {
            lookup[b.action] = b;
        }
    }

    public bool GetActionDown(Wiz7Action action)
    {
        if (listeningAction.HasValue) return false;
        if (!lookup.TryGetValue(action, out var b)) return false;

        return (b.primary != KeyCode.None && Input.GetKeyDown(b.primary))
            || (b.secondary != KeyCode.None && Input.GetKeyDown(b.secondary));
    }

    public bool GetActionHeld(Wiz7Action action)
    {
        if (listeningAction.HasValue) return false;
        if (!lookup.TryGetValue(action, out var b)) return false;

        return (b.primary != KeyCode.None && Input.GetKey(b.primary))
            || (b.secondary != KeyCode.None && Input.GetKey(b.secondary));
    }

    public Wiz7KeyBinding GetBinding(Wiz7Action action)
    {
        return lookup.TryGetValue(action, out var b) ? b : null;
    }

    public void SetBinding(Wiz7Action action, KeyCode newKey, bool isSecondary = false)
    {
        if (!lookup.TryGetValue(action, out var b)) return;

        if (isSecondary)
            b.secondary = newKey;
        else
            b.primary = newKey;

        SaveBinding(b);
    }

    /// <summary>
    /// Call from your future Options Menu UI button to capture the next pressed key.
    /// </summary>
    public void StartRebind(Wiz7Action action, bool isSecondary, Action<KeyCode> onComplete)
    {
        listeningAction = action;
        listeningSecondary = isSecondary;
        onRebindComplete = onComplete;
    }

    public void ResetToDefaults()
    {
        foreach (var b in bindings)
        {
            PlayerPrefs.DeleteKey($"{PrefPrefix}{b.action}_P");
            PlayerPrefs.DeleteKey($"{PrefPrefix}{b.action}_S");
        }
        PlayerPrefs.Save();
    }

    private void Update()
    {
        if (!listeningAction.HasValue || !Input.anyKeyDown)
            return;

        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            if (key == KeyCode.None || key >= KeyCode.JoystickButton0)
                continue;

            if (Input.GetKeyDown(key))
            {
                Wiz7Action target = listeningAction.Value;
                listeningAction = null;

                // Escape cancels rebind without overwriting
                if (key != KeyCode.Escape)
                {
                    SetBinding(target, key, listeningSecondary);
                }

                var callback = onRebindComplete;
                onRebindComplete = null;
                callback?.Invoke(key);
                break;
            }
        }
    }

    private void SaveBinding(Wiz7KeyBinding b)
    {
        PlayerPrefs.SetInt($"{PrefPrefix}{b.action}_P", (int)b.primary);
        PlayerPrefs.SetInt($"{PrefPrefix}{b.action}_S", (int)b.secondary);
        PlayerPrefs.Save();
    }

    private void LoadSavedBindings()
    {
        foreach (var b in bindings)
        {
            string pKey = $"{PrefPrefix}{b.action}_P";
            string sKey = $"{PrefPrefix}{b.action}_S";

            if (PlayerPrefs.HasKey(pKey))
                b.primary = (KeyCode)PlayerPrefs.GetInt(pKey);
            if (PlayerPrefs.HasKey(sKey))
                b.secondary = (KeyCode)PlayerPrefs.GetInt(sKey);
        }
    }
}
