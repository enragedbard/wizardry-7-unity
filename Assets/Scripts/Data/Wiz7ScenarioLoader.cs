using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class Wiz7ScenarioLoader
{
    // Exact verified grid_offset table for all 32 maps from maps_32.json
    private static readonly int[] MapGridOffsets =
    {
        0x00AC40, 0x00B710, 0x00C1E0, 0x00CCB0, 0x00D780, 0x00E250, 0x00ED20, 0x00F7F0,
        0x0102C0, 0x010D90, 0x011860, 0x012330, 0x012E00, 0x0138D0, 0x0143A0, 0x014E70,
        0x015940, 0x016410, 0x016EE0, 0x0179B0, 0x018480, 0x018F50, 0x019A20, 0x01A4F0,
        0x01AFC0, 0x01BA90, 0x01C560, 0x01D030, 0x01DB00, 0x01E5D0, 0x01F0A0, 0x01FB70
    };

    public static List<Wiz7Map> LoadAllMaps(byte[] scenarioBytes)
    {
        var maps = new List<Wiz7Map>(MapGridOffsets.Length);
        for (int id = 0; id < MapGridOffsets.Length; id++)
        {
            int baseOffset = MapGridOffsets[id] - 0x60;
            if (baseOffset + 0x200 > scenarioBytes.Length) break;
            maps.Add(LoadMapAtBase(scenarioBytes, id, $"Map_{id:D2}", baseOffset));
        }
        return maps;
    }

    public static Wiz7Map LoadMapAtBase(byte[] scenarioBytes, int mapId, string mapName, int baseOffset)
    {
        var map = new Wiz7Map
        {
            id = mapId,
            name = mapName,
            baseOffset = baseOffset
        };

        // 1. Decode 12 block origins (+0x1E0 X, +0x1EC Y)
        for (int b = 0; b < 12; b++)
        {
            int ox = scenarioBytes[baseOffset + 0x1E0 + b];
            int oy = scenarioBytes[baseOffset + 0x1EC + b];
            map.blockOrigins[b] = new Vector2Int(ox, oy);
        }

        // 2. Decode 2-bit wall planes: Plane A (South) at +0x60, Plane B (East) at +0x120
        byte[,,] aVals = new byte[12, 8, 8];
        byte[,,] bVals = new byte[12, 8, 8];
        int aStart = baseOffset + 0x60;
        int bStart = baseOffset + 0x120;

        for (int block = 0; block < 12; block++)
        {
            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    int idx = (block << 6) + (row << 3) + col;
                    int shift = (idx & 3) * 2;
                    aVals[block, row, col] = (byte)((scenarioBytes[aStart + (idx >> 2)] >> shift) & 0x03);
                    bVals[block, row, col] = (byte)((scenarioBytes[bStart + (idx >> 2)] >> shift) & 0x03);
                }
            }
        }

        // 3. Build world cells with resolved North/South/East/West edges
        for (int b = 0; b < 12; b++)
        {
            Vector2Int orig = map.blockOrigins[b];
            if (orig.x == 0 && orig.y == 0) continue;

            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    int wx = orig.x + col;
                    int wy = orig.y + row;
                    var pos = new Vector2Int(wx, wy);

                    byte sVal = aVals[b, row, col];
                    byte eVal = bVals[b, row, col];
                    byte nVal = ResolveNeighborEdge(map.blockOrigins, aVals, bVals, wx, wy - 1, b, isNorth: true);
                    byte wVal = ResolveNeighborEdge(map.blockOrigins, aVals, bVals, wx - 1, wy, b, isNorth: false);

                    map.cells[pos] = new Wiz7MapCell
                    {
                        x = wx,
                        y = wy,
                        blockId = b,
                        south = (Wiz7EdgeType)sVal,
                        east = (Wiz7EdgeType)eVal,
                        north = (Wiz7EdgeType)nVal,
                        west = (Wiz7EdgeType)wVal,
                        feature = Wiz7FeatureType.None
                    };
                }
            }
        }

        return map;
    }

    private static byte ResolveNeighborEdge(
        Vector2Int[] origins, byte[,,] aVals, byte[,,] bVals,
        int wx, int wy, int preferBlock, bool isNorth)
    {
        Vector2Int pref = origins[preferBlock];
        if (pref.x <= wx && wx <= pref.x + 7 && pref.y <= wy && wy <= pref.y + 7)
        {
            int rr = wy - pref.y;
            int rc = wx - pref.x;
            return isNorth ? aVals[preferBlock, rr, rc] : bVals[preferBlock, rr, rc];
        }

        for (int b = 0; b < 12; b++)
        {
            Vector2Int o = origins[b];
            if (o.x == 0 && o.y == 0) continue;
            if (o.x <= wx && wx <= o.x + 7 && o.y <= wy && wy <= o.y + 7)
            {
                int rr = wy - o.y;
                int rc = wx - o.x;
                return isNorth ? aVals[b, rr, rc] : bVals[b, rr, rc];
            }
        }

        return (byte)Wiz7EdgeType.Wall;
    }

    public static List<Wiz7Monster> LoadMonsters(byte[] scenarioBytes)
    {
        var list = new List<Wiz7Monster>(250);
        for (int id = 0; id < 250; id++)
        {
            int off = 0x037040 + id * 0xE8;
            if (off + 0xE8 > scenarioBytes.Length) break;

            string name = ReadFixedAscii(scenarioBytes, off, 16);
            byte bE5 = scenarioBytes[off + 0xE5];
            byte bE6 = scenarioBytes[off + 0xE6];
            int picIdx = (bE5 == 0xFF) ? bE6 : bE5;

            list.Add(new Wiz7Monster
            {
                id = id,
                name = name,
                spriteIndex = (picIdx < 85) ? picIdx : -1
            });
        }
        return list;
    }

    public static List<Wiz7Item> LoadItems(byte[] scenarioBytes, int itemCount = 450)
    {
        var list = new List<Wiz7Item>(itemCount);
        for (int id = 0; id < itemCount; id++)
        {
            int off = 0x000380 + id * 0x48;
            if (off + 0x48 > scenarioBytes.Length) break;

            string rawName = ReadFixedAscii(scenarioBytes, off, 16);
            if (string.IsNullOrWhiteSpace(rawName)) continue;

            ushort gold = BitConverter.ToUInt16(scenarioBytes, off + 22);
            list.Add(new Wiz7Item
            {
                id = id,
                rawName = rawName,
                displayName = rawName.Replace("/", " ").Trim(),
                goldValue = gold
            });
        }
        return list;
    }

    private static string ReadFixedAscii(byte[] buf, int offset, int maxLen)
    {
        int end = offset;
        while (end < offset + maxLen && buf[end] != 0)
            end++;
        return Encoding.ASCII.GetString(buf, offset, end - offset).Trim();
    }
}
