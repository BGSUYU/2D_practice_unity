# 2D Unity RPG 练习项目

一个基于 Unity / Tuanjie 2D 制作的 2D 俯视角 RPG 练习项目，现已涵盖 **TileMap 地图与多场景切换、战士/弓箭手双武器战斗、敌人 AI、经验与技能树、背包掉落、多店长商店、NPC 状态机与分支对话系统**。

---

## 快速开始

1. 使用 Unity Hub / Tuanjie Hub 打开本项目目录。
2. 确认使用匹配的编辑器版本（见下方「环境与依赖」）。
3. 打开主场景 `Assets/Scenes/RPG.scene`，点击 **Play** 开始运行。
4. 可在 `RPG.scene` 中通过场景传送点经淡入淡出过渡前往 `Assets/Scenes/RPG2.scene`（居民区场景）体验 NPC 巡逻、漫游与分支对话。

### 操作方式

| 按键 / 操作 | 输入名（InputManager） | 功能说明 |
| :--- | :--- | :--- |
| `WASD` / 方向键 | `Horizontal` / `Vertical` | 控制玩家移动、弓箭手多方向瞄准 |
| `K` | `Slash` | 近战挥砍攻击（战士形态） |
| `J` | `Shoot` | 远程射箭攻击（弓箭手形态） |
| `Q` | `ToggleChange` | 切换装备形态（战士近战 ↔ 弓箭手远程） |
| `E` | `Interact` | 与店长交互（打开/关闭商店）；在 NPC 交互范围内停下时开启对话或推进下一句对白 |
| `R` | `ToggleStats` | 打开 / 关闭角色属性面板 |
| `F` | —（`KeyCode.F`） | 打开 / 关闭技能树面板 |
| `Esc` | —（`KeyCode.Escape`） | 关闭当前打开的商店或对话界面 |
| 背包格左键 | — | 平时使用物品；商店开启时出售该物品换取金币 |
| 背包格右键 | — | 丢弃物品并在场景中生成可拾取掉落物 |
| `Enter` | —（`KeyCode.Return`） | 调试快捷增加经验值（测试升级与技能点） |

---

## 核心功能模块

### 1. 玩家移动、双武器战斗与属性
- **双形态切换**：通过 `PlayerChangeEquipment` 在战士近战（`PlayerCombat`）与弓箭手远程（`PlayerBow`、`Arrow`）之间切换，支持多方向射箭动画与箭矢命中嵌入。
- **属性与成长**：`StatsManager`、`StatsUI`、`PlayerHealth` 与 `ExpManager` 管理生命值、攻击力、移速、经验条升级及受击击退反馈。

### 2. 敌人 AI 与地形高程
- **敌人行为**：`EnemyMovement`、`EnemyCombat`、`EnemyHealth`、`EnemyKnockback` 实现视野检测、追踪、攻击、受击击退与死亡经验结算。
- **地形层次**：借助 TileMap 与 `Elevation_entry` / `Elevation_exit` 实现高低坡度与渲染层级切换。

### 3. 技能树系统
- 由 `SkillTreeManager`、`SkillSlot` 与 20 份 `SkillSO` 资产（`Combat_*` / `Magic_*`）驱动，升级获得技能点解锁能力；同时内置菜单互斥锁，协调属性面板、技能树、商店与对话界面的暂停与打开状态。

### 4. 背包、掉落物与多店长商店
- **背包与掉落**：基于 `ItemSO` 配置物品属性、图标与堆叠上限，`InventoryManager` / `InventorySlot` / `UseItem` / `Loot` 支持物品拾取动画、金币计数、消耗品使用与右键丢弃掉落，并通过 `ItemIconUtility` 统一图标视觉尺寸。
- **多店长商店**：`ShopKeeper`、`ShopManager`、`ShopSlot`、`ShopInfo` 支持多位独立店长（独立立绘与货架）、道具/武器/护甲分页切换、悬停信息弹窗以及买卖交易。

### 5. 多场景切换与持久化
- 包含 `RPG.scene`（主地图）与 `RPG2.scene`（居民区）两个场景。
- `GameManager` 统一管理跨场景 `DontDestroyOnLoad` 持久化对象（玩家、HUD、背包、商店与对话 Canvas 等），避免重复实例化。
- `SceneChange` 与 `FadeController` 实现黑屏淡入淡出切场景与目标落点传送；`ConfinerFinder` 在场景加载后自动为 Cinemachine 虚拟相机重新绑定新场景的 `Confiner` 边界。

### 6. NPC 状态机与分支对话系统
- **NPC 状态管理（`Assets/Script/NPCScript/NPCStats/`）**：
  - `NPC`：统一调度 `Patrol`（巡逻）、`Wander`（漫游）、`Talk`（交互等待/对话）与 `Idle` 状态，玩家进入触发范围时自动停下并转向玩家，离开范围后恢复默认行为并确保正常切换回 `Walk` 行走动画。
  - `NPC_Patrol`：按预设世界坐标巡逻点循环移动与停顿。
  - `NPC_Wander`：支持矩形或圆形范围随机漫游，并提供 Scene 视图 Gizmos 范围可视化。
  - `NPC_Talk`：交互等待与对话状态控制，联动 NPC 头顶冒泡提示动画（`SpeechBubble.controller`），在当前默认分支 `version0.0.0.3` 中启用物理位置锁定（`preventPushWhileTalking`）防止对话时被玩家推动。
- **对话系统（`Assets/Script/NPCScript/`）**：
  - 数据驱动：`ActorSOs` 定义说话者姓名与头像（如 `Villager_Actor.asset`），`DialogueSOs` 定义多行对白（3–5 行 `TextArea`）与分支选项（`NPC_Greeting_Dialogue.asset`、`NPC_VillageInfo_Dialogue.asset`）。
  - `DialogueManager`：挂载于 `DialogueCanvas`，启动时自动隐藏界面，仅在 NPC 交互范围内按 `E` 弹出与推进对白；根据每句 `DialogueLine.speaker` 动态更新说话者名称与 `RectMask2D` 裁剪头像，支持可选打字机效果及分支选项动态按钮生成。

---

## 分支说明与迭代历程

### 当前分支结构

| 分支名 | 定位 | 特性说明 |
| :--- | :--- | :--- |
| `version0.0.0.3`（默认主分支） | 最新完整版本 | 包含全部功能；NPC 处于对话状态时通过 `RigidbodyConstraints2D.FreezeAll` 锁定位置，无法被玩家推动 |
| `version0.0.0.2` | 变体分支 | 保留对话时 NPC 可被推动的物理效果，并新增退出对话/离开范围后 `0.5s` 移动冷却（`postDialogueMoveCooldown`） |
| `v0.0.0.1` | 归档同步分支 | 已快进合并至 `version0.0.0.3`（`cc5b8a8`） |

### 主要开发里程碑

1. **基础框架**：TileMap 场景搭建、玩家移动/近战/生命/经验 UI、敌人追踪与战斗。
2. **技能与远程战斗**：技能树解锁系统、弓箭手精灵与双武器切换、多方向射箭与箭矢嵌入。
3. **背包与经济系统**：掉落物拾取、背包堆叠/使用/丢弃、金币计数、多店长商店与商品弹窗。
4. **多场景架构**：构建 `RPG2` 居民区、黑屏淡入淡出切场景、跨场景对象持久化与 Cinemachine 边界自动绑定。
5. **NPC 与对话系统**：NPC 巡逻/漫游/对话状态机、气泡提示动画、9-Slice 与 `RectMask2D` 对话 UI、ScriptableObject 分支对话与动画/物理打磨。

---

## 项目结构

```text
2D_prectice_v0.0.01/
├── Assets/
│   ├── Animations/
│   │   ├── Archer_animation/        # 弓箭手待机、奔跑与多方向射击动画
│   │   ├── Enemy_animation/         # 敌人待机、移动与攻击动画
│   │   ├── Fade_animation/          # 场景切换淡入淡出动画
│   │   ├── LootPickUp/              # 掉落物拾取动画
│   │   ├── NPC_animation/           # NPC 待机/行走与头顶气泡提示动画
│   │   ├── Shopkeeper_animation/    # 店长与交互提示动画
│   │   ├── Text_Update/             # 生命值文本反馈动画
│   │   └── Warrior_animation/       # 战士待机、奔跑与挥砍动画
│   ├── Palette/                     # TileMap 瓦片与建筑调色板
│   ├── Scenes/
│   │   ├── RPG.scene                # 主游戏场景（含持久化 UI 与商店）
│   │   └── RPG2.scene               # 居民区场景（含 NPC 测试环境）
│   ├── Script/
│   │   ├── CameraScript/            # Cinemachine 边界自动查找绑定（ConfinerFinder）
│   │   ├── Inventory&Shop/          # 背包、掉落物、ItemSO、使用与多店长商店
│   │   ├── NPCScript/
│   │   │   ├── ActorSOs/            # 角色 ScriptableObject 定义与资产
│   │   │   ├── DialogueSOs/         # 对话节点 ScriptableObject 定义与资产
│   │   │   ├── DialogueScript/      # 对话管理器（DialogueManager）
│   │   │   └── NPCStats/            # NPC 状态管理（NPC / Patrol / Wander / Talk）
│   │   ├── PlayerScript/            # 玩家移动、战斗、弓箭、换装、属性与经验
│   │   ├── SceneChange/             # 场景传送与淡入淡出控制
│   │   ├── SkillTree/               # 技能树管理、槽位与 SkillSO 数据资产
│   │   ├── GameManager.cs           # 跨场景持久化对象与相机重绑管理
│   │   ├── Arrow.cs                 # 箭矢飞行与嵌入逻辑
│   │   ├── Elevation_entry.cs       # 地形高程进入
│   │   ├── Elevation_exit.cs        # 地形高程退出
│   │   └── Enemy*.cs                # 敌人移动、战斗、生命与击退脚本
│   ├── Sprites/                     # 角色、建筑、地形与 UI 像素精灵图集
│   ├── TextMesh Pro/                # TextMeshPro 字体与资源
│   └── prefabs/                     # Arrow / Confiner / FadeCanvas / Slot / Loot 等预制体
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

- 项目中的 C# 脚本、场景配置与调试结合 **Antigravity / Codex** 与 **MCP for Unity** 协同完成。
