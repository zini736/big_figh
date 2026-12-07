# AGENTS.md

> 这份文件给 **AI 助手** 和 **协作者** 看。打开这个工程之前先读完。
> 如果只有一个人在用 DSH，另一个人手写代码，也按这里的约定走。

---

## 0. 项目是什么

2026 绘蓝杯游戏开发赛 · B 组 · 题目二（2D 游戏，题材不限）。

做一个**像素风横版射击**游戏，玩法参考 Broforce：跑跳、冲刺、贴墙攀爬、开枪、子弹能打碎地形、有几种行为不同的敌人。

**题材目前未定**，所有美术和音效都是程序生成的占位素材。

> ⚠️ **不要自行给游戏设定世界观、地名、角色背景。**
> 之前有一次 AI 自作主张编了一套地域题材，写进了所有文档和命名，全部推翻重来了。
> 题材由人类决定，没定就保持中性命名。

## 1. 环境

| 项 | 值 |
|---|---|
| 引擎 | **Unity 2022.3.62f3c1**（中国版 c1，不能用国际版 f3，版本必须完全一致） |
| 渲染 | URP 14，2D Renderer |
| 工程路径 | 开发者各自不同，如 `D:\游开项目\Sujiang`、`D:\big_figh\Sujiang` |
| 仓库 | `https://github.com/zini736/big_figh` |
| 内部分辨率 | 480 × 270 |
| PPU | 16（16 像素 = 1 世界单位，1 瓦片 = 1 格） |

## 2. 目录与模块

```
Sujiang/Assets/
  Scripts/
    Core/     框架层
      GameManager    单例、暂停、关卡切换、BGM 切换、玩家注册
      EventBus       静态事件总线
      PoolManager    对象池总管 + ObjectPool 单池
      AudioManager   BGM 淡入淡出、音效池、三组音量
      SaveSystem     PlayerPrefs 存档
      SceneFader     黑幕淡入淡出
      IDamageable    受伤接口
      KeyBindAttribute 让 KeyCode 字段变成"按键绑定框"
      GameConst / LevelResult
    Player/
      PlayerController  移动、跳跃、冲刺、攀爬、蹬墙跳、跌落保护
      PlayerHealth      血量、无敌帧、击退、闪烁、死亡重生
      PlayerWeapon      武器组、切换（1-4 / Q / 滚轮）、开火
    Enemies/
      EnemyBase         血量、受击染色、击退、死亡
      PatrolEnemy       地面巡逻 + 追击
      FlyingEnemy       空中游荡 + 俯冲 + 撞墙眩晕
      BomberEnemy       自爆兵：追近后点燃引信爆炸，被打死也会炸
      ChargerEnemy      冲锋兵：蓄力后直线冲撞，撞墙眩晕
      EnemyWeapon       远程射击（可挂任意敌人）
    Combat/
      Bullet            直线 + 上下摆动弹道，射线检测，可选范围爆炸
      WeaponDefinition  武器数据资产（伤害/射速/弹速/散布/发数/枪口高度）
    World/
      DestructibleTerrain  瓦片逐格血量、圆形破坏
      LevelFlow            计时、受伤统计、评星
      Goal                 终点触发
      CameraRig            跟随 + 震屏
    UI/
      UIManager     代码搭建 HUD / 暂停 / 结算，含武器名与「下一关」
      MainMenuUI    代码搭建主菜单
    FX/FxPuff      通用短命特效（缩放 + 淡出）
  Editor/Core/
    ProjectBootstrap  所有一键工具
    BuildScript       构建入口
    KeyBindDrawer     按键绑定的 Inspector 画法
```

## 3. 代码约定

1. **注释全中文**，每个 public 成员一行说明。
2. 可调参数一律 `[SerializeField] private`，配 `[Header("中文分组")]` 和 `[Tooltip]`。
3. 高频生成对象一律走 `PoolManager`，禁止直接 `Instantiate`。
4. 模块之间只通过 `EventBus` 和公开方法通信，UI **不许**直接引用玩法类型。
5. 不用第三方插件，不用 C# 10+ 语法。
6. 一个文件一个类，文件名 = 类名，命名空间跟目录对应。
7. 编辑器脚本放 `Assets/Editor/`，菜单统一挂在 `Sujiang/` 下。

## 4. 编辑器菜单（`Sujiang` 菜单）

| 菜单 | 作用 |
|---|---|
| ① 初始化工程 | 配 Layer/Tag/玩家设置，生成占位美术和测试场景 |
| ② 打开测试场景 | 打开 Level01 |
| ③ 构建 Windows 版本 | 打包 exe |
| ④ 给玩家装枪 | 生成子弹和特效预制体并挂到玩家 |
| ⑤ 让地形可破坏 | 给 Ground 挂 DestructibleTerrain |
| ⑥ 生成敌人并给玩家加血 | 生成地面敌人预制体，放两只 |
| ⑦ 给敌人加枪 | 生成敌方子弹并挂 EnemyWeapon |
| ⑧ 加终点与关卡流程 | 生成 Goal 和 LevelFlow |
| ⑨ 生成主菜单场景 | 生成 MainMenu.unity 并设为启动场景 |
| ⑩ 清空地形 | 清空 Ground 的瓦片（重画前用） |
| ⑪ 铺一条地面 | 在玩家下方铺 41 格地面 |
| ⑫ 生成飞行敌人 | 生成飞行敌人预制体，放两只 |
| ⑬ 生成武器（4 种） | 生成 4 把武器资产和配套子弹，挂到玩家 |
| ⑭ 生成新敌人 | 生成自爆兵、冲锋兵预制体 |
| ⑮ 生成关卡 2 和 3 | 新建 Level02/Level03 场景并加入 Build Settings |

这些菜单都是**幂等**的：重复点不会重复生成，已存在就跳过或覆盖配置。

## 5. 当前进度

已完成：
- 框架全套（单例、事件、对象池、音频、存档、黑幕）
- 玩家：移动、二段跳、冲刺、贴墙滑落、攀爬、蹬墙跳
- 武器：4 把（手枪 / 冲锋枪 / 霰弹枪 / 火箭筒），1-4 键或滚轮切换
- 战斗：子弹（带摆动）、范围爆炸、可破坏地形、伤害与击退
- 敌人：巡逻兵（会开枪）、飞行敌人（俯冲 + 眩晕）、自爆兵、冲锋兵
- 关卡闭环：终点、计时、评星、结算、暂停、下一关
- 主菜单、HUD（含武器名）
- 程序生成的音效与 BGM
- 关卡 2、3 的生成工具

未完成：
- Boss
- 新手引导
- 关卡内容打磨（布局还是程序生成的粗坯，需要手工调）
- 真正的美术素材与音频素材
- 题材设定
- 打包 exe、项目介绍文档、演示视频

## 6. 协作规则

| 文件/目录 | 谁能改 |
|---|---|
| `Sujiang/Assets/Scripts/**` | **只有 AI 改**，人类不手改代码 |
| `Sujiang/Assets/Editor/**` | 同上 |
| `Sujiang/Assets/Scenes/Level01.unity` | **同一时刻只有一个人**（默认是关卡负责人） |
| `Sujiang/Assets/Scenes/MainMenu.unity` | 同上 |
| `Assets/Prefabs/**` | 按目录分，别两人同改一个预制体 |
| `Assets/Resources/Art/**` | 美术负责人 |

**场景文件是唯一绝对不能同时改的。** Unity 的 `.unity` 冲突了只能二选一，另一个人的活直接没了。

改场景前先在群里说一句「我在改 Level01」。

## 7. 工作方式（AI 必须遵守）

1. **一步一步来**：一次只做一件事，做完停下，等人类确认再继续。
2. **先说清楚再动手**：说明这一步要做什么、改哪些文件、做完能看到什么。
3. **能验证就验证**：Unity 没被占用时，用命令行跑一次编译检查：
   ```
   Unity.exe -batchmode -nographics -quit -projectPath <工程路径> -logFile <日志>
   ```
   有 `error CS` 就是失败。Unity 开着的时候跑不了，会提示工程被占用。
4. **交付后写清楚"查看方式"**：点哪个菜单、按哪几个键、应该看到什么。
5. 人类是零基础，**术语后面带中文**，重要操作给精确到「点哪个菜单」的步骤。

## 8. 已知的坑（都踩过）

| 坑 | 现象 | 处理 |
|---|---|---|
| `CompositeCollider2D` 空形状 | 玩家穿过地面掉下去 | 不要用复合碰撞体，每格独立碰撞。可破坏地形也更适合这种 |
| 小圆圈判地漏判 | 站在平台边缘时按方向键不动（被误判悬空触发贴墙） | 改用脚底薄盒子 `OverlapBox` 判地 |
| git + schannel 证书吊销 | `CRYPT_E_NO_REVOCATION_CHECK`，git 连不上 GitHub | 对该仓库设 `http.sslVerify=false`（仓库级） |
| `git push` 进程不退出 | 命令挂着，但内容**其实已经推上去了** | 别急着 kill，先用 GitHub API 或网页确认 |
| Unity 版本 c1 / f3 | 一方打开工程提示"升级"，升级后另一方打不开 | 两人必须装**完全同一个**版本 |
| 中文路径 | 偶发资源导入失败 | 建议全英文路径 |

## 9. 构建

编辑器里：菜单 `Sujiang/③ 构建 Windows 版本`

命令行：
```
Unity.exe -quit -batchmode -projectPath <工程路径> \
  -executeMethod Sujiang.EditorTools.BuildScript.BuildWindows
```

产物在 `Sujiang/Build/Windows/`（已被 `.gitignore` 排除）。

## 10. 不要做的事

- ❌ 自己编题材、地名、角色背景
- ❌ 把 `Library/`、`Build/`、`Temp/` 提交进仓库
- ❌ 用 `public` 字段暴露状态（用 `[SerializeField] private`）
- ❌ 在 `Update` 里 `GetComponent` 或 `new`
- ❌ 让 UI 直接引用玩家/敌人的类型
- ❌ 一口气改十几个文件然后让人类自己找问题
