# 2DUnity练习项目

这是一个使用 Unity 制作的 2D 俯视角练习项目，包含 TileMap 场景、玩家移动与战斗、敌人移动与战斗，以及基础的生命值、经验值和状态 UI。

## 运行方法

1. 使用 Unity Hub 添加或打开项目目录。
2. 使用项目匹配的编辑器版本打开项目。
3. 在 Unity Editor 中打开 `Assets/Scenes/RPG.scene`。
4. 点击 Play 运行场景。

### 操作方式

- `WASD` 或方向键控制玩家移动。
- `K` 触发玩家攻击。
- 敌人会在检测到玩家后追踪并攻击。

## 平台、依赖与环境

- 编辑器版本：Unity 2022.3.62t19
- Tuanjie 编辑器版本：1.11.2
- 项目类型：2D
- 推荐平台：Windows、macOS 或 Linux 桌面平台
- 主要依赖：2D Feature、2D Tilemap、Cinemachine、TextMeshPro、UGUI、Unity Test Framework
- 包版本和完整依赖列表：`Packages/manifest.json`
- 输入配置：`ProjectSettings/InputManager.asset`

运行或构建项目时，需要安装对应的 Unity 编辑器和目标平台模块。项目使用内置的 2D 物理、Tilemap、Animator 和 UI 系统。

## 项目结构

```text
2D_prectice_v0.0.01/
├── Assets/
│   ├── Scenes/                 # 游戏场景，包含 RPG 主场景
│   ├── Script/                 # 游戏逻辑脚本
│   │   ├── PlayerScript/       # 玩家移动、战斗、属性、经验和 UI
│   │   ├── EnemyCombat.cs      # 敌人攻击逻辑
│   │   ├── EnemyMovement.cs     # 敌人检测、追踪和状态切换
│   │   ├── EnemyHealth.cs       # 敌人生命值
│   │   └── EnemyKnockback.cs    # 敌人受击击退
│   ├── Palette/                # TileMap 与装饰资源调色板
│   ├── Sprites/                # 角色、环境和 UI 图片资源
│   ├── Animations/             # 动画片段与 Animator 资源
│   ├── prefabs/                # 可复用预制体
│   └── TextMesh Pro/            # TextMeshPro 资源
├── Packages/                   # Unity 包管理配置
├── ProjectSettings/            # Unity 项目、输入和编辑器设置
├── .gitignore                  # Git 忽略规则
└── README.md                   # 项目说明
```

## 主要功能

- TileMap 地图和场景搭建
- 玩家四方向移动、朝向切换、攻击和受击击退
- 敌人检测玩家、追踪、攻击和受击反馈
- 玩家与敌人的生命值管理
- 玩家属性、经验值和状态 UI
- 基于 Animator 的待机、移动和攻击动画

## 开发工具

- 项目中的 C# 脚本使用 Codex 辅助编写。
- 使用 MCP for Unity，并结合 Codex 对 Unity 编辑器进行操作。
