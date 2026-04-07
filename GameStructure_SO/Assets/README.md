# Game Structure SO

这是当前主项目 `GameStructure_SO` 的资产级总览文档。

## 当前主线

主线开发游戏是 `Escape`，目标是把现有原型推进为可长期展出的正式艺术游戏。

- 主文档：`Scripts/Game/Escape/README_EscapeGame.md`
- 主代码：`Scripts/Game/Escape/`

`Farm` 保留为旁支测试示例，不作为当前开发主线。

## 目录结构

```
Assets/
├── Scripts/
│   ├── Core/
│   │   ├── Events/
│   │   ├── Data/
│   │   ├── Config/
│   │   └── Managers/
│   ├── Game/
│   │   ├── Escape/      # 主线
│   │   └── Farm/        # 旁支示例
│   ├── Editor/
│   └── Utilities/
├── Scenes/
└── ...
```

## 已有架构能力

- 数据驱动（ScriptableObject）
- 事件驱动（GameEvent / GameEventWithData）
- 管理器分层（Singleton-based managers）
- Unity 菜单资源创建工具

## Escape 正式化方向

在保留现有可玩主干的基础上，新增正式版能力：

- 回合导演层：随机出生、局流程管理、边界胜利判定
- 无人机变体导演：每局只出现一种攻击风格（投弹/俯冲）
- 视频联动层：攻击上下文匹配并播放最相似视频
- 展陈运行层：自动循环、失败回退、长时间稳定运行

## 文档导航

- Escape（主线）：`Scripts/Game/Escape/README_EscapeGame.md`
- Farm（旁支）：`Scripts/Game/Farm/README_FarmGame.md`
- 仓库入口：`../README.md`

