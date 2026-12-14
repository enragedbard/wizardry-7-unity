using System.IO;
using UnityEngine;

public static class Wiz7PortraitLoader
{
    public const int PortraitWidth = 26;
    public const int PortraitHeight = 30;
    public const int BytesPerPortrait = PortraitWidth * PortraitHeight; // 780

    private static Texture2D[] cachedPortraits;

    public static Texture2D[] LoadPortraits(string gameDataPath)
    {
        if (cachedPortraits != null)
            return cachedPortraits;

        string portPath = Path.Combine(gameDataPath, "PORTDATA.VGA");
        string palPath = Path.Combine(gameDataPath, "PALETTE.DEF");

        if (!File.Exists(portPath) || !File.Exists(palPath))
        {
            Debug.LogWarning($"[Wiz7PortraitLoader] Missing PORTDATA.VGA or PALETTE.DEF in {gameDataPath}");
            return System.Array.Empty<Texture2D>();
        }

        byte[] palRaw = File.ReadAllBytes(palPath);
        Color32[] palette = new Color32[256];
        for (int i = 0; i < 256 && i * 3 + 2 < palRaw.Length; i++)
        {
            byte r = (byte)Mathf.Min(255, palRaw[i * 3] * 4);
            byte g = (byte)Mathf.Min(255, palRaw[i * 3 + 1] * 4);
            byte b = (byte)Mathf.Min(255, palRaw[i * 3 + 2] * 4);
            palette[i] = new Color32(r, g, b, 255);
        }

        byte[] pdata = File.ReadAllBytes(portPath);
        int count = pdata.Length / BytesPerPortrait;
        cachedPortraits = new Texture2D[count];

        for (int idx = 0; idx < count; idx++)
        {
            var tex = new Texture2D(PortraitWidth, PortraitHeight, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[BytesPerPortrait];
            int srcBase = idx * BytesPerPortrait;

            // Flip Y so row 0 in DOS memory becomes the top row in Unity Texture2D
            for (int y = 0; y < PortraitHeight; y++)
            {
                int srcRow = (PortraitHeight - 1 - y) * PortraitWidth;
                int dstRow = y * PortraitWidth;
                for (int x = 0; x < PortraitWidth; x++)
                {
                    byte palIdx = pdata[srcBase + srcRow + x];
                    pixels[dstRow + x] = palette[palIdx];
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            cachedPortraits[idx] = tex;
        }

        Debug.Log($"[Wiz7PortraitLoader] Decoded {count} portraits (26x30) from PORTDATA.VGA.");
        return cachedPortraits;
    }
}
