using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

// Unified resolver for action metadata and sprite frame paths across desktop cat, preview stage and gallery.
// Priority: custom override frames -> custom action frames -> active 2D model pack clip frames -> model base_coat -> current coat.
// Cache is snapshot-based: rebuilds only when CustomAssetStore.ChangeStamp increments (never per-frame disk IO).
internal static class AssetResolver
{
    private static readonly Dictionary<string, ClipDef> builtinSnapshot = new Dictionary<string, ClipDef>();
    private static bool snapshotTaken = false;
    private static int appliedStamp = -1;

    private static readonly Dictionary<string, CustomActionItem> ovMap = new Dictionary<string, CustomActionItem>();
    private static readonly Dictionary<string, CustomActionItem> newMap = new Dictionary<string, CustomActionItem>();
    private static CustomModelItem cachedActiveModel = null;
    private static readonly Dictionary<string, List<string>> builtinDirCache = new Dictionary<string, List<string>>();
    private static int dirCacheStamp = -1;

    public static int AssetStamp { get { return CustomAssetStore.ChangeStamp; } }

    public static void Init()
    {
        EnsureBuiltinSnapshot();
        RefreshCacheIfNeeded(true);
    }

    private static void EnsureBuiltinSnapshot()
    {
        if (snapshotTaken) return;
        builtinSnapshot.Clear();
        foreach (KeyValuePair<string, ClipDef> kv in Clips.All)
            builtinSnapshot[kv.Key] = CloneDef(kv.Value);
        snapshotTaken = true;
    }

    public static ClipDef CloneDef(ClipDef s)
    {
        return new ClipDef(s.Name, s.Count, s.Duration, s.Loop, s.NDirs, s.Speed, s.Next);
    }

    private static void RefreshCacheIfNeeded(bool force)
    {
        EnsureBuiltinSnapshot();
        int stamp = CustomAssetStore.ChangeStamp;
        if (!force && stamp == appliedStamp) return;

        ovMap.Clear(); newMap.Clear();
        try
        {
            foreach (CustomActionItem a in CustomAssetStore.Instance.GetCustomActions())
            {
                if (!a.Enabled) continue;
                if (a.Mode == "override" && builtinSnapshot.ContainsKey(a.TargetClip)) ovMap[a.TargetClip] = a;
                else if (a.Mode == "new") newMap[a.Id] = a;
            }
            cachedActiveModel = CustomAssetStore.Instance.GetActiveModel();
        }
        catch { cachedActiveModel = null; }

        // 1) Restore builtin Clips.All entries to pristine snapshot values
        List<string> toRemove = new List<string>();
        foreach (KeyValuePair<string, ClipDef> kv in Clips.All)
            if (!builtinSnapshot.ContainsKey(kv.Key)) toRemove.Add(kv.Key);
        foreach (string k in toRemove) Clips.All.Remove(k);

        foreach (KeyValuePair<string, ClipDef> kv in builtinSnapshot)
            Clips.All[kv.Key] = CloneDef(kv.Value);

        // 2) Apply overrides to built-in clips (keep builtin NDirs so turning angles remain unchanged)
        foreach (KeyValuePair<string, CustomActionItem> kv in ovMap)
        {
            ClipDef cd = Clips.All[kv.Key];
            CustomActionItem a = kv.Value;
            cd.Count = Math.Max(1, a.Count);
            cd.Duration = Math.Max(0.05, a.Duration);
            cd.Loop = a.Loop;
            if (!string.IsNullOrEmpty(a.NextClip) && Clips.All.ContainsKey(a.NextClip)) cd.Next = a.NextClip;
        }

        // 3) Apply active model pack clip overrides (Count / Duration / Loop) on non-overridden built-in clips
        if (cachedActiveModel != null)
        {
            foreach (ModelEntryItem e in cachedActiveModel.Entries)
            {
                if (!e.HasCustomFrames || !Clips.All.ContainsKey(e.Clip) || ovMap.ContainsKey(e.Clip)) continue;
                ClipDef cd = Clips.All[e.Clip];
                cd.Count = Math.Max(1, e.FrameCount);
                cd.Duration = Math.Max(0.05, e.Duration);
                cd.Loop = e.Loop;
            }
        }

        // 4) Register custom "new" actions into Clips.All
        foreach (KeyValuePair<string, CustomActionItem> kv in newMap)
        {
            CustomActionItem a = kv.Value;
            string nextStr = (!string.IsNullOrEmpty(a.NextClip) && Clips.All.ContainsKey(a.NextClip)) ? a.NextClip : "idle";
            ClipDef nc = new ClipDef(a.Id, Math.Max(1, a.Count), Math.Max(0.05, a.Duration), a.Loop, a.NDirs == 8 ? 8 : 4, Math.Max(0.05, a.Speed), nextStr);
            Clips.All[a.Id] = nc;
        }

        appliedStamp = stamp;
        if (dirCacheStamp != stamp) { builtinDirCache.Clear(); dirCacheStamp = stamp; }
    }

    public static bool IsCustomNewAction(string clip)
    {
        RefreshCacheIfNeeded(false);
        return newMap.ContainsKey(clip);
    }

    public static CustomActionItem GetCustomNewAction(string clip)
    {
        RefreshCacheIfNeeded(false);
        CustomActionItem a; return newMap.TryGetValue(clip, out a) ? a : null;
    }

    public static CustomModelItem GetActiveModel()
    {
        RefreshCacheIfNeeded(false);
        return cachedActiveModel;
    }

    public static bool HasCustomVisualOverride(string clip)
    {
        RefreshCacheIfNeeded(false);
        if (ovMap.ContainsKey(clip) || newMap.ContainsKey(clip)) return true;
        if (cachedActiveModel != null)
        {
            foreach (ModelEntryItem e in cachedActiveModel.Entries)
                if (e.Clip == clip && e.HasCustomFrames) return true;
        }
        return false;
    }

    // Whether ActionFx procedural branch ("drag") should run for this clip right now.
    public static bool IsProceduralActive(string clip, string framesDir, string coat)
    {
        if (!ActionFx.IsProcedural(clip)) return false;
        if (HasCustomVisualOverride(clip)) return false; // user supplied real frames for drag
        return true;
    }

    public static string ResolveEffectiveCoat(string preferredCoat)
    {
        CustomModelItem m = GetActiveModel();
        if (m != null && !string.IsNullOrEmpty(m.BaseCoat)) return m.BaseCoat;
        return preferredCoat;
    }

    public static bool CustomActionOverrideExists(string targetClip) { return FindOverride(targetClip) != null; }
    public static void RefreshNow() { RefreshCacheIfNeeded(true); }

    public static CustomActionItem FindOverride(string targetClip)
    {
        RefreshCacheIfNeeded(false);
        CustomActionItem a; return ovMap.TryGetValue(targetClip, out a) ? a : null;
    }

    // Main frame path resolver. `dir8` is the direction index computed by PetMain's ResolveDir8(cur.NDirs).
    public static List<string> ResolveFramePaths(string framesDir, string coat, string clip, int dir8, ClipDef def)
    {
        RefreshCacheIfNeeded(false);
        int targetCount = Math.Max(1, def != null ? def.Count : 16);
        List<string> outp;
        CustomActionItem ca;
        if (newMap.TryGetValue(clip, out ca))
        {
            outp = CustomAssetStore.Instance.GetActionFramePaths(ca, dir8);
            if (outp.Count > 0) return FitPathsToCount(outp, targetCount);
        }
        if (ovMap.TryGetValue(clip, out ca))
        {
            outp = CustomAssetStore.Instance.GetActionFramePaths(ca, dir8);
            if (outp.Count > 0) return FitPathsToCount(outp, targetCount);
        }
        if (cachedActiveModel != null)
        {
            outp = CustomAssetStore.Instance.GetModelFramePaths(cachedActiveModel, clip, dir8);
            if (outp.Count > 0) return FitPathsToCount(outp, targetCount);
            string baseCoat = cachedActiveModel.BaseCoat;
            List<string> baseP = BuiltinPaths(framesDir, baseCoat, clip, dir8, def);
            return FitPathsToCount(baseP, targetCount);
        }
        return FitPathsToCount(BuiltinPaths(framesDir, coat, clip, dir8, def), targetCount);
    }

    private static List<string> FitPathsToCount(List<string> paths, int count)
    {
        if (paths.Count == count) return paths;
        List<string> outp = new List<string>(count);
        for (int i = 0; i < count; i++)
        {
            int pi = count <= 1 ? 0 : (int)Math.Round(i * (paths.Count - 1.0) / (count - 1.0));
            if (pi >= paths.Count) pi = paths.Count - 1;
            outp.Add(paths[pi]);
        }
        return outp;
    }

    public static List<string> BuiltinPaths(string framesDir, string coat, string clip, int dir8, ClipDef def)
    {
        List<string> outp = new List<string>();
        int n = Math.Max(1, def != null ? def.Count : 1);
        int d = (def != null && def.NDirs == 4) ? (dir8 & ~1) : dir8;
        string dirPath = Path.Combine(framesDir, coat);
        bool proc = ActionFx.IsProcedural(clip);
        for (int i = 0; i < n; i++)
        {
            string fp = proc
                ? ActionFx.BaseFramePath(framesDir, coat, clip, i, n, dir8)
                : Path.Combine(dirPath, string.Format("{0}_{1}_{2}.png", clip, d, i));
            outp.Add(fp);
        }
        return outp;
    }

    // Custom head ellipse override (in 300x300 frame coordinates) if user explicitly set positive values.
    public static bool TryGetManualHeadBox(string clip, out float cx, out float cy, out float rx, out float ry)
    {
        cx = cy = rx = ry = -1f;
        RefreshCacheIfNeeded(false);
        CustomActionItem a = null;
        if (newMap.TryGetValue(clip, out a) || ovMap.TryGetValue(clip, out a)) { }
        else a = null;
        if (a != null && a.HeadRx > 4 && a.HeadRy > 4 && a.HeadX >= 0 && a.HeadY >= 0)
        {
            cx = (float)a.HeadX; cy = (float)a.HeadY; rx = (float)a.HeadRx; ry = (float)a.HeadRy;
            return true;
        }
        return false;
    }

    // Reset runtime Clips.All back to built-in (used on app shutdown so next non-custom instance is clean).
    public static void ResetOverridesForTest()
    {
        EnsureBuiltinSnapshot();
        foreach (string k in new List<string>(Clips.All.Keys)) if (!builtinSnapshot.ContainsKey(k)) Clips.All.Remove(k);
        foreach (KeyValuePair<string, ClipDef> kv in builtinSnapshot) Clips.All[kv.Key] = CloneDef(kv.Value);
    }
}
