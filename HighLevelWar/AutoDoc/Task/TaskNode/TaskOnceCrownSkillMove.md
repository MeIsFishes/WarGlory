# TaskOnceCrownSkillMove

## 1. 节点声明

TaskOnceCrownSkillMove；HighLevelWar.TaskOnceCrownSkillMove。

## 2. 节点功能

复验指定主体的完整占地、地图边界、通行与终点占位，提交逻辑位移及可选正式动画，沿已有位置通知、阵型和视野刷新。没有路线扫描或碰撞分支；扫描输出不能绕过终点复验。预览Context调用时报错。实际移动或请求动画时设置Resolved，单位无效/死亡或落点不合法时失败，不扣费。

## 3. 字段列表

- UnitId，double，移动单位ID；可空，默认-1表示施放者，否则非负int32整数，单位不存在/已死亡失败。
- X、Y，double，目标格坐标；不可空，默认0，须int32整数，原点为合法坐标，超界或不能占位失败。
- AnimationGroup，string，正式动作请求组；可空，默认null表示只提交位移；非空时Actor为施放者、Target为移动单位，携带起点/终点/选格方向。零距离仍允许播放配置动画。
- PresentationValueKey，string，附带到动画事件的浮点黑板键名；可空，默认null表示不附带。非空时在任何位移、日志和通知前读取对应double键并验证有限，缺值/非有限值报错；零和负的有限值均可携带，不代表缺省。事件按值保存HasPresentationValue/PresentationValue，不持有原Context或黑板。没有AnimationGroup时不产生事件；回池清空键名。
