## 1. 节点声明

TaskOnceCrownGarrison；HighLevelWar.TaskOnceCrownGarrison。

## 2. 节点功能

按配置选择本次基地驻守候选名册，不直接改编成或单位任务。必须先完成军事观察，否则失败；无基地或候选不足时保留可用部分并成功。保留符合资格的旧驻守后，按距基地的几何距离加非前排惩罚选人，分数越小越优，平分按单位ID。成员军事图决定最终是否采用驻守候选。

## 3. 字段列表

- Count，int；不可空，默认0，允许非负；0清空名册，负值报错，正值为最多选择人数。
- FrontlinePenalty，int；可空，默认0，允许非负；非前排候选额外增加的距离评分，0不偏好前排，负值报错。
- KeepExisting，bool；可空，默认false；true先保留仍满足资格的现有基地守卫，false统一重新评分。
- AllowSupport，bool；可空，默认false；true允许治疗、远程和间接火力候选，false排除。
- AllowFlying，bool；可空，默认false；true允许飞行候选，false排除。
- AllowFieldSquads，bool；可空，默认false；false只允许未编队单位与防守使命队成员，true也允许其它小队成员进入候选，但不转移队员。
