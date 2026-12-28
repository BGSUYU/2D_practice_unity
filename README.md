# 2D Unity RPG 练习项目 (`v1.0.0.0`)

一个基于 Unity / Tuanjie 2D 制作的 2D 俯视角 RPG 项目，现已构建完整的核心玩法闭环：**TileMap 多高程地图与多场景切换、战士/弓箭手双武器战斗、敌人 AI、经验等级与技能树、背包掉落与多店长经济、条件分支双人对话系统、跨系统联动的完整任务系统（Quest System），以及左下角可展开快捷迷你菜单**。

---

## 快速开始

1. 使用 Unity Hub / Tuanjie Hub 打开本项目目录。
2. 确认使用匹配的编辑器版本（见下方「环境与依赖」）。
3. 打开主场景 `Assets/Scenes/RPG.scene`，点击 **Play** 开始运行。
4. 在 `RPG.scene` 中可体验战斗、拾取蘑菇/金币、多店长交易与左下角 `+` 快捷菜单；通过右侧传送点经淡入淡出进入 `Assets/Scenes/RPG2.scene`（居民区）可与三色 Bob 及红衣 Villager 体验条件对话与任务接取/提交全流程。

### 操作方式

| 按键 / 操作 | 输入名（InputManager） | 功能说明 |
| :--- | :--- | :--- |
| `WASD` / 方向键 | `Horizontal` / `Vertical` | 控制玩家移动、弓箭手多方向瞄准 |
| `K` | `Slash` | 近战挥砍攻击（战士形态） |
| `J` | `Shoot` | 远程射箭攻击（弓箭手形态） |
| `Q` | `ToggleChange` | 切换装备形态（战士近战 ↔ 弓箭手远程） |
| `E` | `Interact` | 与店长交互（开关商店）；在 NPC 范围内开启对话或推进下一句对白 |
| `R` | `ToggleStats` | 打开 / 关闭角色属性面板（`StatsCanvas`） |
| `F` | —（`KeyCode.F`） | 打开 / 关闭技能树面板（`SkillCanvas`） |
| `Tab` | —（`KeyCode.Tab`） | 打开 / 关闭任务日志面板（`QuestCanvas`） |
| 左下角蓝色 `+` 按钮 | —（鼠标点击） | 展开 / 收起迷你菜单（`MiniMenuCanvas`），一键切换 `STATS` / `SKILL` / `QUEST` |
| `Esc` | —（`KeyCode.Escape`） | 关闭当前打开的商店、对话或任务日志界面 |
| 背包格左键 / 右键 | — | 左键使用物品（商店开启时出售换金币）；右键丢弃并生成场景掉落物 |
| `Enter` | —（`KeyCode.Return`） | 调试快捷增加经验值（测试升级、技能点与任务等级限制） |

---

## 核心功能模块

### 1. 玩家移动、双武器战斗与属性成长
- **双形态战斗**：`PlayerChangeEquipment` 在战士近战（`PlayerCombat`）与弓箭手远程（`PlayerBow`、`Arrow`）之间切换，支持多方向射箭动画与箭矢命中嵌入。
- **属性与等级**：`StatsManager`、`StatsUI`、`PlayerHealth` 与 `ExpManager` 管理生命值、攻击力、移速、击退时长、经验条升级与受击反馈；升级会触发 `ExpManager.LevelUpCompleted` 联动发放技能点并刷新等级类任务目标。

### 2. 敌人 AI 与地形高程
- **敌人行为**：`EnemyMovement`、`EnemyCombat`、`EnemyHealth`、`EnemyKnockback` 实现视野追踪、攻击、受击击退与死亡事件（`EnemyDied` 结算经验、`EnemyDefeated` 驱动任务击杀计数）。
- **地形层次**：借助 TileMap 与 `Elevation_entry` / `Elevation_exit` 实现高低坡度通行与渲染层级切换。

### 3. 技能树系统
- 由 `SkillTreeManager`、`SkillSlot` 与 20 份 `SkillSO` 资产（`Combat_*` / `Magic_*`）驱动，支持前置节点解锁、升级与任务奖励获取技能点、重置返还以及生命上限技能直接联动 `StatsManager`。

### 4. 背包、掉落物与多店长商店
- **背包与掉落**：基于 `ItemSO` 配置物品属性、图标与堆叠上限（如蘑菇 5 堆叠），`InventoryManager` / `InventorySlot` / `UseItem` / `Loot` 支持拾取动画、金币计数、消耗品使用、右键丢弃及 `OnInventoryChanged` 实时广播，并由 `ItemIconUtility` 统一图标视觉尺寸。
- **多店长商店**：`ShopKeeper`、`ShopManager`、`ShopSlot`、`ShopInfo` 支持多位独立店长（独立立绘与货架）、道具/武器/护甲分页切换、悬停详情弹窗与买卖交易。

### 5. 全局协调架构与多场景持久化
- **多场景**：包含 `RPG.scene`（野外与商店主场景）和 `RPG2.scene`（居民区与 NPC 场景）。
- **全局协调器（`GameManager`）**：统一管理跨场景 `DontDestroyOnLoad` 持久化对象（玩家、相机、HUD、背包、商店、对话、任务与迷你菜单 Canvas），提供 `Dialogue` / `DialogueHistory` / `Inventory` / `Shop` / `Stats` / `SkillTree` / `Exp` / `QuestUI` / `QuestManager` / `MiniMenuUI` 统一服务入口，维护全局模态菜单互斥锁与暂停状态（`Time.timeScale`），并在切场景时自动关闭浮层界面与重绑 Cinemachine `Confiner` 边界。

### 6. NPC 状态机与条件分支双人对话系统
- **NPC 状态机（`Assets/Script/NPCScript/NPCStats/`）**：`NPC` 统一调度 `NPC_Patrol`（巡逻）、`NPC_Wander`（范围漫游 + Gizmos 可视化）与 `NPC_Talk`（停止交互、转向玩家、头顶气泡动画与物理防推动锁定）。
- **条件对话与历史追踪**：`DialogueHistoryTracker` 与 `LocationVisited` 持续记录已对话角色、已完成对话、已探索地点（`LocationSOs`）及剧情标记；`DialogueSOs` 支持按 NPC、对话、地点、背包物品、剧情标记、**玩家等级范围及任务状态**进行条件筛选，并在完成时自动解锁标记、扣除物品、**接取或提交任务**。
- **双人对话与头像构图**：内置 `Player_Actor.asset` 与三色 Bob / Villager 角色资产；`ActorSOs` 支持按角色配置 `portraitScale` 与 `portraitOffset`，在 `DialogueManager` 切换说话者时动态更新姓名丝带与 `RectMask2D` 裁剪头像，支持按 `E` 分段推进对白与动态多选项分支。

### 7. 任务系统（Quest System）
- **任务日志与追踪 UI（`QuestCanvas`）**：
  - 采用与项目一致的 Tiny Swords 羊皮卷轴风格，提供 `ACTIVE` / `COMPLETED` 双标签、左侧滚动列表（`QuestSlot.prefab`）、右侧详情栏（标题、发布者与等级要求、状态丝带、描述、可滚动目标列表 `QuestObjectiveRow.prefab`、4 列网格可滚动奖励区 `QuestRewardSlot.prefab`、以及 `TRACK` / `CLAIM REWARD` / `ABANDON` 操作按钮）。
  - 右上角轻量 `QuestTrackerHUD` 实时展示当前追踪任务的进度摘要，在打开任务日志或无追踪任务时自动隐藏。
- **数据驱动与状态流转（`QuestSO` & `QuestManager`）**：
  - 支持 `requiredLevel` 接取等级限制、前置任务/对话校验，以及 `NotStarted → Active → ReadyToTurnIn → Completed` 全生命周期管理。
  - 原生支持五类目标：`KillEnemy`、`CollectItem`（可选提交消耗）、`TalkToNPC`、`VisitLocation`、`ReachLevel`。
- **完整多系统奖励结算（Reward）**：
  - 提交前统一校验并扣除必需上交物品；结算时联动发放金币与物品至 `InventoryManager`、经验至 `ExpManager`（可触发连续升级）、技能点至 `SkillTreeManager`，以及最大生命/回复/攻击/移速加成至 `StatsManager`（同步刷新 `StatsUI`）。
- **内置示例任务链（Villager 红衣 NPC）**：
  - `Villager_ForestThreat_Quest`（*Clear the Eastern Threat*，1Lv 可接取）：在 `RPG2.scene` 与红衣 `NPC` 完成初次欢迎对话后，下一次对话触发双人分段任务发布（含等级不足提示分支）；目标为击败 2 只火把哥布林并收集 2 个森林蘑菇；支持回 Villager 对话提交或在任务日志直接领奖。

### 8. 快捷迷你菜单（`MiniMenuCanvas`）
- 位于屏幕左下角，常驻蓝色 `+` 像素按钮；点击后图标切换为 `-` 并基于 `unscaledDeltaTime` 向上平滑展开抽屉（游戏暂停期间依然可操作），提供 `STATS`、`SKILL`、`QUEST` 三个带图标快捷入口，支持三界面一键互斥切换并在对话/商店开启时自动避让。

---

## 分支说明与迭代历程

### 当前分支结构

| 分支名 | 定位 | 特性说明 |
| :--- | :--- | :--- |
| `v1.0.0.0`（主分支） | 最新完整版本 | 已并入 `version0.0.0.3` 全部功能，新增完整任务系统（`QuestCanvas` / `QuestSO` / `QuestManager` / 多系统奖励 / 等级限制）、Villager 任务链、`Player` 双人对话及左下角 `MiniMenuCanvas` |
| `version0.0.0.3` | 上代主分支 | 包含三色 Bob 条件对话、地点/物品触发条件、`GameManager` 架构重构与 NPC 对话位置锁定（已完整并入 `v1.0.0.0`） |
| `v0.0.0.4` | 中文对话分支 | 基于 `version0.0.0.3` 汉化全部 NPC 对话并内置静态中文 SDF 回退字体 |
| `version0.0.0.2` | 物理变体分支 | 同步 `version0.0.0.3` 架构，保留对话期间 NPC 可被推动效果与 `0.5s` 对话后移动冷却 |
| `v0.0.0.1` | 归档分支 | 早期 NPC 与对话系统基础版本 |

### 主要开发里程碑

1. **基础框架**：TileMap 场景搭建、玩家移动/近战/生命/经验 UI、敌人追踪与战斗。
2. **技能与远程战斗**：技能树解锁系统、弓箭手双武器切换、多方向射箭与箭矢嵌入。
3. **背包与经济系统**：掉落物拾取、背包堆叠/使用/丢弃、金币计数、多店长商店与悬停弹窗。
4. **多场景架构**：构建 `RPG2` 居民区、黑屏淡入淡出切场景、跨场景持久化与 Cinemachine 边界自动绑定。
5. **NPC 与条件对话系统**：巡逻/漫游/对话状态机、三色 Bob 条件对话、地点与物品条件判定及 `GameManager` 统一架构重构。
6. **完整任务系统与快捷入口（`v1.0.0.0`）**：搭建 `QuestCanvas` 与追踪 HUD、实现 `QuestSO` / `QuestManager` 等级限制与全系统奖励结算、创建 Villager 完整任务对话链并引入 `Player` 参与双人对话、新增左下角可展开 `MiniMenuCanvas` 及修复 `Bangers SDF` 大写 `X`/`Z` 字形渲染问题。

---

## 项目结构

```text
2D_prectice_v0.0.01/
├── Assets/
│   ├── Animations/                  # 战士、弓箭手、敌人、NPC、店长、掉落与淡入淡出动画
│   ├── Palette/                     # TileMap 瓦片与建筑调色板
│   ├── Scenes/
│   │   ├── RPG.scene                # 主游戏场景（含持久化 UI、商店、敌人与任务/迷你菜单 Canvas）
│   │   └── RPG2.scene               # 居民区场景（含 Villager 任务 NPC 与三色 Bob）
│   ├── Script/
│   │   ├── CameraScript/            # Cinemachine 边界自动查找绑定（ConfinerFinder）
│   │   ├── Inventory&Shop/          # 背包、掉落物、ItemSO、使用与多店长商店
│   │   ├── NPCScript/
│   │   │   ├── ActorSOs/            # 说话者数据资产（含 Villager / Bob / Player_Actor）
│   │   │   ├── DialogueSOs/         # 条件对话与任务对话链 ScriptableObject 资产
│   │   │   ├── DialogueScript/      # DialogueManager / DialogueHistoryTracker / LocationVisited
│   │   │   ├── LocationSOs/         # 探索地点数据资产（Plains / CastleFront）
│   │   │   └── NPCStats/            # NPC 状态机（NPC / Patrol / Wander / Talk）
│   │   ├── PlayerScript/            # 玩家移动、近战、弓箭、换装、属性与经验管理
│   │   ├── Quest/
│   │   │   ├── QuestSOs/            # 任务配置数据资产（如 Villager_ForestThreat_Quest）
│   │   │   ├── QuestSO.cs           # 任务、目标与多系统奖励数据结构
│   │   │   ├── QuestManager.cs      # 任务状态机、等级校验、事件监听与奖励结算
│   │   │   ├── QuestUI.cs           # 任务日志窗口与追踪 HUD 控制器
│   │   │   ├── QuestLogSlotUI.cs    # 左侧任务列表条目 UI
│   │   │   ├── QuestObjectiveRowUI.cs # 任务目标进度行 UI
│   │   │   └── QuestRewardSlotUI.cs # 任务奖励展示槽 UI
│   │   ├── SceneChange/             # 场景传送与黑屏淡入淡出控制
│   │   ├── SkillTree/               # 技能树管理、槽位与 SkillSO 资产
│   │   ├── UI/
│   │   │   └── MiniMenuUI.cs        # 左下角可展开迷你菜单控制器
│   │   ├── GameManager.cs           # 跨场景持久化、核心服务入口、菜单互斥锁与切场景协调
│   │   ├── Arrow.cs                 # 箭矢飞行与嵌入逻辑
│   │   ├── Elevation_entry.cs / Elevation_exit.cs # 地形高程切换
│   │   └── Enemy*.cs                # 敌人移动、战斗、生命（含任务击杀事件）与击退脚本
│   ├── Sprites/                     # 角色、建筑、地形与 Tiny Swords UI 像素图集
│   ├── TextMesh Pro/                # TextMeshPro 资源（已补齐 Bangers SDF 的 X/Z 字形映射）
│   └── prefabs/                     # Arrow / FadeCanvas / InventorySlot / ShopSlot / SkillButton / Quest* 等预制体
├── Packages/                        # Unity 包依赖配置（manifest.json）
├── ProjectSettings/                 # 输入配置、构建场景与项目设置
├── .gitignore                       # Git 忽略规则
└── README.md                        # 项目说明文档
```

---

## 环境与依赖

- **引擎版本**：Unity `2022.3.62t19` / Tuanjie Editor `1.11.2`
- **项目类型**：2D（内置 2D Physics、Tilemap、Animator、UGUI）
- **主要包依赖**：2D Feature、2D Tilemap、Cinemachine、TextMeshPro、UGUI、Unity Test Framework（完整列表见 `Packages/manifest.json`）
- **输入配置**：`ProjectSettings/InputManager.asset`
- **支持平台**：Windows / macOS / Linux 桌面平台

---

## 开发工具

- 项目中的 C# 脚本、场景配置、任务 UI 搭建与联调结合 **Antigravity / Codex** 与 **MCP for Unity** 协同完成。
