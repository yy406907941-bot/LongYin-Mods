# LongYin LiZhiZhuan Mods（自研 MelonLoader Mod）

《龙胤立志传 / 龍胤立志傳》的 MelonLoader 0.7.x 插件集合，包含 4 个独立 Mod，主要解决「等待时间」和「Wine 下缺字」两个痛点。

> 在 macOS + Sikarugir(Wine) 环境实测通过；Windows 原生环境理论通用（未逐项验证）。

## Mod 列表

| Mod | 功能 | 配置段 |
|---|---|---|
| **LongYin.InstantStudy** | 修习/读书 0 天、抄录 1 天、读书小游戏直接结算、战斗经验倍率（默认 500x，仅主角+队友）、突破 0 天、突破效率、天赋上限 1000、创建界面 `/5 → /1000` | `[InstantStudy]` |
| **LongYin.TalentPoints** | 天赋点固定 10000（游戏内 + 创建角色界面） | `[TalentPoints]` |
| **LongYin.FontFix** | 把使用 `Arial` 的 UGUI Text 自动替换成游戏内嵌思源黑体（修复 Wine 下 Arial 无中文字形导致的整块空白） | `[FontFix]` |
| **LongYin.TextProbe** | 诊断工具：按 F9 导出当前界面所有 Text/TMP 组件（路径、字体、颜色、矩形），按 F10 强制刷新角色战斗数据 | `[TextProbe]` |

### InstantStudy 配置说明

```ini
[InstantStudy]
ZeroStudyDays        = true   # 修习不消耗天数
ZeroStudyMoney       = false  # 修习不消耗银钱
ZeroBreakthroughDays = false  # 旧开关（突破已无条件 0 天）
ZeroReadDays         = true   # 读秘笈不消耗天数
ZeroReadMoney        = false
FastBookWriter       = true   # 抄录/编写加速
BookWriterDays       = 1      # 抄录总天数（1=一天完成）
ZeroBookWriterMoney  = false
SkipReadMinigame     = true   # 读书小游戏跳过（AutoReadBook）
ForceBattleExp       = true   # 接管官方 KungFuMastery 的倍率上限
BattleExpValue       = 500    # 战斗经验倍率（仅主角+队友）
ForceBreakRate       = true   # 强制突破效率
BreakRateValue       = 100    # 100 = 界面显示 x10000%
ForceTalentCap       = true   # 天赋数量上限
TalentCapValue       = 1000    # 天赋槽位上限
VerboseLog           = true
```

### 读书小游戏直接结算（1.3.5）

开始阅读秘笈后 0.4 秒，Mod 直接把本次阅读的累计经验拉满并结算关闭面板：

```
ReadBookController.ChangeTotalExp(100000f)
ReadBookController.FinishRead()
ReadBookController.SureFinishRead()
```

日志：

```
[读书] 已直接结算（跳过小游戏）
[读书] 已确认结算
```

> 早期版本尝试调用游戏自带的 `AutoReadBook()`，但该接口在创建/阅读状态未完全初始化时持续抛异常，已改为直接结算方案。

### 创建界面天赋上限 1000（1.3.4）

创建界面右上角的 `初始上限 x/5` 中，`/5` 是**写死的字符串**，且到 5 个后游戏会把其余天赋按钮禁用、点击被静默拦截。Mod 做了三层绕过：

1. `RefreshTagMenu` 后把 `tagRoot` 下的 `初始上限 …/5` 文本改写为 `/1000`
2. 递归重启用 `allTagGrid` 下所有被禁用的 `Button` / `Toggle`（`interactable = true`）
3. 点击被上限拒绝时（`heroTagData.Count` 未增加），直接 `new HeroTagData(tagID)` 塞进 `HeroData.heroTagData` 并刷新界面

日志示例：

```
[创建天赋] 按钮 found=341 禁用=237 已启用=237
[创建天赋] tagID=36 被上限拒绝，强制加入（已选 11）
[创建天赋] 改写=1 重新启用=341：已选=13 上限=1000
```

> 实际可选数量还受游戏标签库总数限制，1000 只是槽位上限。

### TalentPoints 配置

```ini
[TalentPoints]
Enabled   = true
TagPoints = 10000
```

### FontFix 配置

```ini
[FontFix]
Enabled  = true
FontName = SourceHanSansCN-Regular
```

## 安装

1. 游戏已安装 **MelonLoader 0.7.3（net6）**；
2. 把 `dist/` 里对应 `.dll` 放进游戏根目录的 `Mods/`；
3. 启动游戏，配置会生成在 `UserData/MelonPreferences.cfg`。

## 构建

需要 .NET SDK（能编译 `net6.0`，如 .NET 6/7/8/9/11 SDK 均可）：

```bash
export LONGYIN_GAME_DIR="/path/to/LongYinLiZhiZhuan"   # 含 MelonLoader 目录的游戏根目录
dotnet build src/LongYin.InstantStudy -c Release
# 或
dotnet build src/LongYin.InstantStudy -c Release -p:GameDir="/path/to/game"
```

编译产物在 `src/<项目>/bin/Release/net6.0/<AssemblyName>.dll`。

## 兼容性

- 参考游戏版本：`1.1.3f0`，`GameAssembly.dll` TimeDateStamp `0x6AF694A2`（Unity 2020.3.48f1c1）
- 依赖 IL2CPP 方法名（`KungfuSkillLvData.StudyDayCost`、`BookData.ReadDayCost`、`ReadBookController.RealStartReadBook`、`BreakThroughController.GetScoreRate`、`HeroData.GetMaxTagNum` 等），**游戏更新后方法被改名/删除会失效**，可对照日志排查
- `LongYin.InstantStudy` 的战斗经验倍率是接管第三方 Mod `LongYin.KungFuMastery` 的 `ClampMultiplier`，需该 Mod 存在（不存在会自动跳过）
- 天赋上限在创建界面的 `/5` 是硬编码字符串，本 Mod 通过遍历 `tagRoot` 改写为 `/300`；上限本身依赖 `GetExtraMaxTagNum` 放宽

## 未包含的第三方 Mod

以下 Mod 由他人发布，仅为上游依赖/推荐，**不在本仓库**：

- `SkipMiniGameMod`（跳过修习小游戏）
- `ShrinkExploreMapMod`（探索一步通关）
- 官方九合一套件（`LongYin.*`）
- `LongYin.KungFuMastery`（战斗经验 500x 的倍率上限接管对象）

## 免责声明

仅供单机游戏体验调整与学习交流；修改游戏内存/存档有风险，请自行备份存档。请勿用于联机作弊或商业用途。
