using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;

// Original Cat Cursor cat sound playback with persistent streams & rotating SoundPlayer pool.
// Credit & inspiration: Cat Cursor by Bitan Paul (https://www.catcursor.space/).
internal class PetAudio
{
    private readonly string dir;
    private readonly SoundPlayer[] pool = new SoundPlayer[6];
    private int poolIdx = 0;
    private readonly Dictionary<string, List<MemoryStream>> streamCache = new Dictionary<string, List<MemoryStream>>();
    private readonly Dictionary<string, int> lastPlayTick = new Dictionary<string, int>();
    private bool disposed = false;

    internal bool Enabled = true;
    internal bool MuteForTest = false;
    private readonly Dictionary<string, SoundPlayer> namedPlayers = new Dictionary<string, SoundPlayer>();
    private readonly Dictionary<string, int> slotLastTick = new Dictionary<string, int>();

    internal PetAudio(string soundsDir)
    {
        dir = soundsDir;
        for (int i = 0; i < pool.Length; i++) pool[i] = new SoundPlayer();
    }

    // ---------------- 14-slot custom sound routing ----------------

    internal bool PlaySlot(string slotKey, double loud01, int minGapMs)
    {
        return PlaySlotInternal(slotKey, loud01, minGapMs, false);
    }

    internal bool PreviewSlot(string slotKey)
    {
        return PlaySlotInternal(slotKey, 1.0, 60, true);
    }

    private bool PlaySlotInternal(string slotKey, double loud01, int minGapMs, bool isPreview)
    {
        if (disposed || MuteForTest) return false;
        if (!isPreview && !Enabled) return false;
        if (string.IsNullOrEmpty(slotKey)) return false;
        int now = Environment.TickCount, last;
        if (slotLastTick.TryGetValue(slotKey, out last) && unchecked(now - last) >= 0 && unchecked(now - last) < Math.Max(40, minGapMs)) return false;
        slotLastTick[slotKey] = now;

        try
        {
            CustomAssetStore store = CustomAssetStore.Instance;
            string customPath = store.GetCustomSoundPath(slotKey);
            if (!string.IsNullOrEmpty(customPath) && File.Exists(customPath))
            {
                SoundSlotInfo info = store.GetSoundSlot(slotKey);
                int vol = Math.Max(30, Math.Min(200, info.VolumePct));
                int mciVol = (int)Math.Min(1000, vol * 10 * Math.Max(0.3, Math.Min(1.2, loud01)));
                CustomMci.PlayAsync(customPath, mciVol, "slot_" + slotKey, 3);
                return true;
            }
        }
        catch { }

        switch (slotKey)
        {
            case "meow":
                if (isPreview) { PlayNamedDefault("meow1"); return true; }
                PlayRandomMeow(Math.Max(0.4, loud01), false); return true;
            case "pat":
                if (isPreview) { PlayNamedDefault("pat"); return true; }
                PlayPat(); return true;
            case "pats":
                if (isPreview) { PlayNamedDefault("pats"); return true; }
                Play("pats", loud01, minGapMs); return true;
            case "purr":
                if (isPreview) { PlayNamedDefault("purr"); return true; }
                PlayPurr(); return true;
            case "roll":
                if (isPreview) { PlayNamedDefault("roll"); return true; }
                PlayRoll(); return true;
            case "fall":
                if (isPreview) { PlayNamedDefault("fall"); return true; }
                PlayFall(); return true;
            case "laowu_one":
                PlayNamedDefault("laowu_one"); return true;
            case "laowu_battle":
                PlayNamedDefault("laowu_battle"); return true;
            case "portal_open":
                PlayNamedDefault("portal_open"); return true;
            case "portal_close":
                PlayNamedDefault("portal_close"); return true;
        }
        return false;
    }

    private void PlayNamedDefault(string name)
    {
        try
        {
            SoundPlayer sp;
            if (!namedPlayers.TryGetValue(name, out sp))
            {
                string fp = Path.Combine(dir, name + ".wav");
                if (!File.Exists(fp)) return;
                sp = new SoundPlayer(new MemoryStream(File.ReadAllBytes(fp)));
                sp.Load();
                namedPlayers[name] = sp;
            }
            sp.Stop(); sp.Play();
        }
        catch { }
    }

    private List<MemoryStream> GetVariants(string name)
    {
        List<MemoryStream> list;
        if (streamCache.TryGetValue(name, out list)) return list;
        list = new List<MemoryStream>();
        streamCache[name] = list;
        string fp = Path.Combine(dir, name + ".wav");
        if (!File.Exists(fp)) return list;
        try
        {
            int rate;
            short[] pcm = ReadWavPcm16(File.ReadAllBytes(fp), out rate);
            if (pcm == null || pcm.Length == 0 || rate <= 0) return list;
            double[] gains = new double[] { 0.28, 0.50, 0.78, 1.0 };
            for (int gi = 0; gi < gains.Length; gi++)
            {
                byte[] wavBytes = BuildWavPcm16(pcm, rate, gains[gi]);
                MemoryStream ms = new MemoryStream();
                ms.Write(wavBytes, 0, wavBytes.Length);
                ms.Position = 0;
                list.Add(ms);
            }
        }
        catch { }
        return list;
    }

    internal void Play(string name, double loud01, int minGapMs)
    {
        if (disposed || !Enabled || MuteForTest) return;
        try
        {
            int now = Environment.TickCount;
            int last;
            if (lastPlayTick.TryGetValue(name, out last) && unchecked(now - last) >= 0 && unchecked(now - last) < minGapMs) return;
            List<MemoryStream> vars = GetVariants(name);
            if (vars.Count == 0) return;
            double v = loud01 < 0.0 ? 0.0 : (loud01 > 1.0 ? 1.0 : loud01);
            int bi = v < 0.4 ? 0 : (v < 0.65 ? 1 : (v < 0.88 ? 2 : 3));
            if (bi >= vars.Count) bi = vars.Count - 1;
            SoundPlayer sp = pool[poolIdx];
            poolIdx = (poolIdx + 1) % pool.Length;
            try { sp.Stop(); } catch { }
            sp.Stream = vars[bi];
            sp.Play();
            lastPlayTick[name] = now;
        }
        catch { }
    }

    internal void PlayRandomMeow(double loud01, bool shortMew)
    {
        if (shortMew || loud01 < 0.32)
        {
            int pick = (Environment.TickCount / 97) % 2;
            Play(pick == 0 ? "mew1" : "mew2", Math.Max(0.3, loud01), 220);
        }
        else
        {
            int pick = (Environment.TickCount / 131) % 4;
            Play("meow" + (pick + 1), loud01, 300);
        }
    }

    internal void PlayPat() { Play((Environment.TickCount / 61) % 2 == 0 ? "pat" : "pats", 0.75, 90); }
    internal void PlayPurr() { Play("purr", 0.9, 1400); }
    internal void PlayRoll() { Play("roll", 0.85, 520); }
    internal void PlayFall() { Play("fall", 0.9, 2200); }

    private static short[] ReadWavPcm16(byte[] b, out int sampleRate)
    {
        sampleRate = 22050;
        if (b == null || b.Length < 44) return null;
        int pos = 12;
        int dataOff = -1, dataLen = 0;
        short bits = 16, ch = 1, fmt = 1;
        while (pos + 8 <= b.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(b, pos, 4);
            int sz = BitConverter.ToInt32(b, pos + 4);
            int body = pos + 8;
            if (body + sz > b.Length) sz = b.Length - body;
            if (id == "fmt " && sz >= 16)
            {
                fmt = BitConverter.ToInt16(b, body);
                ch = BitConverter.ToInt16(b, body + 2);
                sampleRate = BitConverter.ToInt32(b, body + 4);
                bits = BitConverter.ToInt16(b, body + 14);
            }
            else if (id == "data")
            {
                dataOff = body; dataLen = sz; break;
            }
            pos = body + sz + (sz % 2);
        }
        if (dataOff < 0 || fmt != 1 || bits != 16 || ch != 1) return null;
        int n = dataLen / 2;
        short[] outp = new short[n];
        for (int i = 0; i < n; i++) outp[i] = BitConverter.ToInt16(b, dataOff + i * 2);
        return outp;
    }

    private static byte[] BuildWavPcm16(short[] pcm, int rate, double gain)
    {
        int n = pcm.Length;
        byte[] outb = new byte[44 + n * 2];
        Action<int, string> ws = delegate(int off, string str) { for (int i = 0; i < str.Length; i++) outb[off + i] = (byte)str[i]; };
        ws(0, "RIFF"); Array.Copy(BitConverter.GetBytes(36 + n * 2), 0, outb, 4, 4); ws(8, "WAVE"); ws(12, "fmt ");
        Array.Copy(BitConverter.GetBytes(16), 0, outb, 16, 4);
        Array.Copy(BitConverter.GetBytes((short)1), 0, outb, 20, 2);
        Array.Copy(BitConverter.GetBytes((short)1), 0, outb, 22, 2);
        Array.Copy(BitConverter.GetBytes(rate), 0, outb, 24, 4);
        Array.Copy(BitConverter.GetBytes(rate * 2), 0, outb, 28, 4);
        Array.Copy(BitConverter.GetBytes((short)2), 0, outb, 32, 2);
        Array.Copy(BitConverter.GetBytes((short)16), 0, outb, 34, 2);
        ws(36, "data"); Array.Copy(BitConverter.GetBytes(n * 2), 0, outb, 40, 4);
        for (int i = 0; i < n; i++)
        {
            int v = (int)Math.Round(pcm[i] * gain);
            if (v > 32767) v = 32767; if (v < -32768) v = -32768;
            byte[] bb = BitConverter.GetBytes((short)v);
            outb[44 + i * 2] = bb[0]; outb[45 + i * 2] = bb[1];
        }
        return outb;
    }

    internal int TestCountLoadedAudio()
    {
        string[] names = new string[] { "meow1", "meow2", "meow3", "meow4", "mew1", "mew2", "pat", "pats", "fall", "purr", "roll" };
        int ok = 0;
        foreach (string n in names) if (GetVariants(n).Count == 4) ok++;
        return ok;
    }

    internal void Dispose()
    {
        if (disposed) return;
        disposed = true;
        foreach (SoundPlayer sp in pool) { try { sp.Stop(); sp.Dispose(); } catch { } }
        foreach (SoundPlayer sp in namedPlayers.Values) { try { sp.Stop(); sp.Dispose(); } catch { } }
        namedPlayers.Clear();
        foreach (List<MemoryStream> l in streamCache.Values) foreach (MemoryStream ms in l) { try { ms.Dispose(); } catch { } }
        streamCache.Clear();
    }
}

// Minimal Core Audio interop for master volume level / mute (no external assemblies).
internal static class SystemVolume
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorCom { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IntPtr endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, out IntPtr iface);
        int OpenPropertyStore(uint access, out IntPtr props);
        int GetId(out IntPtr id);
        int GetState(out uint state);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify([MarshalAs(UnmanagedType.Interface)] object notify);
        int UnregisterControlChangeNotify([MarshalAs(UnmanagedType.Interface)] object notify);
        int GetChannelCount(out uint count);
        int SetMasterVolumeLevel(float db, ref Guid ctx);
        int GetMasterVolumeLevel(out float db);
        int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        int GetMasterVolumeLevelScalar(out float level);
        int SetChannelVolumeLevel(uint ch, float db, ref Guid ctx);
        int GetChannelVolumeLevel(uint ch, out float db);
        int SetChannelVolumeLevelScalar(uint ch, float level, ref Guid ctx);
        int GetChannelVolumeLevelScalar(uint ch, out float level);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        int GetVolumeRange(out float minDb, out float maxDb, out float incDb);
        int VolumeStepUp(ref Guid ctx);
        int VolumeStepDown(ref Guid ctx);
        int QueryHardwareSupport(out uint mask);
        int GetVolumeStepInfo(out uint step, out uint count);
    }

    private static readonly Guid IID_AEV = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
    private static IMMDeviceEnumerator enm = null;
    private static IAudioEndpointVolume vol = null;

    private static bool Ensure()
    {
        if (vol != null) return true;
        IntPtr ep = IntPtr.Zero, paev = IntPtr.Zero;
        try
        {
            if (enm == null) enm = (IMMDeviceEnumerator)(new MMDeviceEnumeratorCom());
            if (enm.GetDefaultAudioEndpoint(0, 1, out ep) != 0 || ep == IntPtr.Zero) return false;
            IMMDevice dev = (IMMDevice)Marshal.GetObjectForIUnknown(ep);
            Guid iid = IID_AEV;
            int hr = dev.Activate(ref iid, 23, IntPtr.Zero, out paev);
            if (hr != 0 || paev == IntPtr.Zero) return false;
            vol = (IAudioEndpointVolume)Marshal.GetObjectForIUnknown(paev);
            return vol != null;
        }
        catch { return false; }
        finally
        {
            if (ep != IntPtr.Zero) Marshal.Release(ep);
            if (paev != IntPtr.Zero) Marshal.Release(paev);
        }
    }

    internal static bool TryGet(out float level01, out bool muted)
    {
        level01 = 0.75f; muted = false;
        try
        {
            if (!Ensure()) return false;
            float lv = 0.75f; bool mt = false;
            if (vol.GetMasterVolumeLevelScalar(out lv) != 0) { vol = null; return false; }
            vol.GetMute(out mt);
            level01 = lv < 0f ? 0f : (lv > 1f ? 1f : lv);
            muted = mt;
            return true;
        }
        catch { vol = null; return false; }
    }

    internal static bool TrySetLevel(float level01)
    {
        try
        {
            if (!Ensure()) return false;
            if (level01 < 0f) level01 = 0f; if (level01 > 1f) level01 = 1f;
            Guid empty = Guid.Empty;
            if (level01 > 0.001f) { vol.SetMute(false, ref empty); }
            int hr = vol.SetMasterVolumeLevelScalar(level01, ref empty);
            if (hr != 0) { vol = null; return false; }
            return true;
        }
        catch { vol = null; return false; }
    }
}
