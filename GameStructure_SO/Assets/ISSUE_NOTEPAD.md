# Escape 问题本

随手记发现的问题。任意 Chat 里说「打开问题本」，或 `@ISSUE_NOTEPAD.md`。

状态：`未处理` · `查过` · `已修` · `搁置`

---

## 未处理

---

## 查过

---

## 已修

### 2026-12-10  士兵血量为 0 后无人机还再投弹
- 状态：已修
- 哪里：`EscapeManager` / `DroneController` / `SoldierController`
- 现象：致命一击后 DelayedGameOver 等待期间，投弹序列继续，后续炸弹仍造成伤害/击飞
- 备注：死亡立刻 `IsPlayerDefeated` + `AbortAttackOnPlayerDeath`；已投下的炸弹只播特效不再扣血

### 2026-12-10  死亡 ragdoll 不停滑动
- 状态：已修
- 哪里：`SoldierDeathDynamics`
- 现象：死亡后尸体一直移动不停止
- 备注：提高阻尼；冲量主要打躯干；低速持续后 / 超时强制 kinematic 冻结；死后忽略二次 TakeDamage

---

## 搁置
