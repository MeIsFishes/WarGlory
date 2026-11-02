# 单元格内单位状态检视

`status-grid.png`由Unity MCP内存C#调用公开Editor API生成，使用真实`CrownUnit.prefab`、`CrownUnitController.UnitStatus`与当前单位静止预览图。浅色方框表示48×48逻辑单元格；人物美术可越格，属性徽章、文字、状态条和装填图标在格内。画面为4倍逻辑像素放大，单位模型略调暗便于检查徽章。未进入Play Mode或启动GameStage。

| 位置 | 样例 |
| --- | --- |
| 上左 | 骑士：生命、护盾；盾条触底 |
| 上中 | 征召农兵：无盾无SP；生命条触底 |
| 上右 | 骑士临时显示技能样例：SP、生命、护盾 |
| 下左 | 投石车：SP、生命、装填沙漏；生命条触底 |
| 下中 | 飞马骑士：无盾；生命条触底 |
| 下右 | 骑士：护盾耗尽后生命条触底；数字框使用2147483647检验自动缩小 |

诊断脚本与几何/状态检查保存在`Assets/Resources/Editor/Crown/ReferencedTemp/2026-10-11-UnitStatusInsideCell-Inspect.cs.txt`及对应`Checks.json`，包括护盾耗尽后的条目收起和独立破盾效果。临时数据与单位均在finally中恢复或回池，临时场景关闭，恢复原活动场景及选中对象。待机预览仅用于呈现单位背景，不承担单位动画或配准验收。
