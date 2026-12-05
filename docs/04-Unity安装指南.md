# Unity 安装指南（我这边能自动做的部分已做完）

> 安装包已经下好了：`C:\Users\yyb10\游戏开发\_tools\UnityHubSetup.exe`（138 MB，官方国内 CDN）

## 为什么一定要装
赛题原文：**"引擎：必须使用 Unity 引擎进行开发"**。这不是建议，是硬性要求，用 Godot/UE 会被判不符合赛题。

## 安装步骤（约 25 分钟，其中 20 分钟是下载）

### 1. 装 Unity Hub
双击 `_tools\UnityHubSetup.exe` → 一路下一步。
**安装位置改成 `D:\UnityHub`**（C 盘只剩 29 GB，别装 C 盘）。

### 2. 注册/登录账号
打开 Unity Hub → 右上角头像 → 登录。
- 有 Unity 账号就用邮箱登录；
- 没有就注册（免费，选 **Personal / 个人版**，学生免费用）。

### 3. 装 Unity 编辑器
Hub → 左侧 **Installs（安装）** → **Install Editor** → 选 **2022.3 LTS 最新版**（我这边的代码按 2022.3 写的）→

**安装位置：`D:\Unity\2022.3`**
**勾选模块（只勾这两个）：**
- ✅ **Windows Build Support (Mono)** ← 必须，不然打不出 exe
- ✅ **Documentation**（可选，离线文档）

> 语言包勾中文：Hub 设置 → Appearance → Language → 简体中文。
> 不要勾 Android/iOS/WebGL，白占 10 GB。

### 4. 验证装好了
打开 Hub 看 Installs 里 2022.3 那条的路径，应该是 `D:\Unity\2022.3\Editor\Unity.exe`。
把这个路径发我，或者直接跑我写的检查脚本：
```powershell
powershell -ExecutionPolicy Bypass -File "C:\Users\yyb10\游戏开发\_tools\check-unity.ps1"
```

### 5. 首次打开工程（我来做，你只需要在没装好之前别动）
装好后告诉我，我用命令行：
1. 建工程 → 装 URP/Cinemachine/TMP 包
2. 跑 `ProjectBootstrap` 一键生成 3 个场景 + 预制体 + 渲染设置
3. 直接 Play / 构建 exe

## 已知坑（提前避）

| 现象 | 原因 | 解决 |
|---|---|---|
| Hub 登录一直转圈 | 国内网络 | 挂梯子/换手机热点；或改用 `unity.cn` 账号 |
| 装 Editor 卡在 "Downloading" | 临时目录满 | 确认 D 盘空间，Hub 设置里把下载缓存也放 D 盘 |
| 提示 "No valid Unity Editor license" | 个人版没激活 | Hub 里 头像 → Manage licenses → Add → Personal |
| 编辑器能开但导不出 exe | 没勾 Windows Build Support | Hub → Installs → 该版本右侧齿轮 → Add modules → 补勾 |
| 命令行启动 Unity 报权限错 | 本机 DSH 沙箱限制 | 换"完全访问"策略，或双击我生成的 `run-unity.bat` 自己跑 |

## 我这边已经准备好的东西

- ✅ Unity Hub 安装包（`_tools\UnityHubSetup.exe`）
- ✅ 全部游戏代码（`Sujiang\Assets\Scripts`，含中文注释）
- ✅ 美术资源（程序化生成，`Sujiang\Assets\Resources\Art`）
- ✅ 音频资源（程序化合成 BGM/SFX，`Sujiang\Assets\Resources\Audio`）
- ✅ 工程引导脚本（自动建场景/包/构建设置）
- ⏳ 等你装 Unity → 我跑起来、修编译错、出可玩版 → 你试手感
