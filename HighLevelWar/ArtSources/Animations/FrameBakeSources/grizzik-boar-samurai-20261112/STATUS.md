# 已失效：持刀骑手方向

2026-11-12，用户将战＋矛＋猪明确改为长戟骑兵，已回写普通方案4.3。本目录所有持野太刀候选、提示词及未执行姿态请求均失效，不作为当前基准，不导入、不继续绘制，不代表长戟骑兵已制作。

用户随后明确允许删除历史候选。含绘图缓存的批量删除和收窄至项目内三个明确PNG路径的删除均被自动审批在执行前拒绝，工具仅给出“blocked by policy”。文件实际仍存在；没有尝试其他API或shell绕过拒绝。审计记录见AutoDoc/Temp/Grizzik/evidence/triple-first10-phase02-20261112/candidate-retirement-audit.json。

内置image_gen已完成5次调用：idle-a-request→da49a98c-f214-433f-92ab-fc78f042caef，idle-a-bindings-request→56f4f776-930e-4f0d-bc46-52c911d842c4，idle_b-request→937ab3b8-f85f-4085-b961-78d462d232f5，idle-b-chest-request→ed5f0e33-36d8-493e-bb5a-03d626b39426，fatigue_a-request→e9bdf72b-bd68-40fd-93a5-edd5eb3ba0b7。最后两张仅留绘图缓存，没有导入项目，所有调用现均失效。其他姿态request文件未执行。无需把这些失效图复制进正式源或Resources。
