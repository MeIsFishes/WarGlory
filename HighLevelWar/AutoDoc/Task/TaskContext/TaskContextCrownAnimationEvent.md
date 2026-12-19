# TaskContextCrownAnimationEvent

## 1. TaskContext声明

TaskContextCrownAnimationEvent；HighLevelWar.TaskContextCrownAnimationEvent。继承 BbxCommon.TaskContextFrameAnimationEvent，通用动画、事件帧和音频输出由底层基类提供。

## 2. 使用场景

承载一次动画帧事件。Actor始终是这段动画的主体，Interaction是其互动方：攻击时分别为攻击者和目标，受击/死亡时分别为被击者和攻击者，命中特效时分别为附着单位和施法者。移动可以没有互动方。引用仅在同步事件期间借用，不持有到之后的战斗结算；动画候选筛选仍使用独立的TaskContextCrownAnimation。

同样承载动作投射物准备阶段的同步样式选择与弹道求解：Actor为发射方，Interaction为目标，Animation为源动作资产，CombatEvent为已结算事件。重力模式依赖本颗投射物的起终点。样式及求出的飞行参数通过ProjectileStyle和HasProjectileStyle返回；回收时同时清空参与者、端点和输出，不保留到下一次调用。

同样承载角色程序表现的同步样式解析，Actor为当前动作或受击主体。候选帧索引、位移、虚影与独立特效样式复制到当前表现事件作用域，沿原动画或命中时钟采样；Context回池不终止已复制的样式，但会清空全部输出标记与配置引用。目标 Impact 可提交按 Actor 占地短边计算的倍率与脚底对齐标志。

延迟区域到期表现也使用本Context：CombatEvent为捕获等级的区域爆炸事件，Actor、Interaction与源Animation可空；CrownDelayedAreaBurst通过已有Overlay节点提交独立特效，通过已有FadeOutSeconds声明末帧渐隐。调用方复制结果并沿原表现时钟播放，Context不跨帧持有。

区域球体与爆炸实例创建时执行伴随音效图，注入时执行交互音效图，Animation 提供对应正式动画配置，AudioOutput 为该表现实例持有的可停止声音作用域。Context 同步回池不截断循环声音，实例销毁停止自身全部声音。普通提示及战斗兜底音效复用本 Context，允许 Animation、Actor、Interaction 与 CombatEvent 为空。

## 3. 字段列表

- ShaderPresentation，CrownShaderPresentation，Shader Task 的同步输出，可空。空值表示未提交。回池清空，已提交配置供调用方沿表现时钟采样。

- PreviousCandidateFrame，int，上一次本组攻击选中的候选；可空，默认-1表示无上次值，单候选允许重复，回池复位。
- AttackHoldSeconds，float，本次姿态保持输入；可空，默认0表示使用图中末击保持；非末击为攻击间隔，显式姿态为声明时间，回池清零。
- ReactionDuration，float，受击整段位移持续时间；条件可空，受击位移启用时必需，单击为资产时长，多击为原时长加首末实际命中跨度；回池清零。

- PresentationStyle，CrownAnimationPresentationStyle，本次同步解析的候选帧、HoldSeconds持帧时间、位移、虚影及独立特效样式；可空，默认全关闭；HasFrame为true时Frame是主体选择输出，与事件输入Frame独立；Overlay、InteractionOverlay 和 InteractionBackdrop 分别保存主体、互动方前景和互动方底层特效的配置引用及采样参数，不持有参与者或UI，回池清空。
- CombatEvent.AimArea，RectInt，已选目标矩形的值快照；条件可空，零宽高表示原事件未声明区域，ActorToCapturedArea叠层必须为正尺寸；不引用技能查询Context或范围集合。Overlay的Placement、FadeOutSeconds分别声明喷口至该区域的布局和序列后的尾段渐隐，不修改事件中的战斗规则。
- FirstCandidateFrame，int，合法候选区间的下界；条件可空，选帧图不可空，默认0；显式攻击或技能姿态由入口设为事件指定索引，其他情况为0。
- LastCandidateFrame，int，合法候选区间的上界；条件可空，选帧图不可空，默认0；普通Action为列表末索引，显式姿态与下界相同，其他序列为0。空列表在运行图前拒绝；回池与下界一起清零。
- HasOverlay，bool，本次是否已提交主体叠层，默认false表示未提交，true表示已提交，互动方两个叠层各自按对应 Animation 是否为空判断，相同输出重复提交报错；回池清零。
- HasMotion，bool，本次是否已提交位移；可空，默认false表示未提交，true表示已有唯一输出，重复提交报错。
- HasEcho，bool，本次是否已提交虚影；可空，默认false表示未提交，true表示已有唯一输出，重复提交报错。

- Actor，CrownUnitState，动画主体；条件可空，非单位或无附着目标的效果可空，默认null。
- Interaction，CrownUnitState，动画互动方；可空，独立移动等没有互动方时为空，默认null。
- Animation，FrameAnimationAsset，继承的源动画资产，业务可提供 CrownAnimationData；条件可空，独立验证调用可空，正式帧事件不可空，默认null。
- Frame，int，继承的当前事件帧索引；不可空，默认0表示首帧，正式事件必须位于动画帧范围内。
- CombatEvent，CrownBattleEvent?，对应战斗表现事件；可空，并发移动等无单个战斗事件时为空，默认null。投射物稳定脱手采样读取已有Actor/Target/Player整数身份、Cell.X/Y落点、StrikeIndex逐石序号、DamageRoll已结算抽样与AttackId字符串；不改写字段，不重掷伤害，无事件时仅使用端点数值采样。
- AudioOutput，IFrameAnimationAudioOutput，继承的通用音频请求出口；条件可空，音效Task不可空，其他事件可空，默认null。
- ProjectileStyle，CrownProjectileStyle，本次选中表行的图片、AnimationId、Beam/保持、回旋/SpinSpeed及可选弹道解；条件可空，HasProjectileStyle为false时忽略，默认空结构。HasBallisticTrajectory为false时使用Speed/ArcHeight；为true时Velocity与Acceleration为Y向上坐标的XY初速度及加速度，FlightSeconds为求出的正有限落地时间。
- HasProjectileStyle，bool，本次是否已提交投射样式；可空，默认false表示尚未提交，true表示已有唯一有效输出。
- ProjectileModel，CrownUnitPoses，可空，单位发射时引用当前布局，Frame 选定姿态。世界起点和连锁续段为空，回池清空。
- ProjectileFacingLeft，bool，单位发射朝向，默认 false，按布局的 CanTurn 决定镜像，回池重置。
- EffectOffsetX / EffectOffsetY，浮点黑板参数，单位为地图像素，默认 0。攻击行按轴覆盖动画 Task 参数，主体层与投射物共用。互动方使用 TargetOverlay 和 TargetBackdrop 前缀。
- ProjectileStart，Vector2，输入单位中心或显式世界起点，节点解析挂点与出膛距离后写回发射点，逻辑格坐标且Y向上；条件可空，重力模式不可空，默认zero且原点合法；所有分量须有限。
- ProjectileEnd，Vector2，投射物落点，与发射点同坐标系；条件可空，重力模式不可空，默认zero且原点合法；所有分量须有限。
- HasProjectileEndpoints，bool，端点存在标记；可空，默认false表示未提供端点，true表示两个端点均已提供；重力模式必须为true。

- PresentationStyle.Displacement，CrownAnimationDisplacement，既有位移事件的延迟、时长、缓动与弧高；条件可空，未启用时使用原有位移表现，默认空结构；不改变逻辑占位，随样式整体回池清空。
- PresentationStyle.GroundImpact，CrownGroundImpactPlacement?，命中动画的格锚点、格内偏移和水平镜像。默认空值，随样式整体回池清空。
- PresentationStyle.Echo.FollowDisplacement，bool，虚影是否跟随交互方位移；可空，默认false表示跟随主体自身，true只移动虚影并保留主体位置；随样式整体回池清空。
- CombatEvent.HasPresentationValue / PresentationValue，bool / double，可选数值快照；可空，默认false/0。由提交动作的Task在事件发生时复制，动画Context不读取已回池的技能黑板；有值时须有限，零是合法值。
- Crown.Presentation.HasValue / Crown.Presentation.Value，浮点黑板事实，来自上述事件快照；每次在作者参数注入后统一发布并覆盖，不可用作者参数覆盖保留命名空间。无值时为0/0；图可判断存在标志保留原作者参数。样式缓存键包含存在标志和数值，避免不同事件值复用旧样式。
