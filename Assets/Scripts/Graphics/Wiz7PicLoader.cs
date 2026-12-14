using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class Wiz7PicLoader
{
    /// <summary>
    /// Loads MON00.PIC .. MON84.PIC (RLE-compressed, 24-byte frame records, MSB-first bitmasks, index 255 = transparent)
    /// directly into Unity Sprite frames.
    /// </summary>
    public static Sprite[] LoadMonsterSprites(string gameDataPath, int monsterIndex, float pixelsPerUnit = 16f)
    {
        Color32[] palette = Wiz7Palette.LoadPalette(gameDataPath);
        if (palette == null) return Array.Empty<Sprite>();

        string picPath = Path.Combine(gameDataPath, $"MON{monsterIndex:D2}.PIC");
        if (!File.Exists(picPath)) return Array.Empty<Sprite>();

        byte[] dec = DecodeRle(File.ReadAllBytes(picPath));
        if (dec.Length < 2) return Array.Empty<Sprite>();

        int headerSize = BitConverter.ToUInt16(dec, 0);
        if (headerSize > dec.Length) return Array.Empty<Sprite>();

        var sprites = new List<Sprite>();
        int recordCount = headerSize / 24;

        for (int k = 0; k < recordCount; k++)
        {
            int recOff = k * 24;
            if (recOff + 24 > dec.Length) break;

            int offset = BitConverter.ToUInt16(dec, recOff);
            int wt = dec[recOff + 2];
            int ht = dec[recOff + 3];
            if (wt == 0 || ht == 0) continue;

            byte[] mask = new byte[20];
            Array.Copy(dec, recOff + 4, mask, 0, 20);

            Sprite spr = DecodeSparseFrameToSprite(
                dec, offset, wt, ht, mask, palette,
                msbFirst: true, transparentIndex: 255,
                name: $"MON{monsterIndex:D2}_frame{k:D2}",
                pixelsPerUnit: pixelsPerUnit,
                prevCanvas: null, out _);

            if (spr != null) sprites.Add(spr);
        }

        return sprites.ToArray();
    }

    /// <summary>
    /// Loads VIDEO01.PIC .. VIDEO15.PIC (uncompressed, (w1*16+w0)+4 descriptors, LSB-first bitmasks,
    /// delta-composited across matching dimensions) directly into Unity Sprite frames.
    /// </summary>
    public static Sprite[] LoadCutsceneSprites(string gameDataPath, int videoIndex, float pixelsPerUnit = 16f)
    {
        Color32[] palette = Wiz7Palette.LoadPalette(gameDataPath);
        if (palette == null) return Array.Empty<Sprite>();

        string picPath = Path.Combine(gameDataPath, $"VIDEO{videoIndex:D2}.PIC");
        if (!File.Exists(picPath)) return Array.Empty<Sprite>();

        byte[] b = File.ReadAllBytes(picPath);
        if (b.Length < 6) return Array.Empty<Sprite>();

        int nFrames = BitConverter.ToUInt16(b, 4);
        var sprites = new List<Sprite>();
        int prevW = -1, prevH = -1;
        byte[] prevCanvas = null;

        for (int i = 0; i < nFrames; i++)
        {
            int entryOff = 6 + i * 4;
            if (entryOff + 4 > b.Length) break;

            int w0 = BitConverter.ToUInt16(b, entryOff);
            int w1 = BitConverter.ToUInt16(b, entryOff + 2);
            int desc = (w1 * 16 + w0) + 4;
            if (desc + 4 > b.Length) continue;

            int localOff = BitConverter.ToUInt16(b, desc);
            int wt = b[desc + 2];
            int ht = b[desc + 3];
            if (wt == 0 || ht == 0 || desc + localOff > b.Length) continue;

            int maskLen = Mathf.Max(0, localOff - 4);
            byte[] mask = new byte[maskLen];
            Array.Copy(b, desc + 4, mask, 0, maskLen);

            int W = wt * 8, H = ht * 8;
            byte[] baseCanvas = (prevW == W && prevH == H) ? prevCanvas : null;

            Sprite spr = DecodeSparseFrameToSprite(
                b, desc + localOff, wt, ht, mask, palette,
                msbFirst: false, transparentIndex: 255,
                name: $"VIDEO{videoIndex:D2}_frame{i:D2}",
                pixelsPerUnit: pixelsPerUnit,
                prevCanvas: baseCanvas, out byte[] updatedCanvas);

            if (spr != null)
            {
                sprites.Add(spr);
                prevW = W;
                prevH = H;
                prevCanvas = updatedCanvas;
            }
        }

        return sprites.ToArray();
    }

    private static Sprite DecodeSparseFrameToSprite(
        byte[] buf, int tileDataOffset, int wt, int ht, byte[] mask, Color32[] palette,
        bool msbFirst, byte transparentIndex, string name, float pixelsPerUnit,
        byte[] prevCanvas, out byte[] outCanvas)
    {
        int W = wt * 8;
        int H = ht * 8;
        int numTiles = wt * ht;

        byte[] canvas = new byte[W * H];
        if (prevCanvas != null && prevCanvas.Length == canvas.Length)
            Array.Copy(prevCanvas, canvas, canvas.Length);
        else
            Array.Fill(canvas, transparentIndex);

        int cur = tileDataOffset;
        for (int tIdx = 0; tIdx < numTiles; tIdx++)
        {
            int byteIdx = tIdx >> 3;
            if (byteIdx >= mask.Length) break;

            int bitIdx = msbFirst ? (7 - (tIdx & 7)) : (tIdx & 7);
            bool present = ((mask[byteIdx] >> bitIdx) & 1) != 0;
            if (!present) continue;
            if (cur + 64 > buf.Length) break;

            int tx = tIdx % wt;
            int ty = tIdx / wt;

            for (int r = 0; r < 8; r++)
            {
                int dstRow = (ty * 8 + r) * W + tx * 8;
                int srcRow = cur + r * 8;
                for (int c = 0; c < 8; c++)
                {
                    byte v = buf[srcRow + c];
                    if (v != transparentIndex)
                        canvas[dstRow + c] = v;
                }
            }
            cur += 64;
        }

        outCanvas = canvas;

        // Unity Texture2D expects bottom-to-top rows, whereas PIC rows are top-to-bottom
        Color32[] pixels = new Color32[W * H];
        for (int y = 0; y < H; y++)
        {
            int srcY = H - 1 - y;
            for (int x = 0; x < W; x++)
            {
                byte idx = canvas[srcY * W + x];
                pixels[y * W + x] = (idx == transparentIndex)
                    ? new Color32(0, 0, 0, 0)
                    : palette[idx];
            }
        }

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };
        tex.SetPixels32(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), pixelsPerUnit);
    }

    private static byte[] DecodeRle(byte[] src)
    {
        var outBuf = new List<byte>(src.Length * 2);
        int i = 0;
        while (i < src.Length)
        {
            sbyte ctrl = unchecked((sbyte)src[i++]);
            if (ctrl < 0)
            {
                int count = -ctrl;
                if (i >= src.Length) break;
                byte val = src[i++];
                for (int k = 0; k < count; k++) outBuf.Add(val);
            }
            else if (ctrl > 0)
            {
                int count = ctrl;
                for (int k = 0; k < count && i < src.Length; k++) outBuf.Add(src[i++]);
            }
        }
        return outBuf.ToArray();
    }
}
