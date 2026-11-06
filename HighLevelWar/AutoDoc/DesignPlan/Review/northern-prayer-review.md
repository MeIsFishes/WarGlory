## 1. 实现方式

复用单位Channel、技能Task和治疗结算实现祷告，沿位置/死亡/转属通知中断退款，并以既有动画、范围、连线与浮字展示状态。

## 2. 验收

### 2.1 验收方式

主代理通过正式CrownBattleStageEntry、GameStageEntryLauncher与CrownBattleStageGroup执行流程log，并独立检视ART。与名册普通战斗、冰息冻结、仪式、原Will施工和最后Horn强制位移合并，保留本篇ART-01与FUNC-01～05原编号。

既有Seed20261107/10覆盖正常、自身、移动离开返回、受伤、目标/施法者死亡与转属；Seed20261112将Prayer与Will施工共享加载失败修正后复验。Seed20261113补选中UI与中断浮字，最后Seed20261114与角抛实际合验强制位移。AI补验Seed20261117由RoleAi northern-voivode自主施放，主代理只结束人类回合。首次Editor角色表未加载被入口校验拒绝，随后沿真实CSV公开读取角色；一次Launcher派发留在菜单，经同一入口公开CreateStageGroupBuildCallback单次派发到正式具名StageGroup后执行，没有写运行时组件或另造Stage/Play调度器。

本篇初始代码round1后有两趟验收修正：retry1解决共享未完成Sprite多消费者加载，round2通过；retry2补中断解释浮字，round3通过。两趟均实际重验，未开启第三趟。后续Horn自己的修正次数没有重置或占用本篇历史计数。并行清理移除了早期Temp原日志，本Review自足摘录实际输出；已归档本篇祷告UI视频和Horn最终三段视频仍可复核。本任务验收结束时原入口恢复a1eaaf8b用户Goblin配置，git对象72070794119226936be1a9121935933beefaf4cc一致、Editor停止/Main无脏内容；最终提交前另有Play会话，保留其运行，未再次调用切换模式工具。

用户后续明确要求“祷告不需要双姿态”，本次变更沿原Plan记录、代码round4独立通过，不重置retry1/2。当前实际Task验证：delta0/1.5/3.1/20均Frame0/Running；Channel取消后Scope.Dispose使Frame=-1；重复Dispose安全；Context回池清Unit/Animation/Frame；资源Scope释放后Count0，共8项通过。原施工五等级141项通过。此前首个取消探针错误要求行为树Root停止，修正探针后按实际Scope契约通过，没有为探针另改生命周期。官方刷新编译0错误。未改动的治疗、范围、退款、死亡、AI规则继续复用下表和跨篇实际证据；单帧/回收用本轮结果，不用旧录像推定。

### 2.2 美术资产验收

| 本篇编号/case | 资产、编排与直接观察 | 结果 |
| --- | --- | --- |
| ART-01 / PRAYER-ART | 按2026-11-06新增用户要求，牧师正式PrayerChannel保留Crown_NOR_OPR_Channel_A单一持续姿态，原角色服饰/杖/俯视/握点一致；选中时金色3格范围、单目标连线及目标/剩余1回合/离开退款说明。正常治疗沿Shared_Effects_HealingImpact独立圣光，不显示群疗；中断时断线并蓝色“祷告中止，返还20SP。”；强制位移时取消及退款与角抛分开结算。 | 通过 |

实际资产：`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_OrthodoxPriest/Crown_NOR_OPR_Channel_A.png`，正式`Data/Animations/Northern_OrthodoxPriest/Northern_OrthodoxPriest_PrayerChannel.asset`仅引用A，与模型PrayerChannel映射、原CrownBoard/CrownCellHint和单位浮字一致。已检视的A帧继续使用；B的运行图、独立原图和manifest记录已沿正式流程删除，完整源表仍保留。通用Channel按实际非空帧数工作：祷告恒持第0帧，原施工双帧周期保持，不将移动0.6秒误套到吟唱。

[范围和单目标连线视频帧](../media/2026.11.06/northern-prayer/review/channel-range-link-video-frame-10.png)、[中断退款视频帧](../media/2026.11.06/northern-prayer/review/interrupt-refund-video-frame-25.png)来自已逐帧检视的`northern-prayer-selected-ui-retry2.mp4`；八秒80帧完整解码并检查10/25/30等，25完整可读、随后连线消失。成功圣光及+23在共享施工完成录像中已检查；该片前段有加载/横幅遮挡，不把它单独当作完整连线证明。跨篇强制位移录像由Horn正式media归档，人物在自身尺度中飞行，不换模型。

### 2.3 程序功能验收

| 本篇编号/case | 实际操作与直接事实 | 结果 |
| --- | --- | --- |
| FUNC-01 / 正常完成 | 满20SP实际施放变0并占攻击/锁移动，N+1原恢复前一次治疗；共享施工中MAM100→123（raw23）、另一轮123→143。Viking40→45实际5、护盾8保持；自身22→30实际8，不回盾/不超上限。牧师6,7与MAM3,9锚点距5、最近占地距3，实际接受，确认按完整足迹计距。 | 通过 |
| FUNC-02 / 离开返回 | 目标正常移动首次至最短距离4即Channel清除、存活牧师退款20；目标再回距3不续唱。选中UI复验路径1→0、SP0→20、Actedtrue；退款不返本回合行动。 | 通过 |
| FUNC-03 / 位移、目标变化 | 目标被真实射击军击败、目标公开ChangeOwner转敌均即时取消退款且不再治疗；牧师转属也退款而不返行动，再转回不续唱。最后真实Horn把吟唱牧师3,7→3,10，仍与原目标相邻但因施法者离开Origin立即取消，SP0→20/Actedtrue，随后受18物理伤害；MAM费用另30→10。 | 通过 |
| FUNC-04 / 受伤与SP门控 | 非致命弓伤使牧师30→24仍保留Channel，N+1正常完成；吟唱期间及完成当次SP均0，下一正常己方恢复5。最后普通自疗到30与Horn共验继续成立。冻结控制沿原取消入口中断并退款，不由“受伤不中断”覆盖控制效果。 | 通过 |
| FUNC-05 / 施法者死亡 | 牧师被北极熊实际击败后无存活施法载体、无后续治疗，也没有为死者生成可使用SP；原回收与Channel动画清理。死亡与目标死亡区分记录，未用已回池对象的SP字段假称存活退款。 | 通过 |

本轮与严寒W-06/W-07共享补验：目标ChangeOwner转敌即时取消退款20且Acted保留，转回不续唱；实际同盟目标由Wait+Path移至距离4即取消退款，再用剩余移动返回距离3仍不续唱；期间严寒伤害不取消Channel且SP0。正式日志归档严寒review/w-06-flow-log.md、w-07-flow-log.md，本篇FUNC-02/03与FUNC-04中受伤不取消分支复用这些直接结果，不把未执行的W-08当作证据。

关键旧功能共享回归：Prayer与Will Construction可同时吟唱，下己方MAM100→123、牧师SP0/Channel空，塔Completedtrue/Expires5、WillSP25；再同时开始后调用原Cancel移除施工草稿，WillSP5不退，而另一祷告保持并次回合123→143。资源修正后FrameAnimationVerification完整Passed，未完成双消费者、取消、代次/失败重试/引用/纹理共享/回收覆盖，最终ActiveAnimations、SpriteRecords、TextureRecords均0；Editor PendingReleaseBytes701672为延迟卸载账目，不称原生字节即时归零。

AI补验：一级首都、初始食物0，AI牧师6,7满20SP、猎人3,7为10HP，人类敌猎人17,13，Fog=true。AI自己选择祷告目标2，第一己方结束牧师SP0/ChannelPrayer/Target2；猎人自行移至5,9仍在足迹射程3内。主代理只提交人类EndTurn，下一AI己方猎人10→25、牧师SP0/Channel空，PhaseReady；未代AI发技能命令。

单位JsonUtility序列化往返与独立Copy保留KindPrayer/Target2/Paid20/ReadyOwnTurn2/Origin6,7/SP0，非完整存档菜单续局。所有关键实际玩法建立清理日志边界后Error/Exception0；两次REPL签名/命名空间探针编译错误未执行玩法，修正探针后重建边界；既有Bridge菜单/VS探测与VideoPlayer色彩回退分开记录。

## 3. 待决策技术项

项目没有在本组提供完整存档菜单入口，已验证状态序列化/Copy，不能由此声称UI存档续局。非常规SP上限动态改变时的退款裁剪已沿标准上限函数实现，但没有单独穷举全部Buff组合。转属分支通过生产公开提交入口验证，不宣称玩家完整占领动画或外交流程。

## 4. 详细审查意见

新增用户需求的单姿态及共享伤害增量经独立round4代码审查通过；此为明确需求变更，未重置既有retry1/2次数。正式资产读回仅A；单帧在0、1.5、3.1、20秒均Frame0 Running，取消及作用域Dispose后Frame=-1、重复释放、池化Context清空与租约释放共8项通过；原Channel五等级141项通过。共享伤害沿原ApplyDamage/Absorb，PlayHitReaction默认true并回池恢复，严寒false；原普通/区域命中、死亡归属及祷告受伤不中断语义保持。W-06实际正式祷告后转属即时取消、退款20且行动不返，真实严寒穿盾及独立死亡仅一次，与本篇最后角抛、普通攻击和AI祷告共用回归。严寒全篇其余验收由其自身Review追踪，不以这些结果替代。

最终结论：通过，ART-01、FUNC-01～05与共享施工、资源、AI关键回归均通过。初始代码审查保留；retry1资源并发错误经round2复审及完整原验证器、双Channel完成/取消实际回归关闭；retry2仅中断说明沿原SP事件浮字，round3通过并真实录像可读，原SP值与时序不变。Horn补验覆盖此前未完成的强制位移主干后，才形成本篇正式Review，不提前或缩减条件。

框架边界通过：同一CrownChannelState增加Prayer类别，原Construction默认与池清理保留；BeginTurn在自然恢复前统一完成，SP门控只覆盖对应己方回合。CrownHealingRules.Resolve承担治疗，位置/死亡/转属通知承担取消；UI只消费状态及原事件，单体连线与范围沿CellHint，未新建治疗系统、UI或私有资源管理器入口。

必要资源框架修复把共享未完成加载改为UniTaskCompletionSource扇出，保持原公开契约和独立引用/取消/失败移除；没有复制资源系统。SpFeedbackLocKey为原SP恢复事件的可选本地化字段，旧空键保持+N SP，新字段往返保留、旧JSON缺键为空/原5与10数据保持。早期Temp报告被并行清理，关键发现、轮次、处理和实际事实已在本篇保留，不依赖临时文件单独存在。

用户单姿态修订的增量审计：CrownChannelAnimation仅将固定两帧限制改为非空帧序列，时钟按FrameCount计算，原TaskApi/资源租约/回收契约不变，无单位ID特判。主代理已复核round4、当前正式asset、A运行PNG、8项单帧和141项原施工证据；本篇完成结论保留。当前严寒静默受击的死亡经验/表现验收属于严寒剩余范围，不能由本篇结论代替。提交仍需与共享源码差异和严寒Review一起安全归属；Completed不代表整个用户目标已完成。