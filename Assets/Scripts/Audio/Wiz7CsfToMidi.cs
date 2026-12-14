using System;
using System.Collections.Generic;
using System.IO;

public static class Wiz7CsfToMidi
{
    private static readonly Dictionary<int, int> Mt32ToGm = new Dictionary<int, int>
    {
        { 5, 5 },   // Elec Piano 2
        { 25, 25 }, // Steel Guitar
        { 27, 27 }, // Clean Guitar
        { 32, 46 }, // Plucked/Harp -> GM Orchestral Harp
        { 38, 38 }, // Synth Bass 1
        { 49, 49 }, // String Ensemble 2
        { 50, 48 }, // Synth Strings -> GM String Ensemble 1
        { 71, 71 }, // Clarinet
        { 90, 89 }, // Warm/Poly Pad -> GM Warm Pad
        { 91, 91 }  // Choir Pad
    };

    public static byte[] ConvertToMidiBytes(string csfPath, string pblPath)
    {
        byte[] csf = File.ReadAllBytes(csfPath);
        byte[] pbl = File.Exists(pblPath) ? File.ReadAllBytes(pblPath) : null;
        return ConvertToMidiBytes(csf, pbl);
    }

    public static byte[] ConvertToMidiBytes(byte[] csf, byte[] pbl)
    {
        const ushort tpqn = 96;          // 384 ticks per 4/4 measure
        const uint tempoUs = 500000;     // 120 BPM

        using (var track = new MemoryStream())
        {
            // Tempo meta-event (0xFF 0x51 0x03) at delta 0
            track.Write(new byte[] { 0x00, 0xFF, 0x51, 0x03,
                (byte)((tempoUs >> 16) & 0xFF),
                (byte)((tempoUs >> 8) & 0xFF),
                (byte)(tempoUs & 0xFF) }, 0, 7);

            // 4/4 Time Signature meta-event
            track.Write(new byte[] { 0x00, 0xFF, 0x58, 0x04, 0x04, 0x02, 0x18, 0x08 }, 0, 8);

            uint pendingDelta = 0;
            int i = 0;

            while (i < csf.Length)
            {
                byte cmd = csf[i];
                int hi = cmd & 0xF0;
                int ch = cmd & 0x0F;
                int midiCh = (ch == 9) ? 10 : ch; // Avoid GM percussion channel 9

                if (cmd == 0xFE && i + 2 < csf.Length)
                {
                    ushort delay = (ushort)(csf[i + 1] | (csf[i + 2] << 8));
                    pendingDelta += delay;
                    i += 3;
                }
                else if (cmd == 0xFF)
                {
                    break;
                }
                else if (hi == 0x40 && i + 1 < csf.Length)
                {
                    int patchIdx = csf[i + 1];
                    int rawProg = (pbl != null && patchIdx < pbl.Length)
                        ? (pbl[patchIdx] & 0x7F)
                        : (patchIdx & 0x7F);
                    int gmProg = Mt32ToGm.TryGetValue(rawProg, out int mapped) ? mapped : rawProg;

                    WriteVlq(track, pendingDelta);
                    track.WriteByte((byte)(0xC0 | midiCh));
                    track.WriteByte((byte)gmProg);
                    pendingDelta = 0;
                    i += 2;
                }
                else if (hi == 0x10 && i + 2 < csf.Length)
                {
                    byte note = (byte)(csf[i + 1] & 0x7F);
                    byte vel = (byte)(csf[i + 2] & 0x7F);

                    WriteVlq(track, pendingDelta);
                    track.WriteByte((byte)(0x90 | midiCh));
                    track.WriteByte(note);
                    track.WriteByte(vel);
                    pendingDelta = 0;
                    i += 3;
                }
                else if (hi == 0x00 && i + 2 < csf.Length)
                {
                    byte note = (byte)(csf[i + 1] & 0x7F);
                    byte vel = (byte)(csf[i + 2] & 0x7F);

                    WriteVlq(track, pendingDelta);
                    track.WriteByte((byte)(0x80 | midiCh));
                    track.WriteByte(note);
                    track.WriteByte(vel);
                    pendingDelta = 0;
                    i += 3;
                }
                else
                {
                    break;
                }
            }

            // End of Track
            WriteVlq(track, pendingDelta);
            track.Write(new byte[] { 0xFF, 0x2F, 0x00 }, 0, 3);

            byte[] trackBytes = track.ToArray();
            using (var smf = new MemoryStream())
            {
                // MThd header (Format 0, 1 track, 96 TPQN)
                smf.Write(new byte[] { (byte)'M', (byte)'T', (byte)'h', (byte)'d' }, 0, 4);
                WriteBe32(smf, 6);
                WriteBe16(smf, 0);
                WriteBe16(smf, 1);
                WriteBe16(smf, tpqn);

                // MTrk chunk
                smf.Write(new byte[] { (byte)'M', (byte)'T', (byte)'r', (byte)'k' }, 0, 4);
                WriteBe32(smf, (uint)trackBytes.Length);
                smf.Write(trackBytes, 0, trackBytes.Length);

                return smf.ToArray();
            }
        }
    }

    private static void WriteVlq(Stream s, uint val)
    {
        var stack = new Stack<byte>();
        stack.Push((byte)(val & 0x7F));
        val >>= 7;
        while (val > 0)
        {
            stack.Push((byte)((val & 0x7F) | 0x80));
            val >>= 7;
        }
        while (stack.Count > 0)
            s.WriteByte(stack.Pop());
    }

    private static void WriteBe16(Stream s, ushort val)
    {
        s.WriteByte((byte)((val >> 8) & 0xFF));
        s.WriteByte((byte)(val & 0xFF));
    }

    private static void WriteBe32(Stream s, uint val)
    {
        s.WriteByte((byte)((val >> 24) & 0xFF));
        s.WriteByte((byte)((val >> 16) & 0xFF));
        s.WriteByte((byte)((val >> 8) & 0xFF));
        s.WriteByte((byte)(val & 0xFF));
    }
}
