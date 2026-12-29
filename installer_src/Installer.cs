using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class InstallCore
{
    public static string ExtractPayload(string targetDir, Action<int, string> onProgress)
    {
        Directory.CreateDirectory(targetDir);
        // Stop a pet running from this exact target folder (reinstall case)
        foreach (Process p in Process.GetProcessesByName("CatCursorPet"))
        {
            try
            {
                string dir = Path.GetDirectoryName(p.MainModule.FileName);
                if (string.Equals(dir, targetDir, StringComparison.OrdinalIgnoreCase)) p.Kill();
            }
            catch { }
        }

        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
        {
            if (s == null) throw new Exception("安装包内部资源缺失 (payload.zip)");
            using (ZipArchive zip = new ZipArchive(s, ZipArchiveMode.Read))
            {
                int total = zip.Entries.Count, done = 0;
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string rel = e.FullName.Replace('/', Path.DirectorySeparatorChar);
                    string dest = Path.Combine(targetDir, rel);
                    if (string.IsNullOrEmpty(e.Name))
                    {
                        Directory.CreateDirectory(dest);
                    }
                    else
                    {
                        string parent = Path.GetDirectoryName(dest);
                        if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                        e.ExtractToFileSafe(dest);
                    }
                    done++;
                    if (onProgress != null && (done % 25 == 0 || done == total))
                        onProgress((int)(done * 100L / total), "正在释放文件 " + done + " / " + total);
                }
            }
        }
        string mainExe = Path.Combine(targetDir, "CatCursorPet.exe");
        if (!File.Exists(mainExe)) throw new Exception("安装未完整写入主程序");
        return mainExe;
    }

    public static void CreateShortcut(string lnkPath, string targetPath, string workDir, string iconPath, string desc)
    {
        try
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { targetPath });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconPath });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { desc });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }
        catch (Exception ex)
        {
            throw new Exception("创建快捷方式失败: " + ex.Message);
        }
    }

    public static void RegisterApp(string targetDir, bool autoStart)
    {
        string mainExe = Path.Combine(targetDir, "CatCursorPet.exe");
        string uninstExe = Path.Combine(targetDir, "Uninstall.exe");

        // Desktop shortcut handled by caller
        string smDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "Cat Cursor 小猫光标");
        Directory.CreateDirectory(smDir);
        CreateShortcut(Path.Combine(smDir, "Cat Cursor 小猫光标.lnk"), mainExe, targetDir, mainExe, "Cat Cursor 桌面小猫光标");
        CreateShortcut(Path.Combine(smDir, "卸载 Cat Cursor.lnk"), uninstExe, targetDir, uninstExe, "卸载并恢复默认鼠标");

        using (RegistryKey uk = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\CatCursorPet"))
        {
            uk.SetValue("DisplayName", "Cat Cursor 小猫光标", RegistryValueKind.String);
            uk.SetValue("DisplayVersion", "1.1.0", RegistryValueKind.String);
            uk.SetValue("Publisher", "AKKO", RegistryValueKind.String);
            uk.SetValue("InstallLocation", targetDir, RegistryValueKind.String);
            uk.SetValue("DisplayIcon", mainExe, RegistryValueKind.String);
            uk.SetValue("UninstallString", "\"" + uninstExe + "\"", RegistryValueKind.String);
            uk.SetValue("EstimatedSize", 62000, RegistryValueKind.DWord);
            uk.SetValue("NoModify", 1, RegistryValueKind.DWord);
            uk.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }

        using (RegistryKey rk = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
        {
            if (rk != null)
            {
                if (autoStart) rk.SetValue("CatCursorPet", "\"" + mainExe + "\"", RegistryValueKind.String);
                else if (rk.GetValue("CatCursorPet") != null) rk.DeleteValue("CatCursorPet", false);
            }
        }
    }
}

internal static class ZipExt
{
    public static void ExtractToFileSafe(this ZipArchiveEntry entry, string dest)
    {
        using (Stream src = entry.Open())
        using (FileStream dst = new FileStream(dest, FileMode.Create, FileAccess.Write))
        {
            src.CopyTo(dst);
        }
    }
}

internal class InstallerForm : Form
{
    private TextBox txtDir;
    private CheckBox chkDesktop, chkLaunch, chkAuto;
    private Button btnInstall, btnCancel, btnBrowse;
    private ProgressBar bar;
    private Label lblStatus;
    private bool installing = false;

    public InstallerForm()
    {
        Text = "Cat Cursor 小猫光标 v1.1.0 安装程序";
        try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Size = new Size(640, 570);
        BackColor = Color.White;
        Font = new Font("Microsoft YaHei UI", 9.5f);

        PictureBox pic = new PictureBox();
        pic.Location = new Point(30, 18); pic.Size = new Size(562, 210);
        pic.SizeMode = PictureBoxSizeMode.Zoom;
        try
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("preview.png"))
            {
                if (s != null) pic.Image = Image.FromStream(s);
            }
        }
        catch { }
        Controls.Add(pic);

        Label lblTitle = new Label();
        lblTitle.Text = "Cat Cursor 小猫光标 v1.1.0";
        lblTitle.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
        lblTitle.Location = new Point(30, 238); lblTitle.AutoSize = true;
        Controls.Add(lblTitle);

        Label lblSub = new Label();
        lblSub.Text = "原版 11 动作音效 · 毛线球目录面板 · 驻地抓头拖拽";
        lblSub.ForeColor = Color.FromArgb(95, 95, 105);
        lblSub.Location = new Point(32, 274); lblSub.AutoSize = true;
        Controls.Add(lblSub);

        Label lblDir = new Label();
        lblDir.Text = "安装位置：";
        lblDir.Location = new Point(30, 310); lblDir.AutoSize = true;
        Controls.Add(lblDir);

        txtDir = new TextBox();
        txtDir.Location = new Point(32, 334); txtDir.Size = new Size(455, 26);
        txtDir.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CatCursorPet");
        Controls.Add(txtDir);

        btnBrowse = new Button();
        btnBrowse.Text = "浏览..."; btnBrowse.Size = new Size(88, 28);
        btnBrowse.Location = new Point(497, 333);
        btnBrowse.Click += delegate {
            using (FolderBrowserDialog f = new FolderBrowserDialog())
            {
                f.Description = "选择安装文件夹";
                if (f.ShowDialog() == DialogResult.OK) txtDir.Text = Path.Combine(f.SelectedPath, "CatCursorPet");
            }
        };
        Controls.Add(btnBrowse);

        chkDesktop = new CheckBox();
        chkDesktop.Text = "在桌面创建快捷方式";
        chkDesktop.Checked = true; chkDesktop.AutoSize = true;
        chkDesktop.Location = new Point(32, 374);
        Controls.Add(chkDesktop);

        chkLaunch = new CheckBox();
        chkLaunch.Text = "安装完成后立即运行小猫";
        chkLaunch.Checked = true; chkLaunch.AutoSize = true;
        chkLaunch.Location = new Point(232, 374);
        Controls.Add(chkLaunch);

        chkAuto = new CheckBox();
        chkAuto.Text = "开机自动启动";
        chkAuto.Checked = false; chkAuto.AutoSize = true;
        chkAuto.Location = new Point(472, 374);
        Controls.Add(chkAuto);

        Label lblNote = new Label();
        lblNote.Text = "提示：默认安装在当前用户目录，无需管理员权限。左键托盘图标打开设置面板，右键快捷调节；退出或卸载自动恢复原鼠标。";
        lblNote.ForeColor = Color.FromArgb(110, 110, 118);
        lblNote.Location = new Point(32, 404); lblNote.Size = new Size(560, 42);
        Controls.Add(lblNote);

        bar = new ProgressBar();
        bar.Location = new Point(32, 452); bar.Size = new Size(470, 18);
        bar.Minimum = 0; bar.Maximum = 100; bar.Visible = false;
        Controls.Add(bar);

        lblStatus = new Label();
        lblStatus.Text = ""; lblStatus.ForeColor = Color.FromArgb(70, 70, 70);
        lblStatus.Location = new Point(32, 476); lblStatus.AutoSize = true;
        Controls.Add(lblStatus);

        btnInstall = new Button();
        btnInstall.Text = "立即安装"; btnInstall.Size = new Size(105, 36);
        btnInstall.Location = new Point(395, 492);
        btnInstall.BackColor = Color.FromArgb(245, 158, 66); btnInstall.ForeColor = Color.White;
        btnInstall.FlatStyle = FlatStyle.Flat;
        btnInstall.Click += delegate { StartInstall(); };
        Controls.Add(btnInstall);

        btnCancel = new Button();
        btnCancel.Text = "取消"; btnCancel.Size = new Size(80, 36);
        btnCancel.Location = new Point(512, 492);
        btnCancel.Click += delegate { if (!installing) Close(); };
        Controls.Add(btnCancel);
    }

    private void StartInstall()
    {
        string dir = txtDir.Text.Trim();
        if (dir.Length < 3) { MessageBox.Show("请选择有效的安装目录。"); return; }
        installing = true;
        btnInstall.Enabled = false; btnCancel.Enabled = false; btnBrowse.Enabled = false;
        bar.Visible = true; bar.Value = 0;

        bool desktopSc = chkDesktop.Checked, launchNow = chkLaunch.Checked, autoStart = chkAuto.Checked;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                string mainExe = InstallCore.ExtractPayload(dir, delegate(int pct, string msg)
                {
                    try { BeginInvoke(new Action(delegate { bar.Value = Math.Min(100, pct); lblStatus.Text = msg; })); } catch { }
                });
                if (desktopSc)
                {
                    string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Cat Cursor 小猫光标.lnk");
                    InstallCore.CreateShortcut(lnk, mainExe, dir, mainExe, "Cat Cursor 桌面小猫光标");
                }
                InstallCore.RegisterApp(dir, autoStart);

                BeginInvoke(new Action(delegate
                {
                    bar.Value = 100;
                    lblStatus.Text = "安装完成！";
                    MessageBox.Show(this, "安装完成！\n\n小猫就在桌面右下角托盘里，右键它的小图标可以换白猫/橘猫/黑猫、调大小。\n退出或卸载都会自动恢复你的原装鼠标。", "Cat Cursor 安装完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    if (launchNow) { try { Process.Start(mainExe); } catch { } }
                    Close();
                }));
            }
            catch (Exception ex)
            {
                BeginInvoke(new Action(delegate
                {
                    installing = false;
                    btnInstall.Enabled = true; btnCancel.Enabled = true; btnBrowse.Enabled = true;
                    lblStatus.Text = "安装失败：" + ex.Message;
                    MessageBox.Show(this, "安装过程中出错：\n" + ex.Message, "Cat Cursor", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }));
            }
        });
    }
}

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Headless verification flag used only by QA: --test <dir>
        if (args.Length >= 2 && args[0] == "--test")
        {
            string dir = args[1];
            try
            {
                string mainExe = InstallCore.ExtractPayload(dir, null);
                string lnk = Path.Combine(dir, "test_shortcut.lnk");
                InstallCore.CreateShortcut(lnk, mainExe, dir, mainExe, "test");
                int count = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length;
                File.WriteAllText(Path.Combine(dir, "_install_ok.txt"), "mainExe=" + mainExe + "\nfiles=" + count + "\nlnkExists=" + File.Exists(lnk));
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(dir + "_error.txt"), ex.ToString());
                Environment.Exit(1);
            }
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new InstallerForm());
    }
}
