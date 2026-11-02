# 移动外观被动

## 1. Task图集概览

入口图：CrownPassiveMovementModel

配置：`Assets/Resources/Crown/Task/CrownPassiveMovementModel.json`，绑定`TaskContextCrownPassive`。技能表will-caravan的PassiveTask声明入口；英雄升级WILL-CARAVAN沿既有Attributes入口授予该被动，购买和预设使用同一挂载链路。技能身份参与保存，监听图不序列化。

图在自身移动表现期间启用模型表MoveVisualId与MoveGroup指定的外观，当前为单帧大篷车；移动结束、取消、单位回收或图卸载撤回输出，显示当前等级人物。表现事件与战斗结算事件分离，不修改属性或移动规则。

## 2. 入口图与关联图

### 入口图：CrownPassiveMovementModel

- json路径：`Assets/Resources/Crown/Task/CrownPassiveMovementModel.json`。
- 驱动类型：行为树，由单位被动作用域持有。
- 图内职责：监听移动起止并提交当前操作的模型启用输出。
- 节点摘要：Root（`BbxCommon.TaskBtRoot`）唯一连接Listen（`HighLevelWar.TaskCrownMovementModel`）。
- 字段来源摘要：Listen.Enabled <- Value true。
- Blackboard来源摘要：未读取Blackboard；Context提供拥有者及独立移动表现通道。具体外观与动作组由模型CSV维护，图不重复配置图片或模型参数。
- 可能打开的关联图：无。
