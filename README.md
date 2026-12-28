# Cat Cursor Pet · Windows 桌面小猫光标

> 一只跟在你鼠标旁边跑、会拍爪、会玩毛线球、打字时躲到一边自娱自乐的桌面小猫。
> Windows 原生桌面宠物程序（C# / WinForms），附带现代化实时预览设置面板与单文件免管理员安装包。

![Cat Cursor Pet 预览](docs/screenshots/preview.png)

## 💡 灵感来源与创意致谢（Inspiration & Credits）

**本项目灵感来源于设计师 Bitan Paul 创作的原创网页互动作品「Cat Cursor」。**

- 原作者：**Bitan Paul**
- 原版官方网站：**https://www.catcursor.space/**
- 原版网页试玩：**https://play.catcursor.space/**

说明：
- 小猫的角色造型、骨骼驱动动作机制、拍爪/伸懒腰/喵叫/睡觉等行为设计，以及「把鼠标指针换成一只跟着跑的小猫」这一核心创意，均源自 Bitan Paul 的 Cat Cursor。
- 本项目（Cat Cursor Pet）是爱好者自制的**非官方 Windows 桌面宠物实现与功能扩展**（增加了原生系统光标替换、鼠标全局钩子互动、毛线球玩耍、打字躲避、多屏混合缩放适配、参数设置中心等桌面端功能），与原作者及官方商业产品无隶属或背书关系。
- 仓库 `desktop/frames/` 中的猫咪动作帧贴图与毛线球贴图，是基于原作角色与骨骼动画机制生成的衍生图像资源，**仅供非商业的学习交流与个人桌面美化使用**；相关角色形象与动画原型的权利归原作者 Bitan Paul 所有。如果你喜欢原版商业作品，请前往官网 [catcursor.space](https://www.catcursor.space/) 支持原作者。

---

## ✨ 功能亮点

### 1. 现代简约设置中心（带实时预览）
右键托盘小猫图标点击「打开设置面板（预览与自定义）…」，或直接**双击托盘小猫图标**打开：

- 所有参数修改**实时应用到桌面小猫并自动保存**。
- 右侧内置类似原网页 Mechanism 面板的预览舞台，支持三种模式：
  - **动作预览**：13 个动作一键试看、八向罗盘调朝向、逐帧前进/后退、帧进度条拖动、0.25x–2x 预览倍速；点「让桌面小猫也来一下」让桌面猫同步表演。
  - **跟手模拟**：鼠标移入舞台直接体验追光标手感，移出舞台后自动巡游演示。
  - **玩球预览**：实时预览拍毛线球全过程，调拍球间隔倍率立刻变速。
- 四个设置页签：
  1. **速度手感**：最大速度、跟手灵敏度、起步刹车柔和度、奔跑触发速度、打字躲避速度、停打返回时间，附三种一键手感预设。
  2. **外观与光标**：白/黑/橘皮肤卡片、小猫大小无级调节（200–520px）、小圆点光标开关与颜色自定义、圆点大小、开机自启。
  3. **动作自定义**：动作播放倍率、待机坐下/躺下等待时间、随机卖萌间隔、点击拍爪与左键动作模式（左右交替/左爪/右爪/双爪）、伸懒腰/喵叫/打瞌睡独立开关。
  4. **毛线球玩法**：快捷键开关、拍球间隔倍率、手动放球/收回与说明；支持一键「恢复全部默认」。

| 速度手感 | 外观与光标 |
| :---: | :---: |
| ![速度手感](docs/screenshots/settings_speed.png) | ![外观与光标](docs/screenshots/settings_look.png) |
| **动作自定义** | **毛线球玩法** |
| ![动作自定义](docs/screenshots/settings_action.png) | ![毛线球玩法](docs/screenshots/settings_yarn.png) |

### 2. 桌面互动与毛线球玩法
- **平滑跟手**：速度驱动步态与迟滞计时器，走跑切换自然，不会来回急冲。
- **Ctrl+Shift + 左键放毛线球**：在鼠标点击处放下毛线球，小猫自己走过去坐下拍球；玩耍期间鼠标正常用，再按一次可换位置。
- **点毛线球收回**：左键点毛线球本身，小猫完整喵一声后恢复跟手（点猫身不会误拦截你的点击）。
- **打字躲到一边玩**（可关闭）：检测到键盘输入时自动躲去底角自娱自乐，点击或停打几秒后平滑回来。
- **多屏与混合缩放适配**：支持主副屏不同 DPI 缩放比例（例如 150% + 100%），鼠标钩子坐标统一按 Per-Monitor V2 物理像素处理。
- **系统光标安全还原**：退出自动恢复原鼠标箭头；若意外强杀，双击安装目录下的「恢复默认鼠标.cmd」即可恢复。

## 📥 下载与安装（普通用户）

前往本仓库的 **[Releases 页面](https://github.com/akkomylove/cat-cursor-pet/releases)** 下载最新安装包：

- 直接运行 `CatCursor_Setup.exe`（推荐）；若通过微信/QQ 传输，可下载 `CatCursor_Setup.zip` 解压后运行。
- 安装到当前用户目录（`%LOCALAPPDATA%\CatCursorPet`），**无需管理员权限**，自动创建开始菜单快捷方式与卸载入口。
- 更多使用细节见 [desktop/使用说明.txt](desktop/使用说明.txt)。

### 快捷键速查
| 快捷键 / 操作 | 效果 |
| --- | --- |
| `Ctrl + Alt + C` | 隐藏 / 显示小猫（隐藏时恢复原系统光标，并自动收回毛线球） |
| `Ctrl + Shift + 左键` | 在点击位置放下毛线球 / 换位置 |
| 左键点毛线球 | 收回毛线球并恢复跟手 |
| 左键 / 右键 / 中键点猫 | 拍爪（可在设置面板改左键模式） |
| 右键托盘小猫图标 | 换肤、设置面板、退出并恢复原鼠标 |

## 🛠 从源码构建（开发者）

项目使用纯 C# 5（.NET Framework 4.x WinForms）编写，**不需要安装 Visual Studio**，Windows 10/11 自带的 `csc.exe` 即可编译。

在仓库根目录打开 PowerShell 运行：

```powershell
.\build.ps1
```

构建脚本会自动完成：
1. 编译 `desktop/Uninstall.exe`（卸载与光标恢复程序）。
2. 编译 `desktop/CatCursorPet.exe`（桌面宠物主程序 + 设置面板）。
3. 将主程序和 `desktop/frames/` 动作帧打包为 `installer_src/payload.zip`（自动排除个人 `settings.txt` 和光标备份）。
4. 编译单文件自解压安装器 `CatCursor_Setup.exe`。

### 目录结构
```text
cat-cursor-pet/
├── desktop/
│   ├── src/
│   │   ├── Native.cs          # Win32 API、分层窗口、鼠标钩子、PMv2 DPI 感知
│   │   ├── PetModels.cs       # 动作定义、自定义光标 .cur 生成器
│   │   ├── PetMain.cs         # 主状态机、跟手控制器、毛线球物理、托盘菜单、参数持久化
│   │   └── SettingsForm.cs    # 现代风设置面板 + 自绘控件 + 实时预览舞台
│   ├── frames/                # 猫咪各动作/朝向帧贴图与毛线球贴图（版权归原作者，见 NOTICE）
│   ├── 使用说明.txt
│   ├── 启动小猫光标.cmd
│   ├── 恢复默认鼠标.cmd
│   └── restore-cursor.ps1
├── installer_src/
│   ├── Installer.cs           # 单文件自解压安装器（Publisher: AKKO）
│   ├── Uninstall.cs           # 卸载器
│   ├── cat.ico
│   └── preview.png
├── build.ps1                  # 一键源码构建脚本
├── LICENSE                    # MIT（仅适用于原创代码部分）
└── NOTICE                     # 第三方灵感来源与角色素材版权说明
```

## 📄 许可与版权说明

- 本仓库中由本项目编写的 **C# 源码**（`desktop/src/`、`installer_src/`、`build.ps1`）采用 [MIT License](LICENSE) 开放，欢迎学习、参考与修改。
- **角色造型、骨骼动作机制与 `desktop/frames/` 下的衍生贴图不适用 MIT 许可**，其权利归原作者 **Bitan Paul** 所有（详见 [NOTICE](NOTICE)）。禁止将原版角色资源用于商业售卖。
- 如果原作者希望调整展示方式或下架衍生资源，请通过仓库 Issues 联系，我们会第一时间配合处理。
