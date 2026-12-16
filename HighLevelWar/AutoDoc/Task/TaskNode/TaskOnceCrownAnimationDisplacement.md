# TaskOnceCrownAnimationDisplacement

## 1. 节点声明

TaskOnceCrownAnimationDisplacement；HighLevelWar.TaskOnceCrownAnimationDisplacement。

## 2. 节点功能

可选原地升空阶段，升空结束后才开始平移并在位移终点回落。原有位移默认无升空。

从已经提交的位移事件输出延迟、缓动和弧高轨迹。同步成功，不持有UI，不修改单位占位；无位移事件或重复提交时失败。自身位移移动主体，目标位移移动交互方，虚影另由专门节点提交。

## 3. 字段列表

- Delay，float，起步等待时间；可空，默认0，非负有限，零立即开始，负数报错。
- Duration，float，轨迹时长；不可空，默认1，正有限，零或负数报错，延迟加时长亦须有限。
- ArcHeight，float，视觉弧线峰值高度；可空，默认0表示贴地，非负有限，负数报错。
- Ease，ECrownAnimationEase，位移缓动；可空，默认Linear线性，InCubic三次加速、OutCubic三次减速、InOutCubic先加速后减速、SmoothStep平滑过渡；无效枚举报错。
