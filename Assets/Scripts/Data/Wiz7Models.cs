using System;
using System.Collections.Generic;
using UnityEngine;

public enum Wiz7EdgeType : byte
{
    Open = 0,
    Passage = 1,
    Wall = 2,
    Door = 3
}

public enum Wiz7FeatureType : byte
{
    None = 0x0,
    StairsUp = 0x1,
    StairsDown = 0x2,
    Sconce = 0x3,
    Fountain = 0x4,
    SecretButton = 0x5,
    PressurePlate = 0x6,
    Portcullis = 0x7,
    Shackles = 0x8,
    Niche = 0x9,
    Special0A = 0xA,
    Special0B = 0xB,
    Special0C = 0xC,
    Special0D = 0xD,
    Special0E = 0xE,
    Special0F = 0xF
}

[Serializable]
public class Wiz7MapCell
{
    public int x;
    public int y;
    public int blockId;
    public Wiz7EdgeType north;
    public Wiz7EdgeType south;
    public Wiz7EdgeType east;
    public Wiz7EdgeType west;
    public Wiz7FeatureType feature;
}

[Serializable]
public class Wiz7Map
{
    public int id;
    public string name;
    public int baseOffset;
    public Vector2Int[] blockOrigins = new Vector2Int[12];
    public Dictionary<Vector2Int, Wiz7MapCell> cells = new Dictionary<Vector2Int, Wiz7MapCell>();
}

[Serializable]
public class Wiz7Monster
{
    public int id;
    public string name;
    public int spriteIndex; // 0..84 for MON00..MON84.PIC, or -1 if none
}

[Serializable]
public class Wiz7Item
{
    public int id;
    public string rawName;
    public string displayName;
    public ushort goldValue;
}
