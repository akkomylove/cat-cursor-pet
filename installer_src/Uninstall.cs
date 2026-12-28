using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Uninstall
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadCursorFromFile(string path);
    [DllImport("user32.dll")] static extern IntPtr SetSystemCursor(IntPtr hcur, uint id);
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint b, IntPtr c, uint d);

    private static void RestoreCursor(string installDir)
    {
        try
        {
            string orig = @"C:\Windows\cursors\aero_arrow.cur";
            string backup = Path.Combine(installDir, "cursors", "original_arrow.txt");
            if (File.Exists(backup))
            {
                string t = File.ReadAllText(backup, Encoding.UTF8).Trim();
                if (t.Length > 0) orig = t;
            }
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Control Panel\\Cursors", true))
            {
                if (k != null) k.SetValue("Arrow", orig, RegistryValueKind.ExpandString);
            }
            SystemParametersInfo(0x0057, 0, IntPtr.Zero, 3);
            if (File.Exists(orig))
            {
                IntPtr h = LoadCursorFromFile(orig);
                if (h != IntPtr.Zero) SetSystemCursor(h, 32512);
            }
        }
        catch { }
    }

    [STAThread]
    public static void Main(string[] args)
    {
        bool testMode = false;
        string installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        foreach (string a in args)
        {
            if (a == "--test") testMode = true;
        }

        if (!testMode)
        {
            DialogResult r = MessageBox.Show(
                "确定卸载 Cat Cursor 小猫光标吗？\n\n会同时关闭正在运行的小猫、恢复你的系统默认鼠标，并删除快捷方式和安装文件。",
                "卸载 Cat Cursor", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
        }

        // 1. Stop pet
        foreach (Process p in Process.GetProcessesByName("CatCursorPet"))
        {
            try
            {
                // Only kill the instance running from this install dir
                string exe = p.MainModule.FileName;
                if (string.Equals(Path.GetDirectoryName(exe), installDir, StringComparison.OrdinalIgnoreCase))
                    p.Kill();
            }
            catch { }
        }

        // 2. Restore cursor & clean registry entries
        if (!testMode)
        {
            RestoreCursor(installDir);
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (k != null) k.DeleteValue("CatCursorPet", false);
                }
            }
            catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\CatCursorPet", false); } catch { }

            // 3. Remove shortcuts
            try
            {
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Cat Cursor 小猫光标.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
            }
            catch { }
            try
            {
                string smDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "Cat Cursor 小猫光标");
                if (Directory.Exists(smDir)) Directory.Delete(smDir, true);
            }
            catch { }
        }

        if (testMode)
        {
            try { File.WriteAllText(Path.Combine(installDir, "_uninstall_ok.txt"), "ok"); } catch { }
            return;
        }

        // 4. Self-delete install directory after this process exits
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c timeout /t 1 /nobreak >nul & rmdir /s /q \"" + installDir + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            Process.Start(psi);
        }
        catch { }
    }
}
