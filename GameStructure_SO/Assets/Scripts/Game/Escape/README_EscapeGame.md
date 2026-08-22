# Escape - Exhibition Mainline

这是当前项目的主线游戏文档。  
`Escape` 正在从可玩原型升级为可展陈的正式艺术游戏。

## 游戏目标（当前定义）

- 题材：无人机杀人机器对普通士兵的杀戮。
- 玩家控制士兵从战场随机位置出生。
- 场景方向感弱，玩家需自行判断逃脱方向。
- 利用不同掩体降低被无人机发现概率。
- 跨过战场边界即胜利；在逃脱前血量降至 0 即失败。
- 每局随机出现一种无人机攻击风格：高空投弹或自杀俯冲。
- 无人机发动攻击时，系统从视频库中匹配并播放最相似的真实战场素材。

## 当前已实现（可用主干）

### 现有脚本结构

```
Scripts/Game/Escape/
├── Data/
│   ├── SoldierData.cs
│   ├── DroneData.cs
│   ├── CoverData.cs
│   └── EscapeGameData.cs
├── Events/
│   └── EscapeEvents.cs
├── Managers/
│   └── EscapeManager.cs
├── Controllers/
│   ├── SoldierController.cs
│   ├── DroneController.cs
│   ├── CoverController.cs
│   └── DeathCameraController.cs
└── UI/
    ├── EscapeUI.cs
    ├── DroneCameraUI.cs
    └── ResultSceneManager.cs
```

### 已完成能力

1. 士兵系统：生命、体力、姿态（站立/半蹲/匍匐）、受击击飞、死亡观察流程。  
2. 无人机系统：巡逻、发现、投弹、自杀攻击。  
3. 掩体系统：不同掩体类型与隐蔽加成。  
4. 结算系统：成功/失败场景与结果 UI。  
5. 数据驱动：核心参数均可通过 ScriptableObject 调整。

## 正式版目标架构（新增层）

在保留现有可玩主干基础上，新增以下系统：

1. **RunDirector 层**  
   - 随机出生  
   - 回合流程管理  
   - 边界胜利判定

2. **DroneDirector 层**  
   - 每局随机一种无人机风格（Bomb / Dive）  
   - 统一攻击触发事件

3. **Video 层**（自包含于 `Assets/Videos/`，可整体迁移至 DroneEscape）  
   - `Runtime/`：`VideoClipData` / `VideoLibraryData` / `VideoMatchService` / `VideoPlaybackManager`  
   - `Editor/`：切割、命名同步工具（菜单 `Game Structure SO → Escape`）  
   - `Tools/`：Python 切割与 manifest 脚本  
   - `Clips/`：命名后的成品 mp4；`ClipData/`：同步生成的 ScriptableObject

4. **Exhibition 层**  
   - 展陈状态机：Attract -> Intro -> Run -> Result -> Reset  
   - 自动重开与长时稳定运行

## 分阶段开发（核心优先 + 易测试优先）

### Phase 1 - 核心闭环固化
- 随机出生点
- 边界胜利
- 血量失败复核

### Phase 2 - 无人机每局单类型
- 本局仅 Bomb 或 Dive
- 可视化当前类型用于调试

### Phase 3 - 视频联动 MVP
- 攻击触发视频匹配与播放
- 素材缺失时 fallback

### Phase 4 - 展陈稳定化
- 自动循环
- 异常恢复
- 长时间运行测试

## 关键设计约束

- 不推翻现有 `EscapeManager + Controller` 主干。
- 新增模块应作为导演层和表现层叠加。
- 先保证“可测、可跑、可回退”，再做表现复杂化。

## 快速使用（当前版本）

1. 创建并配置 `SoldierData`、`DroneData`、`CoverData`、`EscapeGameData`。  
2. 在场景中放置玩家、无人机、掩体、`EscapeManager` 和 UI。  
3. 在 Build Settings 中配置 `EscapeSuccess` 与 `EscapeGameOver`。  
4. 运行并验证基础闭环：可移动、可被发现、可受击、可胜负切场。

## Animator 姿态说明

`SoldierController` 通过 `Posture`（Float）驱动姿态：

- `0`：站立
- `0.5`：半蹲
- `1`：匍匐

若姿态不生效，优先检查：

1. Animator 参数 `Posture` 是否为 Float。  
2. `SoldierController` 的姿态 Animator 引用是否正确。  
3. 是否存在多个 Animator 且驱动目标不一致。

## 相关文档

- 资产总览：`../../README.md`
- 仓库入口：`../../../../README.md`
- Unity ScriptableObject：<https://docs.unity3d.com/Manual/class-ScriptableObject.html>

---

**Stay Hidden, Stay Alive.**

