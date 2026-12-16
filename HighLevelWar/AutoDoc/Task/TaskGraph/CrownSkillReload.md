# 重装填技能图集

## 1. Task图集概览

入口图：CrownSkillReload

配置位于 `Assets/Resources/Crown/Task/CrownSkillReload.json`，绑定 `HighLevelWar.TaskContextCrownSkill`。即时清除施放者装填Buff并请求技能配置的独立动画；实际清除才成功，随后由技能规则结算资源及冷却。没有装填效果时失败，不扣资源或攻击动作。

## 2. 入口图与关联图

### 入口图：CrownSkillReload

- json路径：`Assets/Resources/Crown/Task/CrownSkillReload.json`。
- 驱动类型：行为树。
- 图内职责：即时清除装填。
- 节点摘要：Root（TaskBtRoot）→ Remove（TaskOnceCrownSkillRemoveBuff）。
- Remove.Kind 绑定黑板 RequiredBuff，由施放入口将技能独立列转换为 CrownBuffKind 整数，资格检查与实际移除同源。
- 可能打开的关联图：无；动画组读取技能配置的AnimationGroup，由通用表现事件播放。
