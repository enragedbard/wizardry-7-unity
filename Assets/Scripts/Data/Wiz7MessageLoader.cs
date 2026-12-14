using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public class Wiz7MessageLoader
{
    private struct MsgHeaderEntry
    {
        public ushort msgId;
        public ushort subCount;
        public uint dbsOffset; // Note: stored in 2-byte/4-byte units depending on offset
    }

    private readonly Dictionary<int, List<string>> messages = new Dictionary<int, List<string>>();

    public static Wiz7MessageLoader Load(string gameDataPath)
    {
        string hdrPath = Path.Combine(gameDataPath, "MSG.HDR");
        string dbsPath = Path.Combine(gameDataPath, "MSG.DBS");
        if (!File.Exists(hdrPath) || !File.Exists(dbsPath))
        {
            Debug.LogError($"[Wiz7MessageLoader] Missing MSG.HDR or MSG.DBS in: {gameDataPath}");
            return null;
        }

        byte[] hdr = File.ReadAllBytes(hdrPath);
        byte[] dbs = File.ReadAllBytes(dbsPath);

        int entryCount = BitConverter.ToUInt16(hdr, 0);
        int treeOffset = 2 + entryCount * 6;
        int nodeCount = (hdr.Length - treeOffset) / 2;

        short[] tree = new short[nodeCount];
        for (int n = 0; n < nodeCount; n++)
        {
            tree[n] = BitConverter.ToInt16(hdr, treeOffset + n * 2);
        }

        var loader = new Wiz7MessageLoader();
        for (int i = 0; i < entryCount; i++)
        {
            int off = 2 + i * 6;
            ushort msgId = BitConverter.ToUInt16(hdr, off);
            ushort subCount = BitConverter.ToUInt16(hdr, off + 2);
            // Offset in MSG.DBS is stored as (offset >> 2) in uint16 units (since MSG.DBS is 262,144 bytes = 65536 * 4)
            int dbsPos = BitConverter.ToUInt16(hdr, off + 4) * 4;

            var lines = new List<string>(subCount);
            for (int s = 0; s < subCount; s++)
            {
                if (dbsPos + 2 > dbs.Length) break;
                int uncompLen = dbs[dbsPos];
                int compLen = dbs[dbsPos + 1];
                dbsPos += 2;

                if (dbsPos + compLen > dbs.Length) break;
                string decoded = DecodeHuffmanString(dbs, dbsPos, compLen, uncompLen, tree);
                lines.Add(decoded);
                dbsPos += compLen;
            }

            loader.messages[msgId] = lines;
        }

        return loader;
    }

    public IReadOnlyList<string> GetMessage(int msgId)
    {
        return messages.TryGetValue(msgId, out var list) ? list : Array.Empty<string>();
    }

    public string GetMessageJoined(int msgId, string separator = "\n")
    {
        return messages.TryGetValue(msgId, out var list) ? string.Join(separator, list) : string.Empty;
    }

    private static string DecodeHuffmanString(byte[] buf, int start, int compLen, int uncompLen, short[] tree)
    {
        if (tree.Length == 0 || uncompLen == 0) return string.Empty;

        var bytesOut = new byte[uncompLen];
        int outIdx = 0;
        int root = tree.Length - 2; // Root pair sits at top of the tree array
        int node = root;

        for (int b = 0; b < compLen && outIdx < uncompLen; b++)
        {
            byte curByte = buf[start + b];
            for (int bit = 7; bit >= 0 && outIdx < uncompLen; bit--)
            {
                int dir = (curByte >> bit) & 1;
                int nextIdx = node + dir;
                if (nextIdx < 0 || nextIdx >= tree.Length)
                {
                    node = root;
                    continue;
                }

                short val = tree[nextIdx];
                if (val <= 0)
                {
                    // Leaf node: negated ASCII character code
                    bytesOut[outIdx++] = (byte)(-val);
                    node = root;
                }
                else
                {
                    // Internal branch index
                    node = val;
                }
            }
        }

        return Encoding.ASCII.GetString(bytesOut, 0, outIdx);
    }
}
