# TaskOnceCrownAnimationFollowEcho

## 1. 节点声明

TaskOnceCrownAnimationFollowEcho；HighLevelWar.TaskOnceCrownAnimationFollowEcho。

## 2. 节点功能

提交当前施放者姿态的独立虚影，随交互方位移并线性渐隐，施放者本体留在原位置。比例从主体原大小按OutCubic插值到ToScale，默认保持大小，配置较大值时向外放大。要求有效且不同的双方、已提交位移和未提交虚影，成功立即完成；不满足要求或样式参数无效时报错。不持有UI、事件外对象或独立计时器。

## 3. 字段列表

- Duration，float，虚影时长；不可空，默认0.8，正有限，零与负数报错。
- Opacity，float，起始透明度；可空，默认0.65，允许0到1有限值，零完全透明，负数及大于1报错。
- ToScale，float，虚影末端比例；可空，默认1保持主体大小，须正有限。小于1收缩，大于1放大，零、负数或非有限值报错。回池恢复1。
