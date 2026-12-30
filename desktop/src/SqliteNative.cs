using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

// Thin wrapper over Windows built-in winsqlite3.dll (zero external DLLs, keeps single-file exe).
// Uses UTF-16 entry points so Chinese paths and Chinese asset names round-trip losslessly.
internal sealed class SqliteDb : IDisposable
{
    private IntPtr db = IntPtr.Zero;
    private static int nativeProbe = -1;

    private const int SQLITE_OK = 0;
    private const int SQLITE_ROW = 100;
    private const int SQLITE_DONE = 101;
    private const int SQLITE_OPEN_READWRITE = 0x2;
    private const int SQLITE_OPEN_CREATE = 0x4;
    private const int SQLITE_OPEN_FULLMUTEX = 0x10000;
    private static readonly IntPtr SQLITE_TRANSIENT = new IntPtr(-1);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_open16([MarshalAs(UnmanagedType.LPWStr)] string filename, out IntPtr ppDb);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_close_v2(IntPtr db);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    private static extern IntPtr sqlite3_errmsg16(IntPtr db);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_prepare16_v2(IntPtr db, [MarshalAs(UnmanagedType.LPWStr)] string zSql, int nByte, out IntPtr ppStmt, IntPtr pzTail);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_step(IntPtr stmt);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_reset(IntPtr stmt);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_null(IntPtr stmt, int i);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_int64(IntPtr stmt, int i, long val);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_double(IntPtr stmt, int i, double val);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_text16(IntPtr stmt, int i, [MarshalAs(UnmanagedType.LPWStr)] string val, int nByte, IntPtr destructor);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_column_count(IntPtr stmt);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_bind_parameter_count")]
    private static extern int sqlite3_bind_parameter_count(IntPtr stmt);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_bind_parameter_index")]
    private static extern int sqlite3_bind_parameter_index_utf8(IntPtr stmt, byte[] zName);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_column_name16(IntPtr stmt, int i);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_column_type(IntPtr stmt, int i);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern long sqlite3_column_int64(IntPtr stmt, int i);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern double sqlite3_column_double(IntPtr stmt, int i);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_column_text16(IntPtr stmt, int i);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern long sqlite3_last_insert_rowid(IntPtr db);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_changes(IntPtr db);

    public static bool IsNativeAvailable()
    {
        if (nativeProbe >= 0) return nativeProbe == 1;
        IntPtr h = IntPtr.Zero;
        try
        {
            string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string dll = System.IO.Path.Combine(sysDir, "winsqlite3.dll");
            h = Native.LoadLibrary(System.IO.File.Exists(dll) ? dll : "winsqlite3.dll");
            if (h == IntPtr.Zero) { nativeProbe = 0; return false; }
            IntPtr pOpen = GetProcAddressSafe(h, "sqlite3_open16");
            IntPtr pClose = GetProcAddressSafe(h, "sqlite3_close_v2");
            nativeProbe = (pOpen != IntPtr.Zero && pClose != IntPtr.Zero) ? 1 : 0;
        }
        catch { nativeProbe = 0; }
        finally { if (h != IntPtr.Zero) { try { Native.FreeLibrary(h); } catch { } } }
        return nativeProbe == 1;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);
    private static IntPtr GetProcAddressSafe(IntPtr h, string name) { return GetProcAddress(h, name); }

    public string LastError
    {
        get
        {
            try { if (db != IntPtr.Zero) return Marshal.PtrToStringUni(sqlite3_errmsg16(db)); } catch { }
            return "";
        }
    }

    public SqliteDb(string path)
    {
        int rc = sqlite3_open16(path, out db);
        if (rc != SQLITE_OK || db == IntPtr.Zero)
        {
            string msg = LastError;
            if (db != IntPtr.Zero) { sqlite3_close_v2(db); db = IntPtr.Zero; }
            throw new Exception("sqlite3_open16 failed (" + rc + "): " + msg);
        }
        ExecSimple("PRAGMA journal_mode=WAL;");
        ExecSimple("PRAGMA synchronous=NORMAL;");
        ExecSimple("PRAGMA busy_timeout=2000;");
    }

    private void EnsureOpen()
    {
        if (db == IntPtr.Zero) throw new ObjectDisposedException("SqliteDb");
    }

    private IntPtr Prepare(string sql)
    {
        EnsureOpen();
        IntPtr stmt = IntPtr.Zero;
        int rc = sqlite3_prepare16_v2(db, sql, -1, out stmt, IntPtr.Zero);
        if (rc != SQLITE_OK)
        {
            string msg = LastError;
            if (stmt != IntPtr.Zero) sqlite3_finalize(stmt);
            throw new Exception("sqlite3_prepare failed (" + rc + "): " + msg + " SQL=" + Trunc(sql, 160));
        }
        return stmt;
    }

    private static string Trunc(string s, int n) { return s != null && s.Length > n ? s.Substring(0, n) : s; }

    private void Bind(IntPtr stmt, object[] args)
    {
        if (args == null) return;
        int totalParams = 0;
        try { totalParams = sqlite3_bind_parameter_count(stmt); } catch { }
        for (int i = 0; i < args.Length; i++)
        {
            object a = args[i];
            int idx = i + 1;
            if (totalParams > 0)
            {
                try
                {
                    byte[] nameBytes = Encoding.UTF8.GetBytes("@p" + i.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\0");
                    int namedIdx = sqlite3_bind_parameter_index_utf8(stmt, nameBytes);
                    if (namedIdx > 0) idx = namedIdx;
                }
                catch { }
            }
            if (a == null || a is DBNull) { sqlite3_bind_null(stmt, idx); continue; }
            if (a is string)
            {
                string sv = (string)a;
                sqlite3_bind_text16(stmt, idx, sv, Encoding.Unicode.GetByteCount(sv), SQLITE_TRANSIENT);
            }
            else if (a is bool) sqlite3_bind_int64(stmt, idx, ((bool)a) ? 1L : 0L);
            else if (a is int) sqlite3_bind_int64(stmt, idx, (int)a);
            else if (a is long) sqlite3_bind_int64(stmt, idx, (long)a);
            else if (a is double) sqlite3_bind_double(stmt, idx, (double)a);
            else if (a is float) sqlite3_bind_double(stmt, idx, (double)(float)a);
            else sqlite3_bind_text16(stmt, idx, a.ToString(), Encoding.Unicode.GetByteCount(a.ToString()), SQLITE_TRANSIENT);
        }
    }

    private void ExecSimple(string sql)
    {
        ExecNonQuery(sql);
    }

    public void ExecNonQuery(string sql, params object[] args)
    {
        IntPtr stmt = Prepare(sql);
        try
        {
            Bind(stmt, args);
            int rc;
            do { rc = sqlite3_step(stmt); } while (rc == SQLITE_ROW);
            if (rc != SQLITE_DONE) throw new Exception("sqlite3_step failed (" + rc + "): " + LastError);
        }
        finally { sqlite3_finalize(stmt); }
    }

    public List<Dictionary<string, object>> Query(string sql, params object[] args)
    {
        List<Dictionary<string, object>> rows = new List<Dictionary<string, object>>();
        IntPtr stmt = Prepare(sql);
        try
        {
            Bind(stmt, args);
            int nCol = sqlite3_column_count(stmt);
            int rc;
            while ((rc = sqlite3_step(stmt)) == SQLITE_ROW)
            {
                Dictionary<string, object> r = new Dictionary<string, object>();
                for (int c = 0; c < nCol; c++)
                {
                    string name = Marshal.PtrToStringUni(sqlite3_column_name16(stmt, c));
                    int type = sqlite3_column_type(stmt, c);
                    object val;
                    if (type == 1) val = sqlite3_column_int64(stmt, c);
                    else if (type == 2) val = sqlite3_column_double(stmt, c);
                    else if (type == 3)
                    {
                        IntPtr p = sqlite3_column_text16(stmt, c);
                        val = p == IntPtr.Zero ? "" : (Marshal.PtrToStringUni(p) ?? "");
                    }
                    else val = null;
                    r[name] = val;
                }
                rows.Add(r);
            }
            if (rc != SQLITE_DONE) throw new Exception("sqlite3_step(query) failed (" + rc + "): " + LastError);
        }
        finally { sqlite3_finalize(stmt); }
        return rows;
    }

    public void BeginTransaction() { ExecNonQuery("BEGIN IMMEDIATE;"); }
    public void Commit() { ExecNonQuery("COMMIT;"); }
    public void Rollback() { try { ExecNonQuery("ROLLBACK;"); } catch { } }

    public long LastInsertRowId() { return db != IntPtr.Zero ? sqlite3_last_insert_rowid(db) : 0; }
    public int Changes() { return db != IntPtr.Zero ? sqlite3_changes(db) : 0; }

    public void Dispose()
    {
        if (db != IntPtr.Zero) { try { sqlite3_close_v2(db); } catch { } db = IntPtr.Zero; }
    }
}
