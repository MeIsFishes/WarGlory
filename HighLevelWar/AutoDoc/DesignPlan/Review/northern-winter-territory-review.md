## 1. 实现方式

沿实际疆域与完整占地冻结受伤名单，经统一伤害入口提交穿盾生命损失，复用回合、死亡经验和可见性流程，并支持静默受击。

## 2. 验收

### 2.1 验收方式

采用流程log验收，ART独立检查资源及实际编排。主代理经现有GameStageEntryLauncher启动CrownMenuStageEntry，再通过正式EnterBattleStageGroup进入对局，没有另造Play或Stage调度。

与祷告及伤害入口回归合并：W-06为forest-ridges、Seed20261116；W-07为四Local的anse-islands、Seed20261126/27；W-08为forest-ridges、Seed20261128/29，以及四席位自动换席子场景20261130。输入只使用现有StartupData字段；低血、双盾和死亡时变更据点的轻量夹具明确单列，生产入口和规则均实际调用。

永久日志归档本篇review目录：[W-06](../media/2026.11.06/northern-winter-territory/review/w-06-flow-log.md)、[W-07](../media/2026.11.06/northern-winter-territory/review/w-07-flow-log.md)、[W-08](../media/2026.11.06/northern-winter-territory/review/w-08-flow-log.md)。以下摘录关键输入和结果，不依赖Temp文件单独存在。祷告完成、退款、死亡等旧主干另复用该篇正式Review，不由严寒结论代替。

实际录像为[目标死亡](../media/2026.11.06/northern-winter-territory/review/winter-prayer-death.mp4)及[施法者死亡](../media/2026.11.06/northern-winter-territory/review/winter-caster-death.mp4)，各8秒实录、80帧、10fps采样/2fps慢放，未丢帧。主代理使用Unity VideoPlayer完整解码各80帧并检视全部单位区域编排，再查看原尺寸关键帧。前片默认半尺寸550×256；后片明确scale1为1100×514，最终文字和死亡检查以该片为准。原Game View维持Free Aspect，没有改用户分辨率或偏好。

### 2.2 美术资产验收

| 本篇编号/case | 实际资产与编排证据 | 结果 |
| --- | --- | --- |
| ART-01 / W-ART | 既有CrownBoard疆域/地表与格线、CrownUnit.prefab的Feedback/HitFlash、单位正式Idle/Hit组；本地化CROWN_NORTHERN_WINTER中文“严寒”、英文“Winter chill”。疆域不以雪地贴图替代OwnerAt。实际“严寒 −2”沿原单位反馈区显示，普通人物保持完整待机，不出现攻击者、弹道或群体连线；死亡随后独立重受击、渐隐并移除。 | 通过 |

主代理检查正式Prefab文字引用、字号16和宽度/屏幕约束，来源标签与生命损失在同一浮字中可辨；既有雪地、道路、森林与格线边界仍可读，没有新增烘焙进人物的严寒图。当前W-08现场UI读回为：`疆域伤害 target1/2 text=严寒 −2 enabled=True flash=False sprite=Crown_NOR_OPR_Idle_A`；后续独立`死亡 target2 ... sprite=Crown_NOR_OPR_Hit_Heavy`。原尺寸帧36/48显示数字及待机，57显示重受击淡出，72显示目标清理。全部80帧的连续编排与上述现场值一致。

[生命反馈](../media/2026.11.06/northern-winter-territory/review/winter-hp-feedback.png)、[静默命中](../media/2026.11.06/northern-winter-territory/review/winter-silent-hit.png)、[独立死亡淡出](../media/2026.11.06/northern-winter-territory/review/winter-death-fade.png)、[清理末帧](../media/2026.11.06/northern-winter-territory/review/winter-cleared.png)均是本次实际视频的原样解码帧，不是重画场景。现场读回归档[w-08-live-feedback.txt](../media/2026.11.06/northern-winter-territory/review/w-08-live-feedback.txt)。

隐藏编排与FUNC-05关联而独立核对：事件捕获可见性，Board只绘制观察者VisualVisible中的目标。四席位隐藏目标的Observer/Target/CellMask均10，可见目标均15；观察者2不获隐藏目标日志或坐标。没有用公共演出或来源标签绕过迷雾过滤。

### 2.3 程序功能验收

| 本篇编号/case | 实际操作与直接事实 | 结果 |
| --- | --- | --- |
| FUNC-01 / W-ALL | 四席位、两北境，实际北境疆域中包含北境自身、同盟共和国、敌方帝国、公开ChangeOwner后的中立单位、飞行双足飞龙及大型单位。实际帝国EndTurn命中1/2/3/4/5/7/9/10共8目标，各一个HpLoss2事件；明确双盾夹具6/4，ShieldLoss/TemporaryShieldLoss均0，首批快照保留6/4。正护甲大型单位同样损2。 | 通过 |
| FUNC-02 / W-NORTH | W-06及四席位子场景真实北境EndTurn均0严寒事件；祷告与目标Wait移动均不额外触发严寒。 | 通过 |
| FUNC-03 / W-FOOTPRINT | Seed20261127经公开Set/FlushDirty设置两个据点繁荣3；两只2×2的真实OwnerAt分别为[1,1,0,1]和[3,0,3,3]。实际帝国EndTurn每只恰一个HpLoss2，不按四格或两北境席位倍增。 | 通过 |
| FUNC-04 / W-DEATH | 2HP目标受真实严寒，双盾6/4保留至死亡快照；Died通知1、Removed通知1、死亡事件1、无反击，统一移除。附近RobinHood经验0→14，与原DeathExperience返回14一致；再推进完整北境/帝国回合，经验仍14、通知仍各1，无重复死亡。 | 通过 |
| FUNC-05 / W-MULTI-FOG | 四Local、Fog=true，帝国席位1和共和国席位2连续真实EndTurn，各对8目标一次−2，无每轮封顶。隐藏目标10的三mask=10、可见目标1的三mask=15；ForPlayer(2)没有隐藏#10或39,39，观察者2无该目标可见性。 | 通过 |

名单稳定回归：Seed20261129的首个2HP目标在Died通知中由一次性夹具经公开Set/FlushDirty将V1转给帝国，使第二目标的实际疆域0→1；第二目标仍被本批初始名单命中一次2HP。夹具监听在finally移除并回池，没有修改生产规则，也不冒称是玩家完成了据点攻占。

死亡与祷告共享回归：W-06实际祷告目标转敌即时取消退款20、Acted不返、转回不续唱；W-07目标经生产Path/Wait到距离4取消退款，剩余移动返回距离3不续唱，期间严寒受伤不取消且SP0；W-08目标严寒死亡使存活牧师立即取消退款，施法者自身严寒死亡则没有退款/后续治疗或Channel图。两种死亡分别实测，未读取已回池死者SP冒充可用载体。

旧伤害回归：重复静默严寒后，实际牧师近战及RobinHood反击均产生默认SuppressHitReaction=false，现场观察到正常受击姿态/闪白。公开ApplyAreaDamage(creator4,owner1,target2,2,null)的最小功能调用同样默认false，普通盾6→4、HP不变；该项仅证明原区域提交与默认行为，不声称运行了完整区域技能或区域动画。池化检查另确认同一实例复用后PlayHitReaction恢复true、引用/数值清空，旧JSON事件缺键仍默认受击。

回合主干回归：Seed20261130的帝国Surrender退休后自动结束只结算一次严寒，两个北境单位各2HP并进入共和国2；随后2→3→0→2跳过退休席位1，两个北境结束均无额外伤害。最后将北境0单位设为2HP，再由共和国2退出触发自动严寒，该单位死亡、胜者3即时确定，北境3的OwnTurn未增加，证明胜负在NextPlayer/BeginTurn前结算。

跨分类关联：W-ALL/FOOTPRINT/MULTI-FOG证明目标与信息规则，W-DEATH证明统一结算，W-ART独立判断来源文字、人物姿态和死亡组合；不会用数值通过代替ART。无落盘Assets验收C#，临时对象、解码纹理与监听均按作用域清理。

## 3. 待决策技术项

全部八席位、所有自定义地图和极端Buff组合没有穷举；四席位已覆盖多非北境、多北境、跨格、死亡和迷雾核心条件。多人每轮伤害随非北境席位数增加、北境自身也受伤均按原稿字面执行，没有加入免疫或封顶。未来若调整平衡，应作为明确设计变更，而非在本篇偷偷改变受伤对象。

## 4. 详细审查意见

最终结论：通过，本篇ART-01、FUNC-01～05及死亡、祷告、普通伤害、退休/胜负/自动换席关键回归均通过。正式流程的错误ID、非法地形/建筑夹具在挂载前被拒绝；纯catalog投影与启动后HQ替换不同，首次边界断言也拒绝，随后按ActiveMap重算、核对真实OwnerAt再执行。没有为错误夹具修改生产逻辑，实际主干没有触发新的生产修正回路。

实施阶段审查成立项为旧CSV缺列兼容和自动结束后的胜负重验，均在正式验收前修正。用户随后指定统一入口及现有伤害对象bool，沿原Plan纳入最小增量，Prayer round4/严寒共享round2独立代码审查通过，无阻断发现；早期临时审查文件被并行清理，其历史不伪称仍在，当前增量审查及本Review自足保留边界、处理与验证事实。祷告原retry1/2不重置。

框架边界通过：阵营CSV两项可选字段，其他阵营旧默认0/空；同一池化CrownDamageEvent增加PlayHitReaction=true并回池重置。普通、区域与严寒经统一ApplyDamage调用原Absorb，穿盾为默认不启用的可选参数，原减伤/回调/经验归属不搬迁。严寒false反向传至事件SuppressHitReaction，旧记录默认false，数字与独立死亡继续执行。名单用现有池，释放引用后CollectDead；UI沿原Prefab/浮字、疆域与动画，无并行战斗系统、单位ID特判或新计时器。

官方编译0C#错误；实际关键玩法清理日志边界后0生产Error/Exception。内联探针签名错误未执行，修正后重建边界；视频解码的两条WindowsMediaFoundation色彩primaries回退单列，不冒称为游戏错误或零日志。一次Runtime工具在共享Play已停止时自动进入空菜单，身份保护阻止操作；确认空菜单由本任务自动启动且无战斗状态后结束，再用正式Launcher进入W-08。其他任务场景替换时均不沿旧引用继续驱动，偏差完整记录于任务报告。

本篇通过与整个批次提交分开：共享工作区尚有其他任务及混合改动，须按明确归属提交并完成Git清洁审计，不能把本篇Completed当作整个用户目标已完成。


最终收尾复核：官方refresh返回0错误/0警告，已结束本任务完成态运行。验收自动修改的LoadingTimeData经公开SetLoadingTime和Editor保存恢复34项HEAD基线，git diff --quiet确认相等；没有手写序列化资产或meta。现存Plan/代码审查会话结果再次核对均通过，三名审查代理均已完成并结束活动。临时解码图片的递归删除被自动审批以blocked by policy拒绝，保留为本地核验证据；没有落盘临时测试源码，解码对象、纹理与监听均已清理。