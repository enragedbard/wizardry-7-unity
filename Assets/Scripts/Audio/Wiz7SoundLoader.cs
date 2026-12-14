using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class Wiz7SoundLoader
{
    // Standard DOS Sound Blaster 8-bit mono PCM sample rate (11025 Hz; adjustable per clip if needed)
    public const int DefaultSampleRate = 11025;

    private static readonly Dictionary<int, AudioClip> Cache = new Dictionary<int, AudioClip>();

    /// <summary>
    /// Loads SOUND01.SND .. SOUND63.SND directly from the user's Wizardry 7 gamedata folder into a Unity AudioClip.
    /// (Note: SOUND00.SND is an AdLib/PC Speaker lookup table, not digitized PCM.)
    /// </summary>
    public static AudioClip LoadSound(string gameDataPath, int soundIndex, int sampleRate = DefaultSampleRate)
    {
        if (soundIndex <= 0)
            return null;

        if (Cache.TryGetValue(soundIndex, out AudioClip cached) && cached != null)
            return cached;

        string filePath = Path.Combine(gameDataPath, $"SOUND{soundIndex:D2}.SND");
        if (!File.Exists(filePath))
        {
            Debug.LogWarning($"[Wiz7SoundLoader] Missing sound file: {filePath}");
            return null;
        }

        byte[] raw = File.ReadAllBytes(filePath);
        if (raw.Length == 0)
            return null;

        // Convert 8-bit unsigned PCM (0..255, center 128) to normalized float (-1.0f..1.0f)
        float[] samples = new float[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            samples[i] = (raw[i] - 128) / 128f;
        }

        AudioClip clip = AudioClip.Create($"SOUND{soundIndex:D2}", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);

        Cache[soundIndex] = clip;
        return clip;
    }

    public static void ClearCache()
    {
        foreach (var clip in Cache.Values)
        {
            if (clip != null)
                Object.Destroy(clip);
        }
        Cache.Clear();
    }
}
