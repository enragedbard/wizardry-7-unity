using System.IO;
using UnityEngine;

public static class Wiz7Palette
{
    private static Color32[] cachedPalette;

    /// <summary>
    /// Loads PALETTE.DEF (768 bytes = 256 RGB triples in 0..63 VGA range) and scales to 0..255 Color32[256].
    /// </summary>
    public static Color32[] LoadPalette(string gameDataPath)
    {
        if (cachedPalette != null)
            return cachedPalette;

        string palPath = Path.Combine(gameDataPath, "PALETTE.DEF");
        if (!File.Exists(palPath))
        {
            Debug.LogError($"[Wiz7Palette] Missing PALETTE.DEF at: {palPath}");
            return null;
        }

        byte[] raw = File.ReadAllBytes(palPath);
        if (raw.Length < 768)
        {
            Debug.LogError($"[Wiz7Palette] Invalid PALETTE.DEF size: {raw.Length} bytes (expected 768)");
            return null;
        }

        Color32[] colors = new Color32[256];
        for (int i = 0; i < 256; i++)
        {
            int o = i * 3;
            byte r = (byte)Mathf.Min(255, raw[o] * 4);
            byte g = (byte)Mathf.Min(255, raw[o + 1] * 4);
            byte b = (byte)Mathf.Min(255, raw[o + 2] * 4);
            colors[i] = new Color32(r, g, b, 255);
        }

        cachedPalette = colors;
        return colors;
    }

    public static void ClearCache()
    {
        cachedPalette = null;
    }
}
