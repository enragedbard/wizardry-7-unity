using System;
using System.IO;
using MeltySynth;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Wiz7MusicPlayer : MonoBehaviour
{
    [Header("SoundFont & Game Data Paths")]
    [Tooltip("Filename inside Assets/StreamingAssets/ (e.g., TimGM6mb.sf2 or GeneralUser_GS.sf2)")]
    [SerializeField] private string soundFontFileName = "TimGM6mb.sf2";

    [Tooltip("Path to the user's local Wizardry 7 gamedata folder")]
    [SerializeField] private string wizardry7GameDataPath = "";

    [Header("Playback Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.8f;
    [SerializeField] private bool loopTrack = true;

    private Synthesizer synthesizer;
    private MidiFileSequencer sequencer;
    private int sampleRate;
    private bool isInitialized;
    private readonly object audioLock = new object();

    private void Awake()
    {
        sampleRate = AudioSettings.outputSampleRate;

        // Ensure AudioSource is active so Unity invokes OnAudioFilterRead
        var audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D stereo music

        InitializeSynth();
    }

    public void InitializeSynth()
    {
        string sf2Path = Path.Combine(Application.streamingAssetsPath, soundFontFileName);
        if (!File.Exists(sf2Path))
        {
            Debug.LogError($"[Wiz7MusicPlayer] SoundFont not found at: {sf2Path}");
            return;
        }

        lock (audioLock)
        {
            synthesizer = new Synthesizer(sf2Path, sampleRate);
            sequencer = new MidiFileSequencer(synthesizer);
            isInitialized = true;
        }
    }

    public void SetGameDataPath(string path)
    {
        wizardry7GameDataPath = path;
    }

    /// <summary>
    /// Loads and plays SCORE00..SCORE05 directly from the user's Wizardry 7 gamedata folder.
    /// </summary>
    public void PlayScore(int scoreIndex)
    {
        if (!isInitialized)
        {
            InitializeSynth();
            if (!isInitialized) return;
        }

        string stem = $"SCORE{scoreIndex:D2}";
        string csfPath = Path.Combine(wizardry7GameDataPath, $"{stem}.CSF");
        string pblPath = Path.Combine(wizardry7GameDataPath, $"{stem}.PBL");

        if (!File.Exists(csfPath))
        {
            Debug.LogError($"[Wiz7MusicPlayer] Missing score file: {csfPath}");
            return;
        }

        byte[] midiBytes = Wiz7CsfToMidi.ConvertToMidiBytes(csfPath, pblPath);
        using (var ms = new MemoryStream(midiBytes))
        {
            var midiFile = new MidiFile(ms);
            lock (audioLock)
            {
                sequencer.Play(midiFile, loopTrack);
            }
        }

        var source = GetComponent<AudioSource>();
        if (!source.isPlaying)
        {
            source.Play();
        }
    }

    public void StopMusic()
    {
        lock (audioLock)
        {
            sequencer?.Stop();
        }
    }

    public void SetVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (!isInitialized || sequencer == null)
        {
            Array.Clear(data, 0, data.Length);
            return;
        }

        lock (audioLock)
        {
            // MeltySynth renders interleaved stereo (2 channels)
            if (channels == 2)
            {
                sequencer.RenderInterleaved(data);
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] *= musicVolume;
                }
            }
            else
            {
                int frameCount = data.Length / channels;
                float[] stereoBuffer = new float[frameCount * 2];
                sequencer.RenderInterleaved(stereoBuffer);

                for (int f = 0; f < frameCount; f++)
                {
                    float mono = (stereoBuffer[f * 2] + stereoBuffer[f * 2 + 1]) * 0.5f * musicVolume;
                    for (int c = 0; c < channels; c++)
                    {
                        data[f * channels + c] = mono;
                    }
                }
            }
        }
    }
}
