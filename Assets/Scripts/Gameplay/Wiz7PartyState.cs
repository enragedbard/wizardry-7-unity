using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Wiz7Character
{
    public string name;
    public string race;
    public string profession;
    public int portraitIndex;
    public int level;
    public int currentHp;
    public int maxHp;
    public int currentStamina;
    public int maxStamina;
    public int currentMp;
    public int maxMp;
    public int ac;
    public int gold;
}

public class Wiz7PartyState : MonoBehaviour
{
    public static Wiz7PartyState Instance { get; private set; }

    public List<Wiz7Character> Members { get; private set; } = new List<Wiz7Character>(6);
    public int SelectedMemberIndex { get; set; } = 0;
    public List<string> MessageLog { get; private set; } = new List<string>(64);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InitializeDefaultParty();
    }

    public void InitializeDefaultParty()
    {
        Members.Clear();
        Members.Add(new Wiz7Character { name = "RODNEY", race = "HUMAN", profession = "FIGHTER", portraitIndex = 0, level = 1, currentHp = 18, maxHp = 18, currentStamina = 16, maxStamina = 16, currentMp = 0, maxMp = 0, ac = 6, gold = 150 });
        Members.Add(new Wiz7Character { name = "VALERIA", race = "ELF", profession = "VALKYRIE", portraitIndex = 7, level = 1, currentHp = 15, maxHp = 15, currentStamina = 15, maxStamina = 15, currentMp = 4, maxMp = 4, ac = 7, gold = 120 });
        Members.Add(new Wiz7Character { name = "KENJI", race = "HUMAN", profession = "SAMURAI", portraitIndex = 3, level = 1, currentHp = 16, maxHp = 16, currentStamina = 15, maxStamina = 15, currentMp = 4, maxMp = 4, ac = 7, gold = 110 });
        Members.Add(new Wiz7Character { name = "THORIN", race = "DWARF", profession = "PRIEST", portraitIndex = 12, level = 1, currentHp = 14, maxHp = 14, currentStamina = 14, maxStamina = 14, currentMp = 8, maxMp = 8, ac = 8, gold = 100 });
        Members.Add(new Wiz7Character { name = "LYRA", race = "FAERIE", profession = "NINJA", portraitIndex = 19, level = 1, currentHp = 11, maxHp = 11, currentStamina = 13, maxStamina = 13, currentMp = 6, maxMp = 6, ac = 5, gold = 95 });
        Members.Add(new Wiz7Character { name = "ZOLTAN", race = "GNOME", profession = "MAGE", portraitIndex = 24, level = 1, currentHp = 10, maxHp = 10, currentStamina = 12, maxStamina = 12, currentMp = 10, maxMp = 10, ac = 10, gold = 130 });

        MessageLog.Clear();
        AddLog("Welcome to Guardia, Crusaders of the Dark Savant!");
        AddLog("Use WASD/Arrows to move, E/Space to open doors.");
    }

    public void AddLog(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        MessageLog.Add(line);
        if (MessageLog.Count > 40)
            MessageLog.RemoveAt(0);
    }
}
