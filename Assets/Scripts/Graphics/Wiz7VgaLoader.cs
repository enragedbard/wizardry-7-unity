using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class Wiz7VgaLoader
{
    /// <summary>
    /// Loads a 320x200 full-screen .VGA image (64,000 bytes) into a Unity Texture2D.
    /// </summary>
    public static Texture2D LoadFullScreen(string gameDataPath, string vgaFileName)
    {
        Color32[] palette = Wiz7Palette.LoadPalette(gameDataPath);
        if (palette == null) return null;

        string path = Path.Combine(gameDataPath, vgaFileName);
        if (!File.Exists(path)) return null;

        byte[] data = File.ReadAllBytes(path);
        if (data.Length != 64000)
        {
            Debug.LogWarning($"[Wiz7VgaLoader] {vgaFileName} is {data.Length} bytes (expected 64000 for 320x200 screen).");
            return null;
        }

        return IndexedToTexture(data, 0, 320, 200, palette, transparentIndex: -1, name: Path.GetFileNameWithoutExtension(vgaFileName));
    }

    /// <summary>
    /// Loads all 33 character portraits (26x30 = 780 bytes each) from PORTDATA.VGA into Unity Sprites.
    /// </summary>
    public static Sprite[] LoadAllPortraits(string gameDataPath, float pixelsPerUnit = 16f)
    {
        Color32[] palette = Wiz7Palette.LoadPalette(gameDataPath);
        if (palette == null) return Array.Empty<Sprite>();

        string path = Path.Combine(gameDataPath, "PORTDATA.VGA");
        if (!File.Exists(path)) return Array.Empty<Sprite>();

        byte[] data = File.ReadAllBytes(path);
        const int w = 26, h = 30, tileBytes = w * h;
        int count = data.Length / tileBytes;

        var sprites = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            Texture2D tex = IndexedToTexture(data, i * tileBytes, w, h, palette, transparentIndex: -1, name: $"portrait_{i:D2}");
            sprites[i] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }

        return sprites;
    }

    /// <summary>
    /// Loads any of the 9 *DATA.VGA wall/environment tilesets (BASEDATA.VGA, MAZEDATA.VGA, etc.) into Unity Sprites.
    /// </summary>
    public static Sprite[] LoadTileset(string gameDataPath, string vgaFileName, float pixelsPerUnit = 16f)
    {
        Color32[] palette = Wiz7Palette.LoadPalette(gameDataPath);
        if (palette == null) return Array.Empty<Sprite>();

        string path = Path.Combine(gameDataPath, vgaFileName);
        if (!File.Exists(path)) return Array.Empty<Sprite>();

        byte[] b = File.ReadAllBytes(path);
        if (b.Length < 4) return Array.Empty<Sprite>();

        int count = BitConverter.ToUInt16(b, 0);
        var dims = new (int w, int h)[count];
        int totalPxBytes = 0;

        for (int i = 0; i < count; i++)
        {
            int descOff = 4 + i * 6;
            if (descOff + 6 > b.Length) break;
            int w = b[descOff + 4] * 8;
            int h = b[descOff + 5];
            dims[i] = (w, h);
            totalPxBytes += w * h;
        }

        int cur = b.Length - totalPxBytes;
        if (cur < 0) return Array.Empty<Sprite>();

        var sprites = new List<Sprite>(count);
        string prefix = Path.GetFileNameWithoutExtension(vgaFileName);

        for (int i = 0; i < count; i++)
        {
            var (w, h) = dims[i];
            int sz = w * h;
            if (w > 0 && h > 0 && cur + sz <= b.Length)
            {
                Texture2D tex = IndexedToTexture(b, cur, w, h, palette, transparentIndex: 255, name: $"{prefix}_tile_{i:D3}");
                sprites.Add(Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), pixelsPerUnit));
            }
            cur += sz;
        }

        return sprites.ToArray();
    }

    private static Texture2D IndexedToTexture(byte[] buf, int offset, int w, int h, Color32[] palette, int transparentIndex, string name)
    {
        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            int srcY = h - 1 - y; // Flip top-to-bottom DOS rows into bottom-to-top Unity Texture2D rows
            int srcRow = offset + srcY * w;
            int dstRow = y * w;
            for (int x = 0; x < w; x++)
            {
                byte idx = buf[srcRow + x];
                pixels[dstRow + x] = (idx == transparentIndex)
                    ? new Color32(0, 0, 0, 0)
                    : palette[idx];
            }
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}
