using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// ---------------- Model classes (auto-properties so JavaScriptSerializer works cleanly) ----------------

internal sealed class CursorItem
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string NormalRel { get; set; }
    public string PressRel { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int HotX { get; set; }
    public int HotY { get; set; }
    public string Sha256 { get; set; }
    public long CreatedAt { get; set; }
}

internal sealed class SoundSlotInfo
{
    public string SlotKey { get; set; }
    public string CustomRel { get; set; }
    public string OrigName { get; set; }
    public bool IsMp3 { get; set; }
    public int VolumePct { get; set; }
    public int DurationMs { get; set; }
    public SoundSlotInfo() { VolumePct = 100; CustomRel = ""; OrigName = ""; }
}

internal sealed class CustomActionItem
{
    public string Id { get; set; }
    public string Mode { get; set; }          // "new" or "override"
    public string TargetClip { get; set; }    // for new: same as Id ("c_xxx"); for override: builtin clip key
    public string Title { get; set; }
    public int Count { get; set; }
    public double Duration { get; set; }
    public bool Loop { get; set; }
    public int NDirs { get; set; }            // 1 = single sequence for all dirs, 4, 8
    public double Speed { get; set; }
    public double Scale { get; set; }
    public string NextClip { get; set; }
    public string SoundRel { get; set; }      // relative to custom_library root
    public int TriggerHotkey { get; set; }    // encoded: (mods << 16) | vk; mods bit0 Alt, bit1 Ctrl, bit2 Shift, bit3 Win
    public string TriggerClick { get; set; }  // "none" / "middle" / "doublecat"
    public bool InRandomPool { get; set; }
    public int PoolWeight { get; set; }
    public double HeadX { get; set; }         // <=0 means auto-detect from alpha pixels
    public double HeadY { get; set; }
    public double HeadRx { get; set; }
    public double HeadRy { get; set; }
    public bool FlipLeft { get; set; }
    public string AssetDir { get; set; }      // relative dir under custom_library, e.g. "actions/<id>"
    public bool Enabled { get; set; }
    public long CreatedAt { get; set; }

    public CustomActionItem()
    {
        Mode = "new"; Title = "自定义动作"; Count = 12; Duration = 1.2; Loop = false; NDirs = 1;
        Speed = 1.0; Scale = 1.0; NextClip = "idle"; SoundRel = ""; TriggerHotkey = 0; TriggerClick = "none";
        InRandomPool = false; PoolWeight = 3; HeadX = -1; HeadY = -1; HeadRx = -1; HeadRy = -1;
        Enabled = true; FlipLeft = false;
    }

    public string ClipKey { get { return Mode == "override" ? TargetClip : Id; } }

    public CustomActionItem Clone()
    {
        CustomActionItem c = (CustomActionItem)this.MemberwiseClone();
        return c;
    }
}

internal sealed class ModelEntryItem
{
    public string ModelId { get; set; }
    public string Clip { get; set; }
    public int FrameCount { get; set; }
    public double Duration { get; set; }
    public bool Loop { get; set; }
    public int NDirs { get; set; }
    public double Scale { get; set; }
    public bool HasCustomFrames { get; set; }

    public ModelEntryItem() { Scale = 1.0; Duration = 1.0; NDirs = 1; Loop = true; HasCustomFrames = true; }
}

internal sealed class CustomModelItem
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string BaseCoat { get; set; }
    public string CoverRel { get; set; }
    public bool IsActive { get; set; }
    public long CreatedAt { get; set; }
    public List<ModelEntryItem> Entries { get; set; }
    public CustomModelItem() { BaseCoat = "white"; IsActive = false; Entries = new List<ModelEntryItem>(); }
}

internal sealed class ActionImportOptions
{
    public string Mode = "new";        // "new" or "override"
    public string TargetClip = "";     // required when Mode == "override"
    public string Title = "自定义动作";
    public string GifPath = null;
    public string[] PngPaths = null;   // single sequence (used when NDirs == 1)
    public string[][] DirPngPaths = null; // 4 or 8 sequences indexed by d (0,2,4,6 or 0..7) when NDirs is 4/8
    public int NDirs = 1;              // 1 / 4 / 8
    public bool FlipLeft = false;      // bake mirrored left sequences (dir 4 & 6) from dir 0 when NDirs == 1
    public double FrameMs = 0;         // 0 = use GIF delay or 80ms default
    public double Scale = 1.0;         // 0.5..1.6 relative to standard 205px cat body height
    public bool Loop = false;
    public string NextClip = "idle";
    public double HeadX = -1, HeadY = -1, HeadRx = -1, HeadRy = -1;
    public ActionImportOptions() { }
}

internal sealed class ModelClipImportOptions
{
    public string GifPath = null;
    public string[] PngPaths = null;
    public string[][] DirPngPaths = null; // optional per-direction sequences (indexed by d or compact 0..3 / 0..7)
    public int NDirs = 1;
    public bool FlipLeft = false;
    public double DurationSec = 0;     // <=0 auto from GIF delay * frame count or frames*0.08
    public double FrameMs = 0;
    public bool? LoopOverride = null;
    public double Scale = 1.0;
    public ModelClipImportOptions() { }
}

// ---------------- Store ----------------

internal sealed class CustomAssetStore
{
    public static readonly string[] BuiltinCoats = { "white", "black", "orange" };

    public sealed class SlotDef
    {
        public string Key, Name, Desc;
        public SlotDef(string k, string n, string d) { Key = k; Name = n; Desc = d; }
    }

    public static readonly SlotDef[] SlotDefs = new SlotDef[]
    {
        new SlotDef("meow",         "喵叫（长短随机）",   "喵叫动作、呼唤回应、随机卖萌"),
        new SlotDef("pat",          "单爪拍击",           "左键 / 右键拍爪回应"),
        new SlotDef("pats",         "双爪连拍",           "双爪同拍（中键或双拍模式）"),
        new SlotDef("purr",         "呼噜咕噜",           "开心转圈、摸肚皮满足、轻晃鼠标"),
        new SlotDef("roll",         "打滚翻滚",           "地上打滚、滚轮翻滚动作"),
        new SlotDef("fall",         "摔倒落地",           "猛晃鼠标转晕摔倒落地声"),
        new SlotDef("laowu_one",    "老吴单声叫",         "「试听老吴」与单声老吴互动"),
        new SlotDef("laowu_battle", "老吴互扇叫",         "传送门黑白猫互扇对骂声景"),
        new SlotDef("portal_open",  "传送门开启",         "传送门打开时的漩涡音效"),
        new SlotDef("portal_close", "传送门关闭",         "传送门关闭时的收尾音效"),
        new SlotDef("action_enter", "自定义动作默认音",   "自定义新动作未设专属音时的默认入场声"),
        new SlotDef("yarn_spawn",   "毛线球出现",         "放球时可选附加音（默认静音不吵人）"),
        new SlotDef("grab_meow",    "被拎起叫",           "抓起小猫瞬间可选附加音"),
        new SlotDef("drop_land",    "松手落地",           "松手放下小猫时可选附加音")
    };

    private static CustomAssetStore s_instance;
    private static readonly object s_instanceLock = new object();

    public static CustomAssetStore InitForDir(string baseDir)
    {
        lock (s_instanceLock)
        {
            if (s_instance == null || !string.Equals(s_instance.BaseDir, baseDir, StringComparison.OrdinalIgnoreCase))
                s_instance = new CustomAssetStore(baseDir);
            return s_instance;
        }
    }

    public static CustomAssetStore Instance
    {
        get
        {
            lock (s_instanceLock)
            {
                if (s_instance == null)
                    s_instance = new CustomAssetStore(AppDomain.CurrentDomain.BaseDirectory);
                return s_instance;
            }
        }
    }

    public readonly string BaseDir, RootDir, CursorsDir, SoundsDir, ActionsDir, ModelsDir;
    private readonly object syncRoot = new object();
    private SqliteDb db = null;
    private readonly string jsonPath;
    public bool UseSqlite { get; private set; }
    public string StorageModeText { get { return UseSqlite ? "SQLite 数据库（winsqlite3）" : "兼容文件存储（JSON）"; } }

    private List<CursorItem> cursors = new List<CursorItem>();
    private Dictionary<string, SoundSlotInfo> soundSlots = new Dictionary<string, SoundSlotInfo>();
    private List<CustomActionItem> actions = new List<CustomActionItem>();
    private List<CustomModelItem> models = new List<CustomModelItem>();
    private readonly Dictionary<string, SoundSlotInfo> lastSavedSlotsCache = new Dictionary<string, SoundSlotInfo>();

    private sealed class JsonSnapshot
    {
        public List<CursorItem> Cursors { get; set; }
        public List<SoundSlotInfo> SoundSlots { get; set; }
        public List<CustomActionItem> Actions { get; set; }
        public List<CustomModelItem> Models { get; set; }
        public JsonSnapshot() { Cursors = new List<CursorItem>(); SoundSlots = new List<SoundSlotInfo>(); Actions = new List<CustomActionItem>(); Models = new List<CustomModelItem>(); }
    }

    public CustomAssetStore(string baseDir)
    {
        BaseDir = baseDir;
        RootDir = Path.Combine(baseDir, "custom_library");
        CursorsDir = Path.Combine(RootDir, "cursors");
        SoundsDir = Path.Combine(RootDir, "sounds");
        ActionsDir = Path.Combine(RootDir, "actions");
        ModelsDir = Path.Combine(RootDir, "models");
        Directory.CreateDirectory(CursorsDir);
        Directory.CreateDirectory(SoundsDir);
        Directory.CreateDirectory(ActionsDir);
        Directory.CreateDirectory(ModelsDir);
        jsonPath = Path.Combine(RootDir, "asset_store.json");
        foreach (SlotDef sd in SlotDefs)
            soundSlots[sd.Key] = new SoundSlotInfo { SlotKey = sd.Key };

        if (SqliteDb.IsNativeAvailable())
        {
            try
            {
                db = new SqliteDb(Path.Combine(RootDir, "catcursor.db"));
                InitSchema();
                UseSqlite = true;
            }
            catch { UseSqlite = false; try { if (db != null) db.Dispose(); } catch { } db = null; }
        }
        LoadAll();
        SyncAssetStampFromDb();
    }

    public static int ChangeStamp = 1;
    private void SyncAssetStampFromDb() { if (ChangeStamp < 2) ChangeStamp = 2; }
    public static void NotifyAssetChanged() { Interlocked.Increment(ref ChangeStamp); }

    private void InitSchema()
    {
        db.ExecNonQuery("CREATE TABLE IF NOT EXISTS cursor_items (" +
            "id TEXT PRIMARY KEY, name TEXT NOT NULL, normal_rel TEXT NOT NULL, press_rel TEXT NOT NULL DEFAULT '', " +
            "width INTEGER NOT NULL DEFAULT 32, height INTEGER NOT NULL DEFAULT 32, hot_x INTEGER NOT NULL DEFAULT 0, hot_y INTEGER NOT NULL DEFAULT 0, " +
            "sha256 TEXT NOT NULL DEFAULT '', created_at INTEGER NOT NULL DEFAULT 0);");
        db.ExecNonQuery("CREATE INDEX IF NOT EXISTS idx_cursor_sha ON cursor_items(sha256);");
        db.ExecNonQuery("CREATE TABLE IF NOT EXISTS sound_slots (" +
            "slot_key TEXT PRIMARY KEY, custom_rel TEXT NOT NULL DEFAULT '', orig_name TEXT NOT NULL DEFAULT '', " +
            "is_mp3 INTEGER NOT NULL DEFAULT 0, volume_pct INTEGER NOT NULL DEFAULT 100, duration_ms INTEGER NOT NULL DEFAULT 0, updated_at INTEGER NOT NULL DEFAULT 0);");
        db.ExecNonQuery("CREATE TABLE IF NOT EXISTS custom_actions (" +
            "id TEXT PRIMARY KEY, mode TEXT NOT NULL DEFAULT 'new', target_clip TEXT NOT NULL DEFAULT '', title TEXT NOT NULL DEFAULT '', " +
            "count INTEGER NOT NULL DEFAULT 12, duration REAL NOT NULL DEFAULT 1.2, loop INTEGER NOT NULL DEFAULT 0, n_dirs INTEGER NOT NULL DEFAULT 1, " +
            "speed REAL NOT NULL DEFAULT 1.0, scale REAL NOT NULL DEFAULT 1.0, next_clip TEXT NOT NULL DEFAULT 'idle', sound_rel TEXT NOT NULL DEFAULT '', " +
            "trigger_hotkey INTEGER NOT NULL DEFAULT 0, trigger_click TEXT NOT NULL DEFAULT 'none', in_random_pool INTEGER NOT NULL DEFAULT 0, " +
            "pool_weight INTEGER NOT NULL DEFAULT 3, head_x REAL NOT NULL DEFAULT -1, head_y REAL NOT NULL DEFAULT -1, head_rx REAL NOT NULL DEFAULT -1, head_ry REAL NOT NULL DEFAULT -1, " +
            "asset_dir TEXT NOT NULL DEFAULT '', enabled INTEGER NOT NULL DEFAULT 1, created_at INTEGER NOT NULL DEFAULT 0, flip_left INTEGER NOT NULL DEFAULT 0);");
        // Migration for existing tables created before flip_left column:
        try { db.ExecNonQuery("ALTER TABLE custom_actions ADD COLUMN flip_left INTEGER NOT NULL DEFAULT 0;"); } catch { }
        db.ExecNonQuery("CREATE TABLE IF NOT EXISTS custom_models (" +
            "id TEXT PRIMARY KEY, name TEXT NOT NULL, base_coat TEXT NOT NULL DEFAULT 'white', cover_rel TEXT NOT NULL DEFAULT '', " +
            "manifest_json TEXT NOT NULL DEFAULT '', is_active INTEGER NOT NULL DEFAULT 0, created_at INTEGER NOT NULL DEFAULT 0);");
        db.ExecNonQuery("CREATE TABLE IF NOT EXISTS model_entries (" +
            "model_id TEXT NOT NULL, clip TEXT NOT NULL, frame_count INTEGER NOT NULL DEFAULT 16, duration REAL NOT NULL DEFAULT 1.0, " +
            "loop INTEGER NOT NULL DEFAULT 1, n_dirs INTEGER NOT NULL DEFAULT 1, scale REAL NOT NULL DEFAULT 1.0, has_custom_frames INTEGER NOT NULL DEFAULT 1, " +
            "PRIMARY KEY(model_id, clip));");
        db.ExecNonQuery("PRAGMA user_version=200;");
    }

    public void ReloadFromDisk()
    {
        lock (syncRoot) LoadAll();
    }

    private void LoadAll()
    {
        cursors.Clear(); actions.Clear(); models.Clear();
        foreach (SlotDef sd in SlotDefs) soundSlots[sd.Key] = new SoundSlotInfo { SlotKey = sd.Key };

        if (UseSqlite && db != null)
        {
            foreach (Dictionary<string, object> r in db.Query("SELECT * FROM cursor_items ORDER BY created_at DESC, rowid DESC"))
                cursors.Add(CursorFromRow(r));
            foreach (Dictionary<string, object> r in db.Query("SELECT * FROM sound_slots"))
            {
                string k = Str(r, "slot_key");
                if (string.IsNullOrEmpty(k)) continue;
                soundSlots[k] = new SoundSlotInfo
                {
                    SlotKey = k, CustomRel = Str(r, "custom_rel"), OrigName = Str(r, "orig_name"),
                    IsMp3 = Int(r, "is_mp3") != 0, VolumePct = Int(r, "volume_pct"), DurationMs = Int(r, "duration_ms")
                };
                if (soundSlots[k].VolumePct < 30) soundSlots[k].VolumePct = 100;
            }
            foreach (Dictionary<string, object> r in db.Query("SELECT * FROM custom_actions ORDER BY created_at ASC, rowid ASC"))
                actions.Add(ActionFromRow(r));
            foreach (Dictionary<string, object> r in db.Query("SELECT * FROM custom_models ORDER BY created_at ASC, rowid ASC"))
            {
                CustomModelItem m = new CustomModelItem
                {
                    Id = Str(r, "id"), Name = Str(r, "name"), BaseCoat = Str(r, "base_coat"),
                    CoverRel = Str(r, "cover_rel"), IsActive = Int(r, "is_active") != 0, CreatedAt = LongVal(r, "created_at")
                };
                foreach (Dictionary<string, object> er in db.Query("SELECT * FROM model_entries WHERE model_id=@p0", m.Id))
                    m.Entries.Add(EntryFromRow(er));
                models.Add(m);
            }
        }
        else
        {
            try
            {
                if (File.Exists(jsonPath))
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = 16 * 1024 * 1024;
                    JsonSnapshot snap = ser.Deserialize<JsonSnapshot>(File.ReadAllText(jsonPath, Encoding.UTF8));
                    if (snap != null)
                    {
                        if (snap.Cursors != null) cursors.AddRange(snap.Cursors);
                        if (snap.SoundSlots != null)
                            foreach (SoundSlotInfo s in snap.SoundSlots) if (!string.IsNullOrEmpty(s.SlotKey)) soundSlots[s.SlotKey] = s;
                        if (snap.Actions != null) actions.AddRange(snap.Actions);
                        if (snap.Models != null) models.AddRange(snap.Models);
                    }
                }
            }
            catch { }
        }
        lastSavedSlotsCache.Clear();
        foreach (KeyValuePair<string, SoundSlotInfo> kv in soundSlots) lastSavedSlotsCache[kv.Key] = kv.Value;
    }

    private void SaveJsonSnapshot()
    {
        JsonSnapshot s = new JsonSnapshot();
        s.Cursors = new List<CursorItem>(cursors);
        s.SoundSlots = new List<SoundSlotInfo>();
        foreach (KeyValuePair<string, SoundSlotInfo> kv in soundSlots) s.SoundSlots.Add(kv.Value);
        s.Actions = new List<CustomActionItem>(actions);
        s.Models = new List<CustomModelItem>(models);
        JavaScriptSerializer ser = new JavaScriptSerializer();
        ser.MaxJsonLength = 32 * 1024 * 1024;
        string json = ser.Serialize(s);
        string tmp = jsonPath + ".tmp";
        File.WriteAllText(tmp, json, Encoding.UTF8);
        if (File.Exists(jsonPath)) File.Delete(jsonPath);
        File.Move(tmp, jsonPath);
    }

    private static string Str(Dictionary<string, object> r, string k) { object o; return r.TryGetValue(k, out o) && o != null ? o.ToString() : ""; }
    private static int Int(Dictionary<string, object> r, string k) { object o; return r.TryGetValue(k, out o) && o != null ? Convert.ToInt32(o) : 0; }
    private static long LongVal(Dictionary<string, object> r, string k) { object o; return r.TryGetValue(k, out o) && o != null ? Convert.ToInt64(o) : 0L; }
    private static double Dbl(Dictionary<string, object> r, string k) { object o; return r.TryGetValue(k, out o) && o != null ? Convert.ToDouble(o) : 0.0; }

    private static CursorItem CursorFromRow(Dictionary<string, object> r)
    {
        return new CursorItem
        {
            Id = Str(r, "id"), Name = Str(r, "name"), NormalRel = Str(r, "normal_rel"), PressRel = Str(r, "press_rel"),
            Width = Int(r, "width"), Height = Int(r, "height"), HotX = Int(r, "hot_x"), HotY = Int(r, "hot_y"),
            Sha256 = Str(r, "sha256"), CreatedAt = LongVal(r, "created_at")
        };
    }

    private static CustomActionItem ActionFromRow(Dictionary<string, object> r)
    {
        return new CustomActionItem
        {
            Id = Str(r, "id"), Mode = Str(r, "mode"), TargetClip = Str(r, "target_clip"), Title = Str(r, "title"),
            Count = Int(r, "count"), Duration = Dbl(r, "duration"), Loop = Int(r, "loop") != 0, NDirs = Int(r, "n_dirs"),
            Speed = Dbl(r, "speed"), Scale = Dbl(r, "scale"), NextClip = Str(r, "next_clip"), SoundRel = Str(r, "sound_rel"),
            TriggerHotkey = Int(r, "trigger_hotkey"), TriggerClick = Str(r, "trigger_click"), InRandomPool = Int(r, "in_random_pool") != 0,
            PoolWeight = Int(r, "pool_weight"), HeadX = Dbl(r, "head_x"), HeadY = Dbl(r, "head_y"), HeadRx = Dbl(r, "head_rx"), HeadRy = Dbl(r, "head_ry"),
            AssetDir = Str(r, "asset_dir"), Enabled = Int(r, "enabled") != 0, CreatedAt = LongVal(r, "created_at"), FlipLeft = Int(r, "flip_left") != 0
        };
    }

    private static ModelEntryItem EntryFromRow(Dictionary<string, object> r)
    {
        return new ModelEntryItem
        {
            ModelId = Str(r, "model_id"), Clip = Str(r, "clip"), FrameCount = Int(r, "frame_count"), Duration = Dbl(r, "duration"),
            Loop = Int(r, "loop") != 0, NDirs = Int(r, "n_dirs"), Scale = Dbl(r, "scale"), HasCustomFrames = Int(r, "has_custom_frames") != 0
        };
    }

    // ---------------- Generic helpers ----------------

    public static string NewId(string prefix)
    {
        string s = Guid.NewGuid().ToString("N").Substring(0, 10);
        return prefix + s;
    }

    public static string Sha256OfBytes(byte[] b)
    {
        using (SHA256 h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
    }

    public string AbsFromRel(string rel)
    {
        if (string.IsNullOrEmpty(rel)) return "";
        return Path.Combine(RootDir, rel.Replace('/', Path.DirectorySeparatorChar));
    }

    public string RelFromAbs(string abs)
    {
        if (string.IsNullOrEmpty(abs)) return "";
        string fullRoot = Path.GetFullPath(RootDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string full = Path.GetFullPath(abs);
        if (full.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) return full.Substring(fullRoot.Length).Replace('\\', '/');
        return abs;
    }

    public static string ValidateName(string s, string fallback)
    {
        string t = (s ?? "").Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) t = t.Replace(c, '_');
        t = t.Replace("\r", "").Replace("\n", "").Trim();
        if (t.Length == 0) t = fallback;
        if (t.Length > 40) t = t.Substring(0, 40);
        return t;
    }

    // ---------------- Custom cursors ----------------

    public List<CursorItem> GetCursors() { lock (syncRoot) { List<CursorItem> r = new List<CursorItem>(); foreach (CursorItem c in cursors) r.Add(c); return r; } }
    public CursorItem GetCursor(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        lock (syncRoot) foreach (CursorItem c in cursors) if (c.Id == id) return c;
        return null;
    }

    public CursorItem ImportCursor(string filePath, string name, string pressFilePath, int sizePx, int? hotXOverride, int? hotYOverride)
    {
        if (!File.Exists(filePath)) throw new FileNotFoundException("找不到光标/图片文件", filePath);
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext != ".cur" && ext != ".png" && ext != ".ico" && ext != ".bmp" && ext != ".jpg" && ext != ".jpeg")
            throw new InvalidDataException("仅支持 .cur 光标文件或 .png / .ico 图片");
        if (sizePx < 24 || sizePx > 128) sizePx = 32;

        string id = NewId("cur_");
        string normRel = "cursors/" + id + "_normal.cur";
        string pressRel = "";
        string absNorm = AbsFromRel(normRel);
        int w, h, hx, hy;

        string workName = name;
        using (Bitmap preview = LoadAndNormalizeCursorSource(filePath, sizePx, out w, out h, out hx, out hy, hotXOverride, hotYOverride, absNorm))
        {
            if (preview != null)
                preview.Save(AbsFromRel("cursors/" + id + "_preview.png"), ImageFormat.Png);
        }

        if (!string.IsNullOrEmpty(pressFilePath) && File.Exists(pressFilePath))
        {
            string pressAbs = AbsFromRel("cursors/" + id + "_press.cur");
            int pw, ph, phx, phy;
            using (Bitmap pp = LoadAndNormalizeCursorSource(pressFilePath, sizePx, out pw, out ph, out phx, out phy, null, null, pressAbs))
            {
                if (pp != null) pp.Dispose();
            }
            pressRel = "cursors/" + id + "_press.cur";
        }

        string hex = Sha256OfBytes(File.ReadAllBytes(absNorm));
        CursorItem dup = null;
        lock (syncRoot) foreach (CursorItem c in cursors) if (c.Sha256 == hex && c.PressRel == pressRel) { dup = c; break; }
        if (dup != null)
        {
            TryDeleteFile(absNorm);
            if (!string.IsNullOrEmpty(pressRel)) TryDeleteFile(AbsFromRel(pressRel));
            TryDeleteFile(AbsFromRel("cursors/" + id + "_preview.png"));
            return dup;
        }

        string cleanName = ValidateName(string.IsNullOrWhiteSpace(workName) ? Path.GetFileNameWithoutExtension(filePath) : workName, "自定义光标");
        long now = DateTime.UtcNow.Ticks;
        CursorItem item = new CursorItem
        {
            Id = id, Name = cleanName, NormalRel = normRel, PressRel = pressRel, Width = w, Height = h,
            HotX = hx, HotY = hy, Sha256 = hex, CreatedAt = now
        };
        lock (syncRoot)
        {
            if (UseSqlite)
            {
                db.ExecNonQuery("INSERT INTO cursor_items(id,name,normal_rel,press_rel,width,height,hot_x,hot_y,sha256,created_at) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9)",
                    item.Id, item.Name, item.NormalRel, item.PressRel, item.Width, item.Height, item.HotX, item.HotY, item.Sha256, item.CreatedAt);
            }
            cursors.Insert(0, item);
            if (!UseSqlite) SaveJsonSnapshot();
        }
        NotifyAssetChanged();
        return item;
    }

    // Returns optional preview Bitmap (caller disposes; for .cur also returns preview bitmap decoded from file if possible).
    private static Bitmap LoadAndNormalizeCursorSource(string filePath, int sizePx, out int outW, out int outH, out int outHx, out int outHy,
        int? hotXOverride, int? hotYOverride, string destCurAbs)
    {
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        outW = sizePx; outH = sizePx; outHx = 0; outHy = 0;
        if (ext == ".cur")
        {
            IntPtr hc = Native.LoadCursorFromFile(filePath);
            if (hc == IntPtr.Zero) throw new InvalidDataException("这不是有效的 Windows .cur 光标文件");
            Native.DestroyCursor(hc);
            byte[] bytes = File.ReadAllBytes(filePath);
            if (bytes.Length < 22) throw new InvalidDataException(".cur 文件头不完整");
            outHx = BitConverter.ToUInt16(bytes, 10);
            outHy = BitConverter.ToUInt16(bytes, 12);
            int cw = bytes[6] == 0 ? 256 : bytes[6], ch = bytes[7] == 0 ? 256 : bytes[7];
            outW = cw; outH = ch;
            if (hotXOverride.HasValue) outHx = Math.Max(0, Math.Min(cw - 1, hotXOverride.Value));
            if (hotYOverride.HasValue) outHy = Math.Max(0, Math.Min(ch - 1, hotYOverride.Value));
            if (outHx != BitConverter.ToUInt16(bytes, 10) || outHy != BitConverter.ToUInt16(bytes, 12))
            {
                byte[] nx = BitConverter.GetBytes((ushort)outHx), ny = BitConverter.GetBytes((ushort)outHy);
                Array.Copy(nx, 0, bytes, 10, 2); Array.Copy(ny, 0, bytes, 12, 2);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(destCurAbs));
            File.WriteAllBytes(destCurAbs, bytes);
            Bitmap pv = null;
            try { pv = ExtractCurBitmap32(bytes); } catch { }
            return pv;
        }
        else
        {
            using (Image raw = LoadImageFileSafe(filePath))
            {
                int side = sizePx;
                using (Bitmap bmp = new Bitmap(side, side, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        float maxSide = side * 0.90f;
                        float ratio = Math.Min(maxSide / Math.Max(1, raw.Width), maxSide / Math.Max(1, raw.Height));
                        float dw = (float)(raw.Width * ratio), dh = (float)(raw.Height * ratio);
                        float dx = (side - dw) * 0.5f, dy = (side - dh) * 0.5f;
                        g.DrawImage(raw, dx, dy, dw, dh);
                    }
                    outHx = hotXOverride.HasValue ? Math.Max(0, Math.Min(side - 1, hotXOverride.Value)) : (int)(side * 0.12f);
                    outHy = hotYOverride.HasValue ? Math.Max(0, Math.Min(side - 1, hotYOverride.Value)) : (int)(side * 0.12f);
                    Directory.CreateDirectory(Path.GetDirectoryName(destCurAbs));
                    CursorManager.WriteCurBitmapStatic(destCurAbs, bmp, outHx, outHy);
                    outW = side; outH = side;
                    return new Bitmap(bmp);
                }
            }
        }
    }

    internal static Image LoadImageFileSafe(string path)
    {
        if (path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
        {
            using (Icon ic = new Icon(path, 64, 64)) return ic.ToBitmap();
        }
        using (Image fromFile = Image.FromFile(path))
        {
            Bitmap copy = new Bitmap(fromFile.Width, fromFile.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(copy)) g.DrawImage(fromFile, 0, 0, fromFile.Width, fromFile.Height);
            return copy;
        }
    }

    // Decode a 32bpp (or 24/8bpp) .cur first image into a normal top-down ARGB Bitmap.
    public static Bitmap ExtractCurBitmap32(byte[] curBytes)
    {
        if (curBytes == null || curBytes.Length < 22) return null;
        int count = BitConverter.ToUInt16(curBytes, 4);
        if (count <= 0) return null;
        // Pick largest/32bpp entry if multiple
        int bestOff = 22, bestSize = 0, bestBit = 0;
        for (int e = 0; e < count && 22 + e * 16 + 16 <= curBytes.Length; e++)
        {
            int eo = 22 + e * 16;
            int imgBytes = (int)BitConverter.ToUInt32(curBytes, eo + 8);
            int imgOff = (int)BitConverter.ToUInt32(curBytes, eo + 12);
            if (imgOff + 40 > curBytes.Length) continue;
            int bitCount = BitConverter.ToUInt16(curBytes, imgOff + 14);
            int w = curBytes[eo] == 0 ? 256 : curBytes[eo];
            if (bitCount > bestBit || (bitCount == bestBit && w > bestSize)) { bestBit = bitCount; bestSize = w; bestOff = imgOff; }
        }
        if (bestOff + 40 > curBytes.Length) return null;
        int w0 = BitConverter.ToInt32(curBytes, bestOff + 4), h0 = BitConverter.ToInt32(curBytes, bestOff + 8) / 2;
        int bpp = BitConverter.ToUInt16(curBytes, bestOff + 14);
        if (w0 <= 0 || h0 <= 0 || w0 > 512 || h0 > 512) return null;
        int paletteCount = 0;
        if (bpp <= 8) paletteCount = 1 << bpp;
        int dataStart = bestOff + 40 + paletteCount * 4;
        int xorStride = ((w0 * bpp + 31) / 32) * 4;
        if (dataStart + xorStride * h0 > curBytes.Length) return null;
        int maskStride = ((w0 + 31) / 32) * 4;
        int maskStart = dataStart + xorStride * h0;
        Bitmap bmp = new Bitmap(w0, h0, PixelFormat.Format32bppArgb);
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w0, h0), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] rowBuf = new byte[bd.Stride];
        for (int y = 0; y < h0; y++)
        {
            int srcY = h0 - 1 - y;
            int rowOff = dataStart + srcY * xorStride;
            for (int x = 0; x < w0; x++)
            {
                int o = x * 4;
                if (bpp == 32)
                {
                    byte b = curBytes[rowOff + o], g = curBytes[rowOff + o + 1], r = curBytes[rowOff + o + 2], a = curBytes[rowOff + o + 3];
                    if (a == 0 && (r != 0 || g != 0 || b != 0)) a = 255;
                    rowBuf[o] = b; rowBuf[o + 1] = g; rowBuf[o + 2] = r; rowBuf[o + 3] = a;
                }
                else
                {
                    int idx = bpp == 24 ? 0 : (bpp == 8 ? curBytes[rowOff + x] : ((curBytes[rowOff + (x / 2)] >> ((x % 2 == 0 ? 4 : 0)) & 0xF)));
                    int pr = 255, pg = 255, pb = 255;
                    if (bpp == 24) { int so = rowOff + x * 3; pb = curBytes[so]; pg = curBytes[so + 1]; pr = curBytes[so + 2]; }
                    else if (idx < paletteCount)
                    {
                        int po = bestOff + 40 + idx * 4;
                        pb = curBytes[po]; pg = curBytes[po + 1]; pr = curBytes[po + 2];
                    }
                    int alpha = 255;
                    if (maskStart + srcY * maskStride + (x / 8) < curBytes.Length)
                    {
                        int bitMask = 0x80 >> (x % 8);
                        if ((curBytes[maskStart + srcY * maskStride + (x / 8)] & bitMask) != 0) alpha = 0;
                    }
                    rowBuf[o] = (byte)pb; rowBuf[o + 1] = (byte)pg; rowBuf[o + 2] = (byte)pr; rowBuf[o + 3] = (byte)alpha;
                }
            }
            System.Runtime.InteropServices.Marshal.Copy(rowBuf, 0, (IntPtr)(bd.Scan0.ToInt64() + y * bd.Stride), rowBuf.Length);
        }
        bmp.UnlockBits(bd);
        return bmp;
    }

    public static string GetCurHotspotSummary(string absCurPath, out int hotX, out int hotY)
    {
        hotX = 0; hotY = 0;
        try
        {
            byte[] b = File.ReadAllBytes(absCurPath);
            if (b.Length < 14) return "读取失败";
            hotX = BitConverter.ToUInt16(b, 10); hotY = BitConverter.ToUInt16(b, 12);
            return hotX + ", " + hotY;
        }
        catch { return "读取失败"; }
    }

    public void UpdateCursorHotspot(string id, int hotX, int hotY, bool applyToPress)
    {
        CursorItem item = GetCursor(id);
        if (item == null) return;
        string absN = AbsFromRel(item.NormalRel);
        PatchCurHotspot(absN, hotX, hotY);
        int w = item.Width, h = item.Height;
        hotX = Math.Max(0, Math.Min(Math.Max(0, w - 1), hotX));
        hotY = Math.Max(0, Math.Min(Math.Max(0, h - 1), hotY));
        if (applyToPress && !string.IsNullOrEmpty(item.PressRel))
            PatchCurHotspot(AbsFromRel(item.PressRel), hotX, hotY);
        lock (syncRoot)
        {
            foreach (CursorItem c in cursors) if (c.Id == id) { c.HotX = hotX; c.HotY = hotY; }
            if (UseSqlite) db.ExecNonQuery("UPDATE cursor_items SET hot_x=@p0, hot_y=@p1 WHERE id=@p2", hotX, hotY, id);
            else SaveJsonSnapshot();
        }
        NotifyAssetChanged();
    }

    private static void PatchCurHotspot(string path, int hotX, int hotY)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length < 14) throw new InvalidDataException(".cur 文件头不完整");
        int cw = bytes[6] == 0 ? 256 : bytes[6], ch = bytes[7] == 0 ? 256 : bytes[7];
        hotX = Math.Max(0, Math.Min(cw - 1, hotX)); hotY = Math.Max(0, Math.Min(ch - 1, hotY));
        Array.Copy(BitConverter.GetBytes((ushort)hotX), 0, bytes, 10, 2);
        Array.Copy(BitConverter.GetBytes((ushort)hotY), 0, bytes, 12, 2);
        File.WriteAllBytes(path, bytes);
    }

    public void RenameCursor(string id, string newName)
    {
        string clean = ValidateName(newName, "自定义光标");
        lock (syncRoot)
        {
            foreach (CursorItem c in cursors) if (c.Id == id) c.Name = clean;
            if (UseSqlite) db.ExecNonQuery("UPDATE cursor_items SET name=@p0 WHERE id=@p1", clean, id);
            else SaveJsonSnapshot();
        }
    }

    public void DeleteCursor(string id)
    {
        string nRel = null, pRel = null;
        lock (syncRoot)
        {
            for (int i = cursors.Count - 1; i >= 0; i--)
                if (cursors[i].Id == id) { nRel = cursors[i].NormalRel; pRel = cursors[i].PressRel; cursors.RemoveAt(i); }
            if (UseSqlite) db.ExecNonQuery("DELETE FROM cursor_items WHERE id=@p0", id);
            else SaveJsonSnapshot();
            // Only remove files if no other cursor item still references them
            foreach (CursorItem other in cursors)
            {
                if (other.NormalRel == nRel) nRel = null;
                if (other.PressRel == pRel) pRel = null;
            }
        }
        if (!string.IsNullOrEmpty(nRel)) TryDeleteFile(AbsFromRel(nRel));
        if (!string.IsNullOrEmpty(pRel)) TryDeleteFile(AbsFromRel(pRel));
        TryDeleteFile(AbsFromRel("cursors/" + id + "_preview.png"));
        NotifyAssetChanged();
    }

    public void ExportCursor(string id, string destPath)
    {
        CursorItem c = GetCursor(id);
        if (c == null) throw new FileNotFoundException("未找到该自定义光标");
        File.Copy(AbsFromRel(c.NormalRel), destPath, true);
    }

    public Bitmap RenderCursorPreview(string id)
    {
        CursorItem c = GetCursor(id);
        if (c == null) return null;
        try
        {
            string pvPath = AbsFromRel("cursors/" + c.Id + "_preview.png");
            if (File.Exists(pvPath)) return new Bitmap(pvPath);
            return ExtractCurBitmap32(File.ReadAllBytes(AbsFromRel(c.NormalRel)));
        }
        catch { return null; }
    }

    // ---------------- Sound slots ----------------

    public List<SoundSlotInfo> GetAllSoundSlots()
    {
        lock (syncRoot)
        {
            List<SoundSlotInfo> list = new List<SoundSlotInfo>();
            foreach (SlotDef sd in SlotDefs)
            {
                SoundSlotInfo s;
                list.Add(soundSlots.TryGetValue(sd.Key, out s) ? s : new SoundSlotInfo { SlotKey = sd.Key });
            }
            return list;
        }
    }

    public SoundSlotInfo GetSoundSlot(string slotKey)
    {
        lock (syncRoot) { SoundSlotInfo s; return soundSlots.TryGetValue(slotKey, out s) ? CloneSlot(s) : new SoundSlotInfo { SlotKey = slotKey }; }
    }

    private static SoundSlotInfo CloneSlot(SoundSlotInfo s)
    {
        return new SoundSlotInfo { SlotKey = s.SlotKey, CustomRel = s.CustomRel, OrigName = s.OrigName, IsMp3 = s.IsMp3, VolumePct = s.VolumePct, DurationMs = s.DurationMs };
    }

    public static bool IsPcm16MonoWav(string path)
    {
        try
        {
            byte[] b = File.ReadAllBytes(path);
            int rate;
            return ReadWavPcm16Safe(b, out rate) != null;
        }
        catch { return false; }
    }

    internal static short[] ReadWavPcm16Safe(byte[] b, out int sampleRate)
    {
        sampleRate = 22050;
        if (b == null || b.Length < 44) return null;
        int pos = 12, dataOff = -1, dataLen = 0;
        short bits = 16, ch = 1, fmt = 1;
        while (pos + 8 <= b.Length)
        {
            string id = Encoding.ASCII.GetString(b, pos, 4);
            int sz = BitConverter.ToInt32(b, pos + 4);
            int body = pos + 8;
            if (sz < 0) return null;
            if (body + sz > b.Length) sz = b.Length - body;
            if (id == "fmt " && sz >= 16)
            {
                fmt = BitConverter.ToInt16(b, body); ch = BitConverter.ToInt16(b, body + 2);
                sampleRate = BitConverter.ToInt32(b, body + 4); bits = BitConverter.ToInt16(b, body + 14);
            }
            else if (id == "data") { dataOff = body; dataLen = sz; break; }
            pos = body + sz + (sz % 2);
        }
        if (dataOff < 0 || fmt != 1 || bits != 16 || ch != 1 || sampleRate <= 0) return null;
        short[] outp = new short[dataLen / 2];
        for (int i = 0; i < outp.Length; i++) outp[i] = BitConverter.ToInt16(b, dataOff + i * 2);
        return outp;
    }

    // Returns warning message (non-fatal, e.g. longer than 5s) or null.
    public string ImportSoundToSlot(string slotKey, string filePath)
    {
        SlotDef def = FindSlotDef(slotKey);
        if (def == null) throw new InvalidDataException("未知的配音槽位: " + slotKey);
        if (!File.Exists(filePath)) throw new FileNotFoundException("找不到音频文件", filePath);
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext != ".wav" && ext != ".mp3") throw new InvalidDataException("仅支持 .wav 或 .mp3 音频文件");
        FileInfo fi = new FileInfo(filePath);
        if (fi.Length > 5L * 1024 * 1024) throw new InvalidDataException("音频文件超过 5MB 上限，请换一段短一点的音效");
        byte[] bytes = File.ReadAllBytes(filePath);
        string hex = Sha256OfBytes(bytes).Substring(0, 16);
        string rel = "sounds/" + hex + ext;
        string abs = AbsFromRel(rel);
        if (!File.Exists(abs)) File.WriteAllBytes(abs, bytes);

        int durMs = EstimateAudioDurationMs(abs, ext == ".mp3");
        string warn = durMs > 5000 ? "这段音频约 " + (durMs / 1000.0).ToString("0.0") + " 秒，超过 5 秒：动作播完了声音可能还没停，建议用 0.2~3 秒的短音效。" : null;

        SoundSlotInfo cur = GetSoundSlot(slotKey);
        SoundSlotInfo updated = new SoundSlotInfo
        {
            SlotKey = slotKey, CustomRel = rel, OrigName = Path.GetFileName(filePath),
            IsMp3 = (ext == ".mp3"), VolumePct = cur.VolumePct, DurationMs = durMs
        };
        SaveSoundSlot(updated);
        return warn;
    }

    private static SlotDef FindSlotDef(string key)
    {
        foreach (SlotDef s in SlotDefs) if (s.Key == key) return s;
        return null;
    }

    public static int EstimateAudioDurationMs(string absPath, bool isMp3)
    {
        try
        {
            if (!isMp3)
            {
                byte[] b = File.ReadAllBytes(absPath);
                if (b.Length >= 44)
                {
                    int pos = 12, dataLen = 0, byteRate = 0;
                    while (pos + 8 <= b.Length)
                    {
                        string id = Encoding.ASCII.GetString(b, pos, 4);
                        int sz = BitConverter.ToInt32(b, pos + 4);
                        int body = pos + 8;
                        if (sz < 0) break;
                        if (id == "fmt " && body + 16 <= b.Length) byteRate = BitConverter.ToInt32(b, body + 8);
                        else if (id == "data") { dataLen = Math.Min(sz, b.Length - body); break; }
                        pos = body + sz + (sz % 2);
                    }
                    if (byteRate > 0 && dataLen > 0) return (int)Math.Round(dataLen * 1000.0 / byteRate);
                }
            }
            int ms;
            if (CustomMci.TryGetLengthMs(absPath, isMp3, out ms) && ms > 0) return ms;
            return isMp3 ? (int)((new FileInfo(absPath).Length * 8L) / 128) : 0;
        }
        catch { return 0; }
    }

    private void SaveSoundSlot(SoundSlotInfo s)
    {
        lock (syncRoot)
        {
            soundSlots[s.SlotKey] = CloneSlot(s);
            if (UseSqlite)
            {
                db.ExecNonQuery("INSERT OR REPLACE INTO sound_slots(slot_key,custom_rel,orig_name,is_mp3,volume_pct,duration_ms,updated_at) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)",
                    s.SlotKey, s.CustomRel ?? "", s.OrigName ?? "", s.IsMp3 ? 1 : 0, s.VolumePct, s.DurationMs, DateTime.UtcNow.Ticks);
            }
            else SaveJsonSnapshot();
        }
        NotifyAssetChanged();
    }

    public void SetSoundSlotVolume(string slotKey, int volumePct)
    {
        volumePct = Math.Max(20, Math.Min(200, volumePct));
        SoundSlotInfo s = GetSoundSlot(slotKey);
        s.VolumePct = volumePct;
        // Only persist a row if there is a custom binding or non-default volume (keep DB tidy)
        SaveSoundSlot(s);
    }

    public void ResetSoundSlot(string slotKey)
    {
        SoundSlotInfo s = new SoundSlotInfo { SlotKey = slotKey, VolumePct = 100, CustomRel = "", OrigName = "", DurationMs = 0 };
        SaveSoundSlot(s);
    }

    public void ResetAllSoundSlots()
    {
        lock (syncRoot)
        {
            foreach (SlotDef sd in SlotDefs) soundSlots[sd.Key] = new SoundSlotInfo { SlotKey = sd.Key, VolumePct = 100 };
            if (UseSqlite) db.ExecNonQuery("DELETE FROM sound_slots");
            else SaveJsonSnapshot();
        }
        NotifyAssetChanged();
    }

    public string GetCustomSoundPath(string slotKey)
    {
        lock (syncRoot)
        {
            SoundSlotInfo s;
            if (soundSlots.TryGetValue(slotKey, out s) && !string.IsNullOrEmpty(s.CustomRel))
            {
                string abs = AbsFromRel(s.CustomRel);
                if (File.Exists(abs)) return abs;
            }
            return null;
        }
    }

    // ---------------- Custom actions ----------------

    public List<CustomActionItem> GetCustomActions()
    {
        lock (syncRoot) { List<CustomActionItem> r = new List<CustomActionItem>(); foreach (CustomActionItem a in actions) r.Add(a.Clone()); return r; }
    }

    public CustomActionItem GetCustomAction(string id)
    {
        lock (syncRoot) foreach (CustomActionItem a in actions) if (a.Id == id) return a.Clone();
        return null;
    }

    public CustomActionItem FindActionOverrideFor(string targetClip)
    {
        lock (syncRoot)
            foreach (CustomActionItem a in actions)
                if (a.Enabled && a.Mode == "override" && a.TargetClip == targetClip) return a.Clone();
        return null;
    }

    public static int EncodeHotkey(int vk, bool ctrl, bool alt, bool shift, bool win)
    {
        int mods = (alt ? 1 : 0) | (ctrl ? 2 : 0) | (shift ? 4 : 0) | (win ? 8 : 0);
        return ((mods & 0xFFFF) << 16) | (vk & 0xFFFF);
    }

    public static string DescribeHotkey(int encoded)
    {
        if (encoded == 0) return "未设置";
        int mods = (encoded >> 16) & 0xFFFF, vk = encoded & 0xFFFF;
        StringBuilder sb = new StringBuilder();
        if ((mods & 2) != 0) sb.Append("Ctrl+");
        if ((mods & 1) != 0) sb.Append("Alt+");
        if ((mods & 4) != 0) sb.Append("Shift+");
        if ((mods & 8) != 0) sb.Append("Win+");
        sb.Append(((Keys)vk).ToString());
        return sb.ToString();
    }

    public string ValidateHotkey(int encoded, string selfActionId)
    {
        if (encoded == 0) return null;
        int vk = encoded & 0xFFFF, mods = (encoded >> 16) & 0xFFFF;
        if (vk == 0x11 || vk == 0x12 || vk == 0x10 || vk == 0x5B || vk == 0x5C) return "不能只用修饰键本身（Ctrl/Alt/Shift）作为快捷键";
        if (mods == 0 && vk >= 0x30 && vk <= 0x5A) return "建议搭配 Ctrl 或 Alt 使用，避免打字时误触发（单独字母键容易和办公打字冲突）";
        if ((mods & 2) != 0 && (mods & 1) != 0 && vk == 0x43) return "与内置快捷键 Ctrl+Alt+C（隐藏/恢复小猫光标）冲突";
        if (mods == (2 | 4) && vk == 0x43) return "与内置快捷键 Ctrl+Shift+C 冲突";
        lock (syncRoot)
        {
            foreach (CustomActionItem a in actions)
            {
                if (a.Id == selfActionId || !a.Enabled) continue;
                if (a.TriggerHotkey == encoded && a.TriggerHotkey != 0)
                    return "已被自定义动作「" + a.Title + "」占用，请换一个组合键";
            }
        }
        return null;
    }

    // Natural string comparer so frame_2.png < frame_10.png.
    public static int NaturalCompare(string a, string b)
    {
        if (a == null || b == null) return string.CompareOrdinal(a ?? "", b ?? "");
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            char ca = a[i], cb = b[j];
            if (char.IsDigit(ca) && char.IsDigit(cb))
            {
                int si = i, sj = j;
                while (i < a.Length && char.IsDigit(a[i])) i++;
                while (j < b.Length && char.IsDigit(b[j])) j++;
                string na = a.Substring(si, i - si).TrimStart('0'), nb = b.Substring(sj, j - sj).TrimStart('0');
                if (na.Length != nb.Length) return na.Length.CompareTo(nb.Length);
                int c = string.CompareOrdinal(na, nb);
                if (c != 0) return c;
            }
            else
            {
                int c = char.ToLowerInvariant(ca).CompareTo(char.ToLowerInvariant(cb));
                if (c != 0) return c;
                i++; j++;
            }
        }
        return (a.Length - i).CompareTo(b.Length - j);
    }

    public static List<Bitmap> ExtractGifFrames(string gifPath, out double avgDelayMs)
    {
        List<Bitmap> frames = new List<Bitmap>();
        avgDelayMs = 80;
        using (Image img = Image.FromFile(gifPath))
        {
            FrameDimension fd = new FrameDimension(img.FrameDimensionsList[0]);
            int frameCount = img.GetFrameCount(fd);
            if (frameCount <= 0) frameCount = 1;
            int take = Math.Min(frameCount, 120);
            List<int> delays = new List<int>();
            try
            {
                PropertyItem pi = img.GetPropertyItem(0x5100);
                if (pi != null && pi.Value != null)
                {
                    int nProp = pi.Value.Length / 4;
                    for (int i = 0; i < nProp; i++)
                    {
                        int unit100 = BitConverter.ToInt32(pi.Value, i * 4);
                        int ms = unit100 * 10;
                        if (ms <= 0) ms = 100; // browsers treat <20ms delay as 100ms; non-zero positive here
                        delays.Add(ms);
                    }
                }
            }
            catch { }
            List<int> posDelays = new List<int>();
            foreach (int d in delays) if (d > 0) posDelays.Add(d);
            if (posDelays.Count > 0)
            {
                posDelays.Sort();
                avgDelayMs = posDelays[posDelays.Count / 2];
                if (avgDelayMs < 20) avgDelayMs = 80;
            }

            // GDI+ SelectActiveFrame on GIF with disposal=1 handles composition internally into img's canvas;
            // to be extra safe against partial-difference GIF frames, keep an accumulated compositor canvas.
            Bitmap accum = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
            for (int f = 0; f < take; f++)
            {
                int actualIdx = take == frameCount ? f : (int)Math.Round(f * (frameCount - 1.0) / Math.Max(1, take - 1));
                try { img.SelectActiveFrame(fd, actualIdx); } catch { }
                using (Bitmap layer = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb))
                {
                    using (Graphics gl = Graphics.FromImage(layer))
                    {
                        gl.Clear(Color.Transparent);
                        gl.DrawImage(img, 0, 0, img.Width, img.Height);
                    }
                    // Composite layer over accum; if layer has opaque background (non-transparent GIF) it replaces cleanly.
                    using (Graphics ga = Graphics.FromImage(accum))
                    {
                        // Detect whether layer covers full canvas opaquely; DrawImage with SourceOver handles alpha properly.
                        ga.CompositingMode = CompositingMode.SourceOver;
                        ga.DrawImage(layer, 0, 0, img.Width, img.Height);
                    }
                    Bitmap snap = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                    using (Graphics gs = Graphics.FromImage(snap)) gs.DrawImage(accum, 0, 0, img.Width, img.Height);
                    frames.Add(snap);
                }
            }
            accum.Dispose();
        }
        return frames;
    }

    public static List<string> SortPngPathsNaturally(IEnumerable<string> paths)
    {
        List<string> list = new List<string>();
        foreach (string p in paths) if (!string.IsNullOrEmpty(p) && File.Exists(p)) list.Add(p);
        list.Sort(delegate(string x, string y) { return NaturalCompare(Path.GetFileName(x), Path.GetFileName(y)); });
        if (list.Count > 120)
        {
            List<string> sub = new List<string>();
            for (int i = 0; i < 48; i++) sub.Add(list[(int)Math.Round(i * (list.Count - 1.0) / 47.0)]);
            return sub;
        }
        if (list.Count > 48)
        {
            List<string> sub = new List<string>();
            for (int i = 0; i < 48; i++) sub.Add(list[(int)Math.Round(i * (list.Count - 1.0) / 47.0)]);
            return sub;
        }
        return list;
    }

    private static Bitmap BakeToStandardCanvas(Bitmap src, double scale, bool flipX)
    {
        int W = 300, H = 300;
        Bitmap canvas = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(canvas))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            double baseBox = 205.0 * scale;
            double ratio = Math.Min(baseBox / Math.Max(1, src.Width), baseBox / Math.Max(1, src.Height));
            float dw = (float)(src.Width * ratio), dh = (float)(src.Height * ratio);
            float dx = (W - dw) * 0.5f, dy = 244f - dh;
            if (!flipX)
            {
                g.DrawImage(src, new RectangleF(dx, dy, dw, dh), new RectangleF(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
            }
            else
            {
                // Mirror horizontally around canvas center x=150:
                g.TranslateTransform(W, 0); g.ScaleTransform(-1f, 1f);
                g.DrawImage(src, new RectangleF(dx, dy, dw, dh), new RectangleF(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
            }
        }
        return canvas;
    }

    private static string[] LoadSourceFramesAsPaths(string gifPath, string[] pngPaths, out List<Bitmap> ownedBitmaps, out double gifDelayMs)
    {
        ownedBitmaps = new List<Bitmap>();
        gifDelayMs = 80;
        List<string> result = new List<string>();
        if (!string.IsNullOrEmpty(gifPath))
        {
            List<Bitmap> gframes = ExtractGifFrames(gifPath, out gifDelayMs);
            foreach (Bitmap b in gframes) ownedBitmaps.Add(b);
            return null; // caller uses ownedBitmaps
        }
        List<string> sorted = SortPngPathsNaturally(pngPaths);
        foreach (string p in sorted) result.Add(p);
        return result.ToArray();
    }

    public CustomActionItem CreateOrImportCustomAction(ActionImportOptions opt, string existingId)
    {
        if (opt == null) throw new ArgumentNullException("opt");
        bool isOverride = opt.Mode == "override";
        if (isOverride && !Clips.All.ContainsKey(opt.TargetClip)) throw new InvalidDataException("未知的内置动作：" + opt.TargetClip);
        string id = !string.IsNullOrEmpty(existingId) ? existingId : (isOverride ? NewId("ov_") : NewId("c_"));
        string clipKey = isOverride ? opt.TargetClip : id;
        string assetDirRel = "actions/" + id;
        string finalDir = Path.Combine(ActionsDir, id);
        string tmpDir = Path.Combine(ActionsDir, "_tmp_" + id + "_" + Guid.NewGuid().ToString("N").Substring(0, 6));
        string framesTmp = Path.Combine(tmpDir, "frames");
        Directory.CreateDirectory(framesTmp);

        string clipPrefix = Path.Combine(framesTmp, clipKey);
        int[] dirsToWrite;
        if (opt.NDirs == 8) dirsToWrite = new int[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        else if (opt.NDirs == 4) dirsToWrite = new int[] { 0, 2, 4, 6 };
        else dirsToWrite = new int[] { 0 };

        Dictionary<int, List<Bitmap>> bakedByDir = new Dictionary<int, List<Bitmap>>();
        double usedFrameMs = opt.FrameMs > 0 ? opt.FrameMs : 0;
        double gifDelay = 80;
        int refFrameCount = 0;

        try
        {
            List<Bitmap> sharedOwned = new List<Bitmap>();
            List<Bitmap> base0 = LoadBitmapSequence(opt.GifPath, opt.PngPaths, out gifDelay, sharedOwned);
            if (base0.Count == 0) throw new InvalidDataException("没有读到任何有效画面帧（请选 GIF 或多选 PNG 图片）");
            if (usedFrameMs <= 0) usedFrameMs = opt.FrameMs > 0 ? opt.FrameMs : gifDelay;
            refFrameCount = base0.Count;

            if (opt.NDirs == 1)
            {
                List<Bitmap> b0 = BakeAll(base0, opt.Scale, false);
                bakedByDir[0] = b0;
                if (opt.FlipLeft) bakedByDir[6] = BakeAll(base0, opt.Scale, true);
            }
            else
            {
                foreach (int d in dirsToWrite)
                {
                    string[] dirFiles = null;
                    if (opt.DirPngPaths != null)
                    {
                        // DirPngPaths indexed by direction index: for NDirs=4 indices are 0..3 mapping to d 0,2,4,6; for 8: 0..7
                        int slot = (opt.NDirs == 4) ? (d / 2) : d;
                        if (slot >= 0 && slot < opt.DirPngPaths.Length) dirFiles = opt.DirPngPaths[slot];
                    }
                    if (dirFiles == null || dirFiles.Length == 0)
                    {
                        // Reuse shared0 sequence if this direction not provided
                        bakedByDir[d] = BakeAll(base0, opt.Scale, false);
                    }
                    else
                    {
                        List<Bitmap> tmpB = LoadBitmapSequence(null, dirFiles, out gifDelay, null);
                        List<Bitmap> baked = BakeAll(tmpB, opt.Scale, false);
                        foreach (Bitmap tb in tmpB) tb.Dispose();
                        bakedByDir[d] = baked;
                    }
                }
            }
            foreach (Bitmap b in sharedOwned) b.Dispose();

            // Normalize all written direction lists to the same frame count so Clips.Count never exceeds frames.Length.
            int minCount = int.MaxValue;
            foreach (KeyValuePair<int, List<Bitmap>> kv in bakedByDir) minCount = Math.Min(minCount, kv.Value.Count);
            if (minCount <= 0) minCount = refFrameCount > 0 ? refFrameCount : 1;

            foreach (KeyValuePair<int, List<Bitmap>> kv in bakedByDir)
            {
                List<Bitmap> aligned = AlignFrameCount(kv.Value, minCount);
                for (int i = 0; i < aligned.Count; i++)
                {
                    string fp = clipPrefix.Substring(0, clipPrefix.Length - 0); // base without ext
                    string path = Path.Combine(framesTmp, string.Format("{0}_{1}_{2}.png", clipKey, kv.Key, i));
                    aligned[i].Save(path, ImageFormat.Png);
                    if (!object.ReferenceEquals(aligned[i], kv.Value[i % kv.Value.Count])) aligned[i].Dispose();
                }
                foreach (Bitmap b in kv.Value) b.Dispose();
            }
            bakedByDir.Clear();

            // Move frames into final directory atomically per-file (overwrite cleanly)
            string finalFrames = Path.Combine(finalDir, "frames");
            Directory.CreateDirectory(finalFrames);
            foreach (string f in Directory.GetFiles(framesTmp, "*.png"))
            {
                string dest = Path.Combine(finalFrames, Path.GetFileName(f));
                File.Copy(f, dest, true);
            }
            try { Directory.Delete(tmpDir, true); } catch { }

            CustomActionItem existing = existingId != null ? GetCustomAction(existingId) : null;
            CustomActionItem item = new CustomActionItem
            {
                Id = id,
                Mode = isOverride ? "override" : "new",
                TargetClip = isOverride ? opt.TargetClip : id,
                Title = ValidateName(opt.Title, isOverride ? ("替换 " + opt.TargetClip) : "自定义动作"),
                Count = minCount,
                Duration = Math.Max(0.1, minCount * (usedFrameMs / 1000.0)),
                Loop = opt.Loop,
                NDirs = opt.NDirs,
                Speed = 1.0,
                Scale = 1.0, // baked into PNGs
                NextClip = string.IsNullOrEmpty(opt.NextClip) ? "idle" : opt.NextClip,
                SoundRel = existing != null ? existing.SoundRel : "",
                TriggerHotkey = existing != null ? existing.TriggerHotkey : 0,
                TriggerClick = existing != null ? existing.TriggerClick : "none",
                InRandomPool = existing != null ? existing.InRandomPool : false,
                PoolWeight = existing != null ? existing.PoolWeight : 3,
                HeadX = opt.HeadX, HeadY = opt.HeadY, HeadRx = opt.HeadRx, HeadRy = opt.HeadRy,
                FlipLeft = opt.FlipLeft,
                AssetDir = assetDirRel,
                Enabled = true,
                CreatedAt = existing != null ? existing.CreatedAt : DateTime.UtcNow.Ticks
            };
            SaveCustomActionRow(item, existing == null);
            NotifyAssetChanged();
            return item;
        }
        catch
        {
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
            throw;
        }
    }

    private static List<Bitmap> LoadBitmapSequence(string gifPath, string[] pngPaths, out double gifDelayMs, List<Bitmap> sharedOwnedToFill)
    {
        gifDelayMs = 80;
        List<Bitmap> owned = new List<Bitmap>();
        List<Bitmap> result = new List<Bitmap>();
        if (!string.IsNullOrEmpty(gifPath))
        {
            List<Bitmap> gf = ExtractGifFrames(gifPath, out gifDelayMs);
            // Apply frame-limit sampling from ExtractGifFrames (it already caps to 48 if >48? ensure <=48 here)
            if (gf.Count > 48)
            {
                List<Bitmap> sub = new List<Bitmap>();
                for (int i = 0; i < 48; i++) sub.Add(gf[(int)Math.Round(i * (gf.Count - 1.0) / 47.0)]);
                foreach (Bitmap b in gf) if (!sub.Contains(b)) b.Dispose();
                gf = sub;
            }
            foreach (Bitmap b in gf)
            {
                owned.Add(b); result.Add(b);
                if (sharedOwnedToFill != null) sharedOwnedToFill.Add(b);
            }
            return result;
        }
        List<string> sorted = SortPngPathsNaturally(pngPaths ?? new string[0]);
        foreach (string p in sorted)
        {
            try
            {
                using (Image img = LoadImageFileSafe(p))
                {
                    Bitmap copy = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(copy)) g.DrawImage(img, 0, 0, img.Width, img.Height);
                    owned.Add(copy); result.Add(copy);
                    if (sharedOwnedToFill != null) sharedOwnedToFill.Add(copy);
                }
            }
            catch { }
        }
        return result;
    }

    private static List<Bitmap> BakeAll(List<Bitmap> srcList, double scale, bool flipX)
    {
        List<Bitmap> outp = new List<Bitmap>();
        foreach (Bitmap b in srcList) outp.Add(BakeToStandardCanvas(b, scale, flipX));
        return outp;
    }

    private static List<Bitmap> AlignFrameCount(List<Bitmap> src, int targetCount)
    {
        if (src.Count == targetCount) return src;
        List<Bitmap> outp = new List<Bitmap>();
        for (int i = 0; i < targetCount; i++)
        {
            int si = targetCount <= 1 ? 0 : (int)Math.Round(i * (src.Count - 1.0) / (targetCount - 1.0));
            if (si < 0) si = 0; if (si >= src.Count) si = src.Count - 1;
            Bitmap nb = new Bitmap(300, 300, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(nb)) g.DrawImage(src[si], 0, 0, 300, 300);
            outp.Add(nb);
        }
        return outp;
    }

    private void SaveCustomActionRow(CustomActionItem a, bool insertNew)
    {
        lock (syncRoot)
        {
            if (insertNew)
            {
                actions.RemoveAll(delegate(CustomActionItem x) { return x.Id == a.Id; });
                actions.Add(a.Clone());
                if (UseSqlite)
                    db.ExecNonQuery("INSERT INTO custom_actions(id,mode,target_clip,title,count,duration,loop,n_dirs,speed,scale,next_clip,sound_rel,trigger_hotkey,trigger_click,in_random_pool,pool_weight,head_x,head_y,head_rx,head_ry,asset_dir,enabled,created_at,flip_left) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p19,@p20,@p21,@p22,@p23)",
                        a.Id, a.Mode, a.TargetClip, a.Title, a.Count, a.Duration, a.Loop ? 1 : 0, a.NDirs, a.Speed, a.Scale, a.NextClip ?? "idle", a.SoundRel ?? "",
                        a.TriggerHotkey, a.TriggerClick ?? "none", a.InRandomPool ? 1 : 0, a.PoolWeight, a.HeadX, a.HeadY, a.HeadRx, a.HeadRy, a.AssetDir, a.Enabled ? 1 : 0, a.CreatedAt, a.FlipLeft ? 1 : 0);
            }
            else
            {
                for (int i = 0; i < actions.Count; i++) if (actions[i].Id == a.Id) actions[i] = a.Clone();
                if (UseSqlite)
                    db.ExecNonQuery("UPDATE custom_actions SET mode=@p1,target_clip=@p2,title=@p3,count=@p4,duration=@p5,loop=@p6,n_dirs=@p7,speed=@p8,scale=@p9,next_clip=@p10,sound_rel=@p11,trigger_hotkey=@p12,trigger_click=@p13,in_random_pool=@p14,pool_weight=@p15,head_x=@p16,head_y=@p17,head_rx=@p18,head_ry=@p19,asset_dir=@p20,enabled=@p21,flip_left=@p22 WHERE id=@p0",
                        a.Id, a.Mode, a.TargetClip, a.Title, a.Count, a.Duration, a.Loop ? 1 : 0, a.NDirs, a.Speed, a.Scale, a.NextClip ?? "idle", a.SoundRel ?? "",
                        a.TriggerHotkey, a.TriggerClick ?? "none", a.InRandomPool ? 1 : 0, a.PoolWeight, a.HeadX, a.HeadY, a.HeadRx, a.HeadRy, a.AssetDir, a.Enabled ? 1 : 0, a.FlipLeft ? 1 : 0);
            }
            if (!UseSqlite) SaveJsonSnapshot();
        }
        NotifyAssetChanged();
    }

    public void UpdateCustomActionMeta(CustomActionItem updated)
    {
        if (updated == null) return;
        updated.Title = ValidateName(updated.Title, "自定义动作");
        updated.PoolWeight = Math.Max(1, Math.Min(10, updated.PoolWeight));
        if (updated.Duration <= 0.05) updated.Duration = 0.5;
        if (updated.Speed <= 0.05) updated.Speed = 1.0;
        SaveCustomActionRow(updated, false);
    }

    public void SetCustomActionEnabled(string id, bool enabled)
    {
        CustomActionItem a = GetCustomAction(id);
        if (a == null) return;
        a.Enabled = enabled;
        UpdateCustomActionMeta(a);
    }

    public void SetCustomActionHotkey(string id, int encodedHotkey)
    {
        string err = ValidateHotkey(encodedHotkey, id);
        if (err != null) throw new InvalidDataException(err);
        CustomActionItem a = GetCustomAction(id);
        if (a == null) return;
        a.TriggerHotkey = encodedHotkey;
        UpdateCustomActionMeta(a);
    }

    public void SetCustomActionSound(string id, string audioFilePath)
    {
        CustomActionItem a = GetCustomAction(id);
        if (a == null) return;
        if (string.IsNullOrEmpty(audioFilePath))
        {
            a.SoundRel = "";
        }
        else
        {
            if (!File.Exists(audioFilePath)) throw new FileNotFoundException("找不到音频文件");
            string ext = Path.GetExtension(audioFilePath).ToLowerInvariant();
            if (ext != ".wav" && ext != ".mp3") throw new InvalidDataException("专属配音仅支持 .wav 或 .mp3");
            if (new FileInfo(audioFilePath).Length > 5L * 1024 * 1024) throw new InvalidDataException("音频超过 5MB 上限");
            byte[] bytes = File.ReadAllBytes(audioFilePath);
            string rel = "sounds/" + Sha256OfBytes(bytes).Substring(0, 16) + ext;
            string dest = AbsFromRel(rel);
            if (!File.Exists(dest)) File.WriteAllBytes(dest, bytes);
            a.SoundRel = rel;
        }
        UpdateCustomActionMeta(a);
    }

    public void DeleteCustomAction(string id)
    {
        CustomActionItem a = GetCustomAction(id);
        lock (syncRoot)
        {
            actions.RemoveAll(delegate(CustomActionItem x) { return x.Id == id; });
            if (UseSqlite) db.ExecNonQuery("DELETE FROM custom_actions WHERE id=@p0", id);
            else SaveJsonSnapshot();
        }
        if (a != null && !string.IsNullOrEmpty(a.AssetDir))
        {
            string dirAbs = AbsFromRel(a.AssetDir);
            try { if (Directory.Exists(dirAbs)) Directory.Delete(dirAbs, true); } catch { }
        }
        NotifyAssetChanged();
    }

    // List frame PNGs on disk for an action item for a given dir8 (falls back cleanly to available direction).
    public List<string> GetActionFramePaths(CustomActionItem item, int dir8)
    {
        List<string> outp = new List<string>();
        if (item == null || string.IsNullOrEmpty(item.AssetDir)) return outp;
        string fdir = Path.Combine(AbsFromRel(item.AssetDir), "frames");
        string clip = item.ClipKey;
        int d = item.NDirs == 1 ? 0 : (item.NDirs == 4 ? (dir8 & ~1) : (dir8 & 7));
        if (item.NDirs == 1 && item.FlipLeft && (d == 5 || d == 6 || d == 7) && File.Exists(Path.Combine(fdir, string.Format("{0}_{1}_0.png", clip, 6))))
            d = 6;
        string probe = Path.Combine(fdir, string.Format("{0}_{1}_0.png", clip, d));
        int actualD = d;
        if (!File.Exists(probe))
        {
            if (item.NDirs == 1) actualD = 0;
            else
            {
                // Prefer nearest sibling direction available on disk (e.g. mirrored left 4 when 6 absent)
                int bestD = -1, bestDist = 999;
                for (int cand = 0; cand < 8; cand++)
                {
                    if (!File.Exists(Path.Combine(fdir, string.Format("{0}_{1}_0.png", clip, cand)))) continue;
                    int dist = Math.Min((cand - d + 8) % 8, (d - cand + 8) % 8);
                    if (dist < bestDist) { bestDist = dist; bestD = cand; }
                }
                actualD = bestD >= 0 ? bestD : 0;
            }
        }
        for (int i = 0; i < 512; i++)
        {
            string fp = Path.Combine(fdir, string.Format("{0}_{1}_{2}.png", clip, actualD, i));
            if (!File.Exists(fp)) break;
            outp.Add(fp);
        }
        return outp;
    }

    // ---------------- Custom 2D models / skin packs ----------------

    public List<CustomModelItem> GetModels()
    {
        lock (syncRoot)
        {
            List<CustomModelItem> r = new List<CustomModelItem>();
            foreach (CustomModelItem m in models) r.Add(CloneModel(m));
            return r;
        }
    }

    private static CustomModelItem CloneModel(CustomModelItem m)
    {
        CustomModelItem c = new CustomModelItem { Id = m.Id, Name = m.Name, BaseCoat = m.BaseCoat, CoverRel = m.CoverRel, IsActive = m.IsActive, CreatedAt = m.CreatedAt };
        foreach (ModelEntryItem e in m.Entries)
            c.Entries.Add(new ModelEntryItem { ModelId = e.ModelId, Clip = e.Clip, FrameCount = e.FrameCount, Duration = e.Duration, Loop = e.Loop, NDirs = e.NDirs, Scale = e.Scale, HasCustomFrames = e.HasCustomFrames });
        return c;
    }

    public CustomModelItem GetModel(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        lock (syncRoot) foreach (CustomModelItem m in models) if (m.Id == id) return CloneModel(m);
        return null;
    }

    public CustomModelItem GetActiveModel()
    {
        lock (syncRoot) foreach (CustomModelItem m in models) if (m.IsActive) return CloneModel(m);
        return null;
    }

    public ModelEntryItem GetModelEntry(string modelId, string clip)
    {
        lock (syncRoot)
        {
            foreach (CustomModelItem m in models)
                if (m.Id == modelId)
                    foreach (ModelEntryItem e in m.Entries)
                        if (e.Clip == clip && e.HasCustomFrames) return e;
        }
        return null;
    }

    public CustomModelItem CreateModel(string name, string baseCoat)
    {
        if (baseCoat != "white" && baseCoat != "black" && baseCoat != "orange") baseCoat = "white";
        CustomModelItem m = new CustomModelItem
        {
            Id = NewId("m_"), Name = ValidateName(name, "我的外观包"), BaseCoat = baseCoat,
            CoverRel = "", IsActive = false, CreatedAt = DateTime.UtcNow.Ticks
        };
        lock (syncRoot)
        {
            models.Add(m);
            PersistModel(m);
            if (!UseSqlite) SaveJsonSnapshot();
        }
        NotifyAssetChanged();
        return CloneModel(m);
    }

    private void PersistModel(CustomModelItem m)
    {
        if (UseSqlite)
        {
            db.ExecNonQuery("INSERT OR REPLACE INTO custom_models(id,name,base_coat,cover_rel,manifest_json,is_active,created_at) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)",
                m.Id, m.Name, m.BaseCoat, m.CoverRel ?? "", BuildModelManifestJson(m), m.IsActive ? 1 : 0, m.CreatedAt);
            foreach (ModelEntryItem e in m.Entries)
                db.ExecNonQuery("INSERT OR REPLACE INTO model_entries(model_id,clip,frame_count,duration,loop,n_dirs,scale,has_custom_frames) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7)",
                    m.Id, e.Clip, e.FrameCount, e.Duration, e.Loop ? 1 : 0, e.NDirs, e.Scale, e.HasCustomFrames ? 1 : 0);
        }
    }

    public void SetActiveModel(string modelIdOrEmpty)
    {
        lock (syncRoot)
        {
            foreach (CustomModelItem m in models)
            {
                m.IsActive = (!string.IsNullOrEmpty(modelIdOrEmpty) && m.Id == modelIdOrEmpty);
                if (UseSqlite) db.ExecNonQuery("UPDATE custom_models SET is_active=@p0 WHERE id=@p1", m.IsActive ? 1 : 0, m.Id);
            }
            if (!UseSqlite) SaveJsonSnapshot();
        }
        NotifyAssetChanged();
    }

    public void SetModelBaseCoat(string modelId, string baseCoat)
    {
        if (baseCoat != "white" && baseCoat != "black" && baseCoat != "orange") return;
        lock (syncRoot)
        {
            foreach (CustomModelItem m in models) if (m.Id == modelId) { m.BaseCoat = baseCoat; PersistModel(m); }
            if (!UseSqlite) SaveJsonSnapshot();
        }
        NotifyAssetChanged();
    }

    public void ImportModelClip(string modelId, string clip, ModelClipImportOptions opt)
    {
        CustomModelItem m = GetModel(modelId);
        if (m == null) throw new FileNotFoundException("未找到该外观包");
        if (!Clips.All.ContainsKey(clip)) throw new InvalidDataException("未知动作：" + clip);
        string modelDir = Path.Combine(ModelsDir, modelId, "frames");
        Directory.CreateDirectory(modelDir);

        double gifDelay = 80;
        List<Bitmap> ownedShared = new List<Bitmap>();
        Dictionary<int, List<Bitmap>> baked = new Dictionary<int, List<Bitmap>>();
        int[] dirs = opt.NDirs == 8 ? new int[] { 0, 1, 2, 3, 4, 5, 6, 7 } : (opt.NDirs == 4 ? new int[] { 0, 2, 4, 6 } : new int[] { 0 });
        foreach (int d in dirs)
        {
            string[] pngsForD = opt.PngPaths;
            if (opt.DirPngPaths != null)
            {
                int slot = opt.NDirs == 4 ? (d / 2) : (opt.NDirs == 8 ? d : 0);
                if (slot >= 0 && slot < opt.DirPngPaths.Length && opt.DirPngPaths[slot] != null && opt.DirPngPaths[slot].Length > 0)
                    pngsForD = opt.DirPngPaths[slot];
            }
            List<Bitmap> seq = LoadBitmapSequence((d == 0 || opt.NDirs == 1 || pngsForD == opt.PngPaths) ? opt.GifPath : null, pngsForD, out gifDelay, ownedShared);
            List<Bitmap> bb = BakeAll(seq, opt.Scale <= 0 ? 1.0 : opt.Scale, false);
            baked[d] = bb;
        }
        // Also mirrored left if single sequence and FlipLeft requested
        if (opt.NDirs == 1 && opt.FlipLeft && baked.ContainsKey(0))
        {
            List<Bitmap> src0 = LoadBitmapSequence(opt.GifPath, opt.PngPaths, out gifDelay, null);
            List<Bitmap> bf = BakeAll(src0, opt.Scale <= 0 ? 1.0 : opt.Scale, true);
            foreach (Bitmap sb in src0) sb.Dispose();
            baked[6] = bf;
        }
        // Deduplicate & dispose ownedShared
        HashSet<Bitmap> seen = new HashSet<Bitmap>();
        foreach (Bitmap b in ownedShared) if (seen.Add(b)) b.Dispose();

        int minCount = int.MaxValue;
        foreach (KeyValuePair<int, List<Bitmap>> kv in baked) minCount = Math.Min(minCount, kv.Value.Count);
        if (minCount <= 0) minCount = 1;

        // Remove old frame files for this clip before writing new set
        foreach (string oldF in Directory.GetFiles(modelDir, clip + "_*.png")) TryDeleteFile(oldF);

        foreach (KeyValuePair<int, List<Bitmap>> kv in baked)
        {
            List<Bitmap> aligned = AlignFrameCount(kv.Value, minCount);
            for (int i = 0; i < aligned.Count; i++)
            {
                aligned[i].Save(Path.Combine(modelDir, string.Format("{0}_{1}_{2}.png", clip, kv.Key, i)), ImageFormat.Png);
                aligned[i].Dispose();
            }
        }

        // Also generate cover.png from walk dir0 frame0 if no cover yet
        string coverAbs = Path.Combine(ModelsDir, modelId, "cover.png");
        string coverRel = m.CoverRel;
        if (!File.Exists(coverAbs))
        {
            string fp0 = Path.Combine(modelDir, string.Format("{0}_{1}_0.png", clip, 0));
            if (File.Exists(fp0)) { File.Copy(fp0, coverAbs, true); coverRel = "models/" + modelId + "/cover.png"; }
        }

        double dur = opt.DurationSec > 0 ? opt.DurationSec : (minCount * ((opt.FrameMs > 0 ? opt.FrameMs : gifDelay) / 1000.0));
        bool loop = opt.LoopOverride.HasValue ? opt.LoopOverride.Value : Clips.All[clip].Loop;
        ModelEntryItem entry = new ModelEntryItem
        {
            ModelId = modelId, Clip = clip, FrameCount = minCount, Duration = Math.Max(0.1, dur),
            Loop = loop, NDirs = opt.NDirs, Scale = opt.Scale <= 0 ? 1.0 : opt.Scale, HasCustomFrames = true
        };

        lock (syncRoot)
        {
            foreach (CustomModelItem mm in models)
            {
                if (mm.Id == modelId) continue;
            }
            for (int i = 0; i < models.Count; i++)
            {
                if (models[i].Id != modelId) continue;
                models[i].Entries.RemoveAll(delegate(ModelEntryItem e) { return e.Clip == clip; });
                models[i].Entries.Add(entry);
                models[i].CoverRel = coverRel;
            }
            foreach (CustomModelItem mm in models) if (mm.Id == modelId) PersistModel(mm);
            if (!UseSqlite) SaveJsonSnapshot();
        }
        NotifyAssetChanged();
    }

    public void ClearModelClip(string modelId, string clip)
    {
        string modelDir = Path.Combine(ModelsDir, modelId, "frames");
        lock (syncRoot)
        {
            foreach (CustomModelItem m in models)
                if (m.Id == modelId) m.Entries.RemoveAll(delegate(ModelEntryItem e) { return e.Clip == clip; });
            if (UseSqlite)
            {
                db.ExecNonQuery("DELETE FROM model_entries WHERE model_id=@p0 AND clip=@p1", modelId, clip);
                PersistAllModelsMetaOnly();
            }
            else SaveJsonSnapshot();
        }
        if (Directory.Exists(modelDir))
            foreach (string f in Directory.GetFiles(modelDir, clip + "_*.png")) TryDeleteFile(f);
        NotifyAssetChanged();
    }

    private void PersistAllModelsMetaOnly()
    {
        foreach (CustomModelItem m in models)
            db.ExecNonQuery("INSERT OR REPLACE INTO custom_models(id,name,base_coat,cover_rel,manifest_json,is_active,created_at) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)",
                m.Id, m.Name, m.BaseCoat, m.CoverRel ?? "", BuildModelManifestJson(m), m.IsActive ? 1 : 0, m.CreatedAt);
    }

    public void RenameModel(string modelId, string newName)
    {
        string clean = ValidateName(newName, "我的外观包");
        lock (syncRoot)
        {
            foreach (CustomModelItem m in models) if (m.Id == modelId) { m.Name = clean; PersistModel(m); }
            if (!UseSqlite) SaveJsonSnapshot();
        }
    }

    public void DeleteModel(string modelId)
    {
        string modelDir = Path.Combine(ModelsDir, modelId);
        lock (syncRoot)
        {
            models.RemoveAll(delegate(CustomModelItem m) { return m.Id == modelId; });
            if (UseSqlite)
            {
                db.ExecNonQuery("DELETE FROM model_entries WHERE model_id=@p0", modelId);
                db.ExecNonQuery("DELETE FROM custom_models WHERE id=@p0", modelId);
            }
            else SaveJsonSnapshot();
        }
        try { if (Directory.Exists(modelDir)) Directory.Delete(modelDir, true); } catch { }
        NotifyAssetChanged();
    }

    public List<string> GetModelFramePaths(CustomModelItem m, string clip, int dir8)
    {
        List<string> outp = new List<string>();
        if (m == null || string.IsNullOrEmpty(m.Id)) return outp;
        ModelEntryItem entry = null;
        foreach (ModelEntryItem e in m.Entries) if (e.Clip == clip && e.HasCustomFrames) { entry = e; break; }
        if (entry == null) return outp;
        string fdir = Path.Combine(ModelsDir, m.Id, "frames");
        int d = entry.NDirs == 1 ? 0 : (entry.NDirs == 4 ? (dir8 & ~1) : (dir8 & 7));
        int actualD = d;
        if (!File.Exists(Path.Combine(fdir, string.Format("{0}_{1}_0.png", clip, actualD))))
        {
            if (entry.NDirs == 1) actualD = 0;
            else
            {
                int bestD = -1, bestDist = 999;
                for (int cand = 0; cand < 8; cand++)
                {
                    if (!File.Exists(Path.Combine(fdir, string.Format("{0}_{1}_0.png", clip, cand)))) continue;
                    int dist = Math.Min((cand - d + 8) % 8, (d - cand + 8) % 8);
                    if (dist < bestDist) { bestDist = dist; bestD = cand; }
                }
                actualD = bestD >= 0 ? bestD : 0;
            }
        }
        for (int i = 0; i < entry.FrameCount; i++)
        {
            string fp = Path.Combine(fdir, string.Format("{0}_{1}_{2}.png", clip, actualD, i));
            if (!File.Exists(fp)) break;
            outp.Add(fp);
        }
        return outp;
    }

    private string BuildModelManifestJson(CustomModelItem m)
    {
        Dictionary<string, object> manifest = new Dictionary<string, object>();
        manifest["type"] = "catcursor_model";
        manifest["version"] = 2;
        manifest["name"] = m.Name;
        manifest["base_coat"] = m.BaseCoat;
        manifest["credit"] = "Skin made with Cat Cursor for Windows (original design credit: Bitan Paul)";
        List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
        foreach (ModelEntryItem e in m.Entries)
        {
            Dictionary<string, object> ed = new Dictionary<string, object>();
            ed["clip"] = e.Clip; ed["count"] = e.FrameCount; ed["duration"] = e.Duration; ed["loop"] = e.Loop; ed["n_dirs"] = e.NDirs;
            list.Add(ed);
        }
        manifest["clips"] = list;
        return new JavaScriptSerializer().Serialize(manifest);
    }

    // ---------------- ZIP export / import (models & actions) ----------------

    public void ExportModelZip(string modelId, string zipPath)
    {
        CustomModelItem m = GetModel(modelId);
        if (m == null) throw new FileNotFoundException("未找到该外观包");
        if (File.Exists(zipPath)) File.Delete(zipPath);
        using (ZipArchive za = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            za.CreateEntryFromFileSafe(Path.Combine(ModelsDir, modelId, "frames"), "frames");
            string coverAbs = Path.Combine(ModelsDir, modelId, "cover.png");
            if (!File.Exists(coverAbs))
            {
                string fallbackCover = Path.Combine(BaseDir, "frames", m.BaseCoat, "idle_0_0.png");
                if (File.Exists(fallbackCover)) coverAbs = fallbackCover;
            }
            if (File.Exists(coverAbs)) za.CreateEntryFromFile(coverAbs, "cover.png");
            string manifest = BuildModelManifestJson(m);
            ZipArchiveEntry me = za.CreateEntry("manifest.json", CompressionLevel.Optimal);
            using (StreamWriter sw = new StreamWriter(me.Open(), Encoding.UTF8)) sw.Write(manifest);
        }
    }

    public CustomModelItem ImportModelZip(string zipPath)
    {
        string tmp = ExtractZipSafely(zipPath);
        try
        {
            string manifestPath = Path.Combine(tmp, "manifest.json");
            if (!File.Exists(manifestPath)) throw new InvalidDataException("ZIP 内缺少 manifest.json，不是有效的 Cat Cursor 皮肤包");
            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> manifest = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(manifestPath, Encoding.UTF8));
            if (manifest == null || !manifest.ContainsKey("type") || manifest["type"].ToString() != "catcursor_model")
                throw new InvalidDataException("manifest.json 类型不是 Cat Cursor 皮肤包（catcursor_model）");
            string name = manifest.ContainsKey("name") ? Convert.ToString(manifest["name"]) : "导入的外观包";
            string baseCoat = manifest.ContainsKey("base_coat") ? Convert.ToString(manifest["base_coat"]) : "white";
            CustomModelItem created = CreateModel(name, baseCoat);
            string srcFrames = Path.Combine(tmp, "frames");
            string dstFrames = Path.Combine(ModelsDir, created.Id, "frames");
            string srcCover = Path.Combine(tmp, "cover.png");
            if (File.Exists(srcCover)) { Directory.CreateDirectory(Path.Combine(ModelsDir, created.Id)); File.Copy(srcCover, Path.Combine(ModelsDir, created.Id, "cover.png"), true); }

            Dictionary<string, Dictionary<string, object>> clipMeta = new Dictionary<string, Dictionary<string, object>>();
            if (manifest.ContainsKey("clips") && manifest["clips"] is System.Collections.ArrayList)
            {
                foreach (object o in (System.Collections.ArrayList)manifest["clips"])
                {
                    Dictionary<string, object> d = o as Dictionary<string, object>;
                    if (d != null && d.ContainsKey("clip")) clipMeta[Convert.ToString(d["clip"])] = d;
                }
            }
            if (Directory.Exists(srcFrames))
            {
                Directory.CreateDirectory(dstFrames);
                foreach (string f in Directory.GetFiles(srcFrames, "*.png"))
                    File.Copy(f, Path.Combine(dstFrames, Path.GetFileName(f)), true);
            }
            // Rebuild entries by scanning clip keys present on disk
            HashSet<string> clipSet = new HashSet<string>();
            if (Directory.Exists(dstFrames))
                foreach (string f in Directory.GetFiles(dstFrames, "*_*.png"))
                {
                    string fn = Path.GetFileNameWithoutExtension(f);
                    int lastU = fn.LastIndexOf('_');
                    if (lastU <= 0) continue;
                    string beforeLast = fn.Substring(0, lastU);
                    int secondU = beforeLast.LastIndexOf('_');
                    if (secondU <= 0) continue;
                    clipSet.Add(beforeLast.Substring(0, secondU));
                }
            foreach (string clip in clipSet)
            {
                // Count max direction 0 or 0,2,4,6 frames
                int count = 0; while (File.Exists(Path.Combine(dstFrames, string.Format("{0}_{1}_{2}.png", clip, 0, count)))) count++;
                int maxD = 0;
                for (int d = 0; d < 8; d++) if (File.Exists(Path.Combine(dstFrames, string.Format("{0}_{1}_0.png", clip, d)))) { maxD = Math.Max(maxD, d + 1); }
                int nDirs = maxD > 4 ? 8 : (maxD > 2 ? 4 : 1);
                ModelEntryItem me = new ModelEntryItem { ModelId = created.Id, Clip = clip, FrameCount = Math.Max(1, count), NDirs = nDirs, HasCustomFrames = true };
                Dictionary<string, object> cm;
                if (clipMeta.TryGetValue(clip, out cm))
                {
                    if (cm.ContainsKey("duration")) me.Duration = Convert.ToDouble(cm["duration"]);
                    if (cm.ContainsKey("loop")) me.Loop = Convert.ToBoolean(cm["loop"]);
                    if (cm.ContainsKey("n_dirs")) me.NDirs = Convert.ToInt32(cm["n_dirs"]);
                }
                else if (Clips.All.ContainsKey(clip)) { me.Duration = Clips.All[clip].Duration; me.Loop = Clips.All[clip].Loop; }
                if (me.Duration <= 0) me.Duration = me.FrameCount * 0.08;
                lock (syncRoot)
                {
                    for (int i = 0; i < models.Count; i++)
                    {
                        if (models[i].Id != created.Id) continue;
                        models[i].Entries.RemoveAll(delegate(ModelEntryItem e) { return e.Clip == clip; });
                        models[i].Entries.Add(me);
                        if (string.IsNullOrEmpty(models[i].CoverRel)) models[i].CoverRel = "models/" + created.Id + "/cover.png";
                    }
                }
            }
            lock (syncRoot)
            {
                foreach (CustomModelItem mm in models) if (mm.Id == created.Id) PersistModel(mm);
                if (!UseSqlite) SaveJsonSnapshot();
            }
            NotifyAssetChanged();
            return GetModel(created.Id);
        }
        finally { try { Directory.Delete(tmp, true); } catch { } }
    }

    public void ExportActionZip(string actionId, string zipPath)
    {
        CustomActionItem a = GetCustomAction(actionId);
        if (a == null) throw new FileNotFoundException("未找到该自定义动作");
        if (File.Exists(zipPath)) File.Delete(zipPath);
        using (ZipArchive za = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            za.CreateEntryFromFileSafe(Path.Combine(AbsFromRel(a.AssetDir), "frames"), "frames");
            string manifest = new JavaScriptSerializer().Serialize(a);
            ZipArchiveEntry me = za.CreateEntry("manifest.json", CompressionLevel.Optimal);
            using (StreamWriter sw = new StreamWriter(me.Open(), Encoding.UTF8)) sw.Write(manifest);
            if (!string.IsNullOrEmpty(a.SoundRel))
            {
                string sa = AbsFromRel(a.SoundRel);
                if (File.Exists(sa)) za.CreateEntryFromFile(sa, "sounds/" + Path.GetFileName(sa));
            }
        }
    }

    public CustomActionItem ImportActionZip(string zipPath)
    {
        string tmp = ExtractZipSafely(zipPath);
        try
        {
            string mp = Path.Combine(tmp, "manifest.json");
            if (!File.Exists(mp)) throw new InvalidDataException("ZIP 内缺少 manifest.json");
            JavaScriptSerializer ser = new JavaScriptSerializer();
            CustomActionItem a = ser.Deserialize<CustomActionItem>(File.ReadAllText(mp, Encoding.UTF8));
            if (a == null || string.IsNullOrEmpty(a.Title)) throw new InvalidDataException("动作包 manifest 内容无效");
            // Action packs always import as a new action (never silently override a built-in)
            ActionImportOptions opt = new ActionImportOptions();
            opt.Mode = "new";
            opt.Title = a.Title + "（导入）";
            string fdir = Path.Combine(tmp, "frames");
            List<string> dir0Files = new List<string>();
            if (Directory.Exists(fdir))
                for (int i = 0; i < 512; i++)
                {
                    string fp = Path.Combine(fdir, string.Format("{0}_{1}_{2}.png", a.ClipKey, 0, i));
                    if (!File.Exists(fp)) break;
                    dir0Files.Add(fp);
                }
            if (dir0Files.Count == 0) throw new InvalidDataException("动作包内没有可用帧文件");
            opt.PngPaths = dir0Files.ToArray();
            opt.NDirs = 1;
            opt.Loop = a.Loop;
            opt.FrameMs = a.Count > 0 ? (a.Duration * 1000.0 / a.Count) : 80;
            opt.NextClip = a.NextClip;
            CustomActionItem created = CreateOrImportCustomAction(opt, null);
            if (!string.IsNullOrEmpty(a.SoundRel))
            {
                string sndSrc = Path.Combine(tmp, "sounds", Path.GetFileName(a.SoundRel));
                if (File.Exists(sndSrc)) SetCustomActionSound(created.Id, sndSrc);
            }
            CustomActionItem upd = GetCustomAction(created.Id);
            upd.TriggerClick = "none"; upd.TriggerHotkey = 0; // avoid importing hotkey collisions from other PCs
            UpdateCustomActionMeta(upd);
            return upd;
        }
        finally { try { Directory.Delete(tmp, true); } catch { } }
    }

    internal static string ExtractZipSafely(string zipPath)
    {
        if (!File.Exists(zipPath)) throw new FileNotFoundException("找不到 ZIP 文件", zipPath);
        string tmpRoot = Path.Combine(Path.GetTempPath(), "cc_zimp_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmpRoot);
        string fullTmpRoot = Path.GetFullPath(tmpRoot);
        string prefixCheck = fullTmpRoot.EndsWith(Path.DirectorySeparatorChar.ToString()) ? fullTmpRoot : fullTmpRoot + Path.DirectorySeparatorChar;
        try
        {
            using (ZipArchive za = ZipFile.OpenRead(zipPath))
            {
                if (za.Entries.Count > 5000) throw new InvalidDataException("ZIP 内文件过多（上限 5000 个条目）");
                long totalBytes = 0;
                foreach (ZipArchiveEntry e in za.Entries)
                {
                    totalBytes += e.Length;
                    if (totalBytes > 200L * 1024 * 1024) throw new InvalidDataException("ZIP 解压后总大小超过 200MB 安全上限，已拒绝导入");
                }
                foreach (ZipArchiveEntry e in za.Entries)
                {
                    string relNorm = (e.FullName ?? "").Replace('\\', '/');
                    if (relNorm.Contains("..")) throw new InvalidDataException("ZIP 包含非法目录穿越路径（" + e.FullName + "），已安全拦截");
                    string destFull = Path.GetFullPath(Path.Combine(fullTmpRoot, relNorm.Replace('/', Path.DirectorySeparatorChar)));
                    if (!destFull.StartsWith(prefixCheck, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("ZIP 包含越界路径（" + e.FullName + "），已安全拦截");
                    if (string.IsNullOrEmpty(e.Name)) { Directory.CreateDirectory(destFull); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(destFull));
                    e.ExtractToFile(destFull, true);
                }
            }
            return fullTmpRoot;
        }
        catch { try { Directory.Delete(fullTmpRoot, true); } catch { } throw; }
    }

    private static void TryDeleteFile(string path)
    {
        try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); } catch { }
    }
}

internal static class ZipExtensionsLite
{
    public static void CreateEntryFromFileSafe(this ZipArchive za, string srcDir, string entryRoot)
    {
        if (!Directory.Exists(srcDir)) return;
        foreach (string f in Directory.GetFiles(srcDir, "*.png"))
            za.CreateEntryFromFile(f, entryRoot + "/" + Path.GetFileName(f), CompressionLevel.Optimal);
    }
}

// ---------------- MCI (winmm.dll) helper for MP3 & non-PCM16 WAV playback ----------------

internal static class CustomMci
{
    [System.Runtime.InteropServices.DllImport("winmm.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int mciSendString(string command, StringBuilder buffer, int bufferSize, IntPtr hwndCallback);

    private static int aliasCounter = 1000;
    private static readonly List<string> activeAliases = new List<string>();
    private static readonly Dictionary<string, int> slotPlayingCount = new Dictionary<string, int>();

    private static string QuotePath(string p) { return "\"" + p.Replace("\"", "") + "\""; }

    public static bool TryGetLengthMs(string path, bool isMp3, out int lengthMs)
    {
        lengthMs = 0;
        string alias = "cclen" + System.Threading.Interlocked.Increment(ref aliasCounter).ToString();
        try
        {
            string typeFlag = isMp3 ? "mpegvideo" : "waveaudio";
            int err = mciSendString("open " + QuotePath(path) + " type " + typeFlag + " alias " + alias, null, 0, IntPtr.Zero);
            if (err != 0)
            {
                // Retry without explicit type so Windows MCI auto-detects
                err = mciSendString("open " + QuotePath(path) + " alias " + alias, null, 0, IntPtr.Zero);
                if (err != 0) return false;
            }
            try
            {
                StringBuilder sb = new StringBuilder(64);
                int e2 = mciSendString("status " + alias + " length", sb, sb.Capacity, IntPtr.Zero);
                if (e2 == 0) int.TryParse(sb.ToString(), out lengthMs);
            }
            finally { mciSendString("close " + alias, null, 0, IntPtr.Zero); }
            return lengthMs > 0;
        }
        catch { return false; }
    }

    // Fire-and-forget playback on a background thread with auto close; limit concurrency per group.
    private static readonly Dictionary<string, int> groupActive = new Dictionary<string, int>();
    private static int totalActive = 0;

    public static void PlayAsync(string filePath, int volume01To1000, string groupKey, int maxConcurrentForGroup)
    {
        string g = groupKey ?? "default";
        lock (groupActive)
        {
            int cur;
            groupActive.TryGetValue(g, out cur);
            int cap = maxConcurrentForGroup <= 0 ? 3 : maxConcurrentForGroup;
            if (cur >= cap || totalActive >= 12) return;
            groupActive[g] = cur + 1;
            totalActive++;
        }
        string alias = "ccplay" + System.Threading.Interlocked.Increment(ref aliasCounter).ToString();
        ThreadPool.QueueUserWorkItem(delegate
        {
            bool opened = false;
            try
            {
                int vol = Math.Max(0, Math.Min(1000, volume01To1000));
                int err = mciSendString("open " + QuotePath(filePath) + " alias " + alias, null, 0, IntPtr.Zero);
                if (err != 0) return;
                opened = true;
                mciSendString("setaudio " + alias + " volume to " + vol.ToString(), null, 0, IntPtr.Zero);
                mciSendString("play " + alias, null, 0, IntPtr.Zero);
                int waited = 0;
                while (waited < 30000)
                {
                    StringBuilder sb = new StringBuilder(32);
                    int se = mciSendString("status " + alias + " mode", sb, sb.Capacity, IntPtr.Zero);
                    if (se != 0) break;
                    string mode = sb.ToString();
                    if (!mode.Equals("playing", StringComparison.OrdinalIgnoreCase)) break;
                    Thread.Sleep(120);
                    waited += 120;
                }
            }
            catch { }
            finally
            {
                if (opened) { try { mciSendString("stop " + alias, null, 0, IntPtr.Zero); mciSendString("close " + alias, null, 0, IntPtr.Zero); } catch { } }
                lock (groupActive)
                {
                    int cur; if (groupActive.TryGetValue(g, out cur)) groupActive[g] = Math.Max(0, cur - 1);
                    if (totalActive > 0) totalActive--;
                }
            }
        });
    }

    public static void StopGroup(string groupKey)
    {
        // Best-effort close currently tracked aliases for immediate silence on slot reset; they also close naturally on end.
        mciSendString("close all", null, 0, IntPtr.Zero);
        lock (groupActive) { groupActive.Clear(); totalActive = 0; }
    }
}
