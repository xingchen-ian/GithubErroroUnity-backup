# 田园种植游戏案例（旁支示例）

> 状态：非当前主线。  
> 本文档和模块保留用于架构测试与参考，不作为当前正式开发方向。  
> 当前主线请查看：`../Escape/README_EscapeGame.md`

这是一个完整的田园种植游戏示例，展示了如何使用 ScriptableObject 架构来构建游戏系统。

## 📁 项目结构

```
Scripts/Game/Farm/
├── Data/              # 游戏数据
│   ├── PlantData.cs      # 植物数据
│   ├── SeedData.cs       # 种子数据
│   ├── PlotData.cs       # 地块数据
│   └── FarmData.cs       # 农场数据
├── Events/            # 游戏事件
│   └── FarmEvents.cs     # 农场相关事件
├── Managers/          # 管理器
│   └── FarmManager.cs    # 农场管理器
├── Controllers/       # 控制器
│   └── PlotController.cs # 地块控制器
└── UI/               # UI系统
    ├── FarmUI.cs         # 农场UI管理器
    └── SeedUI.cs         # 种子UI组件
```

## 🎮 功能概览（示例）

### 核心系统

1. **植物系统**
   - 植物生长阶段管理
   - 生长时间控制
   - 收获物配置

2. **种子系统**
   - 种子库存管理
   - 购买和出售价格
   - 与植物的关联

3. **地块系统**
   - 土地开垦
   - 种植管理
   - 水分管理
   - 收获检测

4. **农场管理**
   - 金币系统
   - 经验值系统
   - 库存管理

5. **事件系统**
   - 种植事件
   - 收获事件
   - 浇水事件
   - 金币变化事件

## 🚀 快速开始（仅示例验证）

### 1. 创建游戏数据

使用Unity菜单创建ScriptableObject资源：

- `Game Structure SO > Create > Farm > Plant Data` - 创建植物数据
- `Game Structure SO > Create > Farm > Seed Data` - 创建种子数据
- `Game Structure SO > Create > Farm > Plot Data` - 创建地块数据
- `Game Structure SO > Create > Farm > Farm Data` - 创建农场数据

### 2. 配置植物数据

创建一个PlantData资源，例如"胡萝卜"：

```
植物名称: 胡萝卜
植物ID: 1
生长阶段: 3
阶段时长: [10秒, 15秒, 20秒]
总生长时间: 45秒
收获数量: 1
经验奖励: 10
```

### 3. 配置种子数据

创建一个SeedData资源，例如"胡萝卜种子"：

```
种子名称: 胡萝卜种子
种子ID: 1
对应植物: [选择上面创建的胡萝卜PlantData]
购买价格: 10金币
出售价格: 20金币
初始数量: 5
```

### 4. 设置场景

1. **创建地块**：
   - 创建一个GameObject作为地块
   - 添加`PlotController`组件
   - 创建一个PlotData资源并赋值给PlotController
   - 添加Renderer组件用于显示土地状态
   - 创建一个空的GameObject作为植物生成点

2. **创建农场管理器**：
   - 创建一个GameObject命名为"FarmManager"
   - 添加`FarmManager`组件
   - 创建FarmData资源并赋值

3. **创建UI**：
   - 创建Canvas
   - 添加`FarmUI`组件
   - 配置UI引用（金币文本、经验文本等）

### 5. 配置事件

创建事件资源（可选，用于解耦）：

- `Game Structure SO > Create > Farm > Events > Plant Event`
- `Game Structure SO > Create > Farm > Events > Harvest Event`
- `Game Structure SO > Create > Farm > Events > Water Event`
- `Game Structure SO > Create > Farm > Events > Coin Event`

## 🎯 使用示例

### 种植植物

```csharp
// 在PlotController中
PlotController plot = GetComponent<PlotController>();
SeedData seed = // 从UI或库存中获取
plot.PlantSeed(seed);
```

### 收获植物

```csharp
// 点击地块或调用方法
plot.Harvest();
```

### 浇水

```csharp
plot.Water();
```

### 购买种子

```csharp
FarmManager.Instance.BuySeed(seedData, quantity: 1);
```

## 📝 扩展建议（可选）

### 添加新功能

1. **商店系统**：
   - 创建ShopData ScriptableObject
   - 实现商店UI
   - 添加购买逻辑

2. **任务系统**：
   - 创建QuestData ScriptableObject
   - 实现任务管理器
   - 添加任务完成检测

3. **天气系统**：
   - 创建WeatherData ScriptableObject
   - 影响植物生长速度
   - 添加天气事件

4. **动物系统**：
   - 创建AnimalData ScriptableObject
   - 实现动物饲养
   - 添加产出系统

### 优化建议

1. **数据持久化**：
   - 使用PlayerPrefs或JSON保存游戏数据
   - 实现保存/加载系统

2. **性能优化**：
   - 使用对象池管理植物实例
   - 优化UI更新频率

3. **视觉效果**：
   - 添加粒子效果
   - 实现生长动画
   - 添加音效

## 🔧 技术要点

### ScriptableObject的优势

1. **数据驱动**：所有游戏数据都存储在ScriptableObject中，便于调整
2. **编辑器友好**：可以在Inspector中直接编辑数据
3. **资源管理**：Unity自动管理资源加载和卸载
4. **版本控制**：数据文件可以纳入版本控制

### 事件系统

使用事件系统实现组件间解耦：

```csharp
// 触发事件
onPlantEvent.Raise(new PlantEventData { ... });

// 监听事件（通过GameEventListener组件）
// 在Inspector中配置事件和响应方法
```

### 单例模式

FarmManager使用单例模式，确保全局唯一：

```csharp
FarmManager.Instance.PlantSeed(plot, seed);
```

## 📚 相关文档

- [核心架构文档](../../README.md)
- [ScriptableObject文档](https://docs.unity3d.com/Manual/class-ScriptableObject.html)

---

**Happy Farming!**





