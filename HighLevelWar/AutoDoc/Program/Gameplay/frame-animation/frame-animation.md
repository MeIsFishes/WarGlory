# 逐帧动画资源与事件

同一来源代次的在途精灵加载由资源层使用多等待者完成源共享。多个动画同时等待同一未完成精灵时，各自取得引用；加载只执行一次，失败与取消向等待者传播，临时持有在等待者建立引用后归还。公开ResourceApi、动画序列格式与业务表现时钟不变。

## 1. 核心数据来源

### 1.1 Component

CrownBattleComponent 的 Animations 维护当前表现事件候选与准备租约，CrownMoveFlight 持有自身移动动画资源。UI 控件与原生 SpriteRenderer 的 FrameAnimationViewResources 持有实际显示帧，避免暂停、末帧或遮挡副本被空闲缓存淘汰。

ChannelAnimations按单位身份持有本次持续施法的Task作用域、专用Context及资源准备租约。CrownChannelState保存SkillId与施工关系；表现快照复制这些状态，切换快照时先重绑Context再回收旧快照单位，不复制Task或另起时钟。

### 1.2 Csv和ScriptableObject配置项

FrameAnimationAsset 定义通用 Sequence：完整帧图片 Key、时长、配准、UV、事件参数、随机池和显式依赖。CrownAnimationData 派生该类型，保留外观路由、条件、动作参数及根级 SettlementBody 扩展；通用配置只维护一份。

单位普通攻击采用单姿态候选，规格见[单位 skill](../../../../.codex/project-files/skills/edit-unit/SKILL.md)。投石车、弩车及完成态瞭望塔保留原资产ID与_Heavy候选，共享GroupId并按条件互斥选择。人物姿态保持时间来自正式帧与表现Task跨度；近战接触和投射物释放从零时刻开始，投射物受击从实际抵达时刻开始，声音使用该事件的独立游标。

Hit组分别保存轻、重受击姿态，覆盖英雄、科技外观、召唤塔与施工态。受击开始时点沿实际命中计算；位移、虚影及反应跨度来自正式表现Task，结束后沿原反应绘制逻辑回到待机。

Action、Hit的角色姿态保持单帧；Move由正式Sequence配置至少两张不同图片，独立Impact效果分别维护帧数。角色单帧不限制特效序列长度，当前白光束与治疗粒子分别读取十二张独立绘制帧。所有单位的致死反应直接使用Hit组的重受击候选，沿同一Sequence、资源准备和声音事件执行，再由表现控制器渐隐。

正式投射动作均通过ProjectileTaskKey与类型化ProjectileTaskParameters调用独立CrownProjectileStyle图，生成样式和可选端点弹道解；投射物仍由原飞行系统持有、复用并沿原事件时钟推进。补接Task的动作两分支使用相同原始参数，保留速度、尺寸、弧高、光束及回旋规则；此前已有Task的动作保留原参数。英雄投射动作同样接入Task，但其Sequence与动作标记保持原配置。具体职责见[投射物Task图集](../../../Task/TaskGraph/CrownProjectilePresentation.md)。

单位、攻击和模型标识使用英文阵营名与完整单位名；模型追加Level、Caravan、UpgradeCombination等完整变体名，跨阵营共用单位以Shared开头。单位动画业务Id与资产文件名一致，例如`Empire_Archer_PrimaryAttack_Light`；实际GroupId同样带完整模型前缀。模型的IdleGroup、MoveGroup、HitGroup与ActionGroups右值指向这些实际组，左值保留通用行为请求名，攻击及技能沿原请求映射选择。共享命中特效使用Shared_Effects前缀。图片SpriteKey、本地化Key及Task key属于各自独立资源契约，不从新单位ID推导。

持续施法技能成对配置CrownSkillCsvData.ChannelTask与ChannelAnimationGroup，施工技能必填。后者经当前模型ActionGroups映射到SkillAction双姿态；威尔各级ConstructionPoses仅保存举锤、落锤，两帧无事件、无表现Task和投射物。实际轮换时间来自持续Task节点FrameInterval，Sequence作者时长仅供通用预览，不再消费旧的持续、起手或收势动画组。

FrameAnimationCacheSettings 提供视觉缓存预算、水位与准备批量。CrownUnitModelCsvData 和 CrownAttackCsvData 继续路由动画组。资源 Key 是不带扩展名的文件名，区别于业务 Id。CrownAnimationData 在公开 Load 生命周期中将业务 Id 与 ResourceKey 同时注册到 DataApi，两者指向同一个对象，枚举不重复；Unload 仅在引用仍指向自身时释放两个索引。大本营 UpgradeAnimationKeys 使用 ResourceKey，原有按业务 Id 查找的调用继续有效。

动画完整帧原图位于 `ArtSources/Animations/Originals/`，历史制作描述保存在 `ArtSources/Animations/FrameBakeSources/`，不参与当前配置和加载；`Assets/Resources/Crown/` 中的动画图片是保持原键与配准的运行派生图。`CrownAnimationResolutionAssets` 由布局的 MapSize、帧 Scale 与 CrownMapZoom.ArtResolutionZoom 计算地图像素需求；该精度预算独立于导航Maximum，新manifest的历史字段MaximumZoom仍记录素材预算。共用图片取最大需求，未独立量测的非单位图集保留原精度。预览生成读取原图，不从运行图累积降采样。完整UV的同一Move序列还统一每显示单位的纹理采样精度：某帧因独立消费者保留较高原图精度时，其余帧提高需求以避免清晰度交替，输出仍以各自原图为上限，不插值扩大。此流程只改变离线图片精度，不改变 Sequence、事件或租约生命周期。

`CrownAnimationResolutionAssets.Plan(visuals)`支持按已登记外观限定重算范围，范围外的原图和输出记录原样保留。范围内无精度保留原因、且未被其他外观动画或显式图片依赖引用的图片，按当前正式帧重算需求，使配准尺度修正后能去掉历史过高需求；跨外观共享或有保留原因的图片继续保留既有最大需求。不传外观集合时沿用全量规划。`Start(background, spriteKeys)`可限定本次生成的已规划图片键，继续沿原Continue、导入验证与Finish流程执行；未指定图片集合时沿用全量生成。原图hash、运行图并发修改检测和GUID检查在两种范围下相同，范围筛选不构成新的参数配置源。运行PNG尺寸变化后先完成Editor重新导入，再核对纹理尺寸和Sprite，不能只验证磁盘PNG。

离线完整帧制作可用CrownSpriteRepairAssets.ComposeLayers把已有画稿、刚体渲染层及同帧前景合成到指定画布。图层输入为源图片、像素空间的枢轴/位置、统一缩放、旋转、水平镜像和可选裁取多边形，采用预乘透明度采样及source-over合成；输出限定ArtSources下的PNG。该工具只处理图片，不写动画资产、布局、事件或资源索引，正式接入仍走原图登记和通用精度导出流程。

动作主体比例校正也沿该通用图片入口处理完整源图，然后由ImportSprite捕获原图、重新导出并导入运行PNG。主体比例依据同外观待机的身体地标量测，不用整图alpha包围框归一化。扩展透明画布时，正式帧Scale与Offset只补偿画布长边和中心变化，维持原图像素到地图单位的映射；不改变GroundMotion、UV、时长、事件、条件或表现Task。该处理不新增运行时缩放分支，也不把审图记录作为动画配置来源。

CrownPresentationData 的模型布局统一维护 MapSize、MapOffset 与 FacingCenterX，CrownUnitController.Pose 将其与原帧 Scale、Offset 共同应用；整套动作的尺度校正直接维护布局，原序列与事件保持独立。模型落脚基线按实际逻辑占地底边登记，属性条由 CrownUnitController 统一按占地宽高适配，具体契约见[战场单位操作](../../UI/crown-board/crown-board.md)。CrownUnitPreviewAssets.Build 支持按单个模型或模型集合筛选预览，共用既有原图读取与资源索引更新流程；导出在独立PreviewScene中创建相机、灯光和画布，完成后关闭该预览场景，不要求用户先保存未命名场景。CrownAnimationReviewAssets.Start 可指定统一取景范围，扩大取景时按 pixelsPerUnit 同步增加渲染像素，保持真实模型尺度与原帧配准。

移动姿态与脚步事件共用正式Sequence，帧数、各帧时长及默认时长由资产配置；作者资产和准备后的序列均拒绝单帧、重复图片和非法时长，模型移动组必须引用Move类型。统一按既有移动表现秒数采样，使用同一绝对帧游标驱动循环事件；原程序摇晃、距离模式及布局循环距离参数已删除。

CrownAnimationReviewAssets.Capture 在一次受控调用中完成有界的原生帧采样，适用于跨Editor update的预览被脚本域重载中断的情况。它与Start共用同一个Session、Sequence.FrameAt、CrownUnitController.Pose、固定相机和PNG/事件日志输出；时间步小于当前动作的最短帧时长，逐帧覆盖校验保持不变，不执行声音或事件Task。开始时将回执标为running，失败标为failed，成功释放资源并恢复原场景后才写入complete；读取时核对状态，避免复用目录时误认旧回执。异常和采样预算耗尽也沿同一Dispose释放临时场景、纹理和数据作用域。此入口只生成AutoDoc中的预览证据，不修改单位作者参数或运行时播放时钟。

普通技能以脱手或生效单姿态在零时刻更新已提交的可见快照；显式姿态步骤使用事件记录的命中时间。KnowledgeFrame保存long MovementSpent，应用快照时恢复，回池时清零；权威技能结算和原表现时钟不变。

CrownBoardController 的自目标技能动画由Actor绘制一次，随后不执行同体空目标反馈，避免CrownUnitController.Animate将已绘制动作重置为待机。普通攻击与自疗沿DrawEventTarget的ApplyActionPose与AnimationEffect；异体目标与召唤使用原分支。独立主体叠层沿DrawActorOverlay采样；治疗只在目标Impact层绘制一次。animatedActor参与原Breathe抑制及结束清理。

CrownUnitPoses.HealingEffectOpacity为治疗叠层透明度，SetPoseLayout读取并校验，与Flash及显式效果透明度共同作用于AnimationEffect。效果按正式Sequence采样图片、Scale与Offset；AnimationEffect在绑定帧并写入本次布局后调用CrownSpriteVisual.Refresh，同步原生SpriteRenderer几何，首次绑定及复用同帧改变模型布局均立即生效，不依赖后续重绑；EffectScaleWithModel决定EffectSize是否随模型画布尺寸缩放，GroundAnchor决定落地基准，结束清除图片租约。当前治疗粒子保持整场Offset固定，流动来自各张图中不同年龄粒子的绘制，不以整图平移替代。

独立主体特效由PresentationTaskKey及类型化参数解析为CrownAnimationPresentationStyle.Overlay；TaskOnceCrownAnimationOverlay只提交正式Impact资产、Delay、PlaybackRate与Opacity，拒绝自引用及递归表现图。资源由CrownAnimationRules.PrepareCurrent在原事件作用域准备，跨度计入原表现时长，Board按同一时钟采样既有Effect层，暂停不另起时钟。治疗反应跨度覆盖实际效果序列，防止尾部帧被固定反馈时长截断。

CrownAnimationReviewAssets.Capture可用candidateSources按已选正式帧键替换离线PNG像素，在相同生产Controller、正式布局/帧参数和固定镜头下检查候选；源图须位于ArtSources，日志保存来源、尺寸及SHA256。候选Sprite/Texture只存在于预览会话并在结束或异常时释放，不导入图片、不修改正式资产或资源索引；未提供替换时继续采样运行Sprite。

CrownAnimationReviewAssets.CaptureEffect在隔离Edit Mode场景使用生产CrownUnitController采样固定人物姿态及独立特效，输出双向PNG、联系图与效果帧/位置/透明度日志；不执行战斗或新增运行时播放器。

配置化单格挥击由目标Task同步执行有限姿态声明图，每步保存相对格、动作组、帧与保持时间，另配恢复姿态及纯表现Task。目标与效果Context复制值规格；公共攻击入口重新核对敌军、存活、可见与占格去重，无效项不产出事件、不占用时间。有效步骤压紧后把明确姿态、命中时刻、实际次数和总时长写入原战斗事件。资源、日志、快照、中断与受击尾部继续沿原事件生命周期管理。关键入口为CrownSkillRules.BuildPoseSequence、CrownCombatRules.Resolve和CrownPresentation.SampleActionPose。

人物动作不按累计帧时长播放连续动作序列：普通动作固定首姿态，配置化步骤显式选帧，持续施法由Task输出Frame。步骤保留施放前捕获的显示朝向，朝左时相对格仅镜像X，避免首个受击格使施法者转身；需要指定目标的其他技能仍先朝向所选位置。独立特效和投射物继续动态采样其序列。

共享完整图片通过 `CrownAnimationResolutionAssets.ImportSprite` 捕获原图并导入；`RecordFullResolutionImports` 只登记显式完成的全精度图片，不触发无关动画重导出。删除的原图与运行图同时不存在后，可由 `ForgetRemovedSprites` 清理显式指定的旧清单条目。帝国升级的首末帧引用静态主堡键，中间施工使用共同画布的独立完整帧，沿原 Sequence 和租约流程播放；模型原图与施工帧仍由同一原图清单记录。

## 2. 逻辑驱动

巨盾持弩民兵的移动背盾由正式Move图片表达，盾内侧贴背与当前视角的窄侧边已烘焙在完整新人物原图中；四帧沿同一Sequence采样。待机、攻击和受击沿原图片，不添加控制器持盾分支、第二播放器或运行时盾叠层。

### 2.1 System

CrownBattleSystem 与 CrownMovementRules 保持原表现时钟。界面启用资源准备后，选定动画未就绪时等待准备；纯规则模拟不启用界面资源门控。资源框架不增加统一运行时播放器。

CrownProjectileSystem的表现更新也在可操作阶段驱动CrownChannelAnimations。每个持续施法单位独立准备并持有配置Task；模态阻挡、移动或当前交战覆盖该单位时传入零时间步，恢复后延续相位。取消、完成、死亡、换次施法、换模型或战局结束清理旧作用域；单位隐藏不创建额外Task。战局Component回收先释放Task，再释放Context、资源和借用单位。

#### 2.1.1 重要的System顺序依赖

资源索引及 Crown 数据先于动画准备；准备完成后才推进对应可见演出。UI 图像和材质解除引用后释放帧租约，最后持有消失后才允许回收原生对象。

### 2.2 StageListener

当前无独立 StageListener。现有战场和地图编辑器准备项管理初始资源，页面关闭沿既有 UI 生命周期释放。

### 2.3 关联Task启动入口

大篷车升级经原属性响应授予will-caravan被动，技能表PassiveTask指定CrownPassiveMovementModel，绑定TaskContextCrownPassive。TaskApi.AttachTask沿单位被动作用域持有事件图；TaskCrownMovementModel监听独立移动表现起止，输出该次操作的移动模型启用身份。具体MoveVisualId与MoveGroup仍由模型表唯一配置；CrownAnimationRules.Movement与CrownUnitModelRules.MovementPoses消费输出。节点不轮询、不写权威模型，结束后撤回输出并重新解析当前人物；快照与并行移动各自持有作用域。

Sequence.Events 通过 TaskKey 引用同步事件图。FrameAnimationEventInvoker 应用预解析参数，业务在需要时补充保留字段，然后经 TaskApi 执行。TaskContextFrameAnimationEvent 提供通用动画、帧与输出；TaskContextCrownAnimationEvent 派生并增加单位、战斗事件和投射信息。

底层 FrameAnimationSound 图与业务 CrownAnimationSound 图分别绑定具体 Context，共用 TaskOnceFrameAnimationSound。轻受击使用 Crown_Hit_Light，重受击与致死使用 Crown_Hit_Heavy；声音事件直接读取同一反应时钟的帧并保持独立游标，阻塞期间不前推，换事件重置。通用节点提交音效，业务输出策略管理音量、分组、并发、暂停和关闭。

持续施法入口由技能表ChannelTask读取，绑定TaskContextCrownChannelAnimation；通过TaskApi.CreateScopedTask创建，调用方只用TaskExecutionScope.Tick/Dispose管理时钟和退出，不访问Task内部生命周期或加入全局帧队列。当前CrownChannelAnimation图输出Frame；Board只读取当前Frame与已准备资源并调用原Pose，不发送声音或特效。图集和配置见[持续施法双姿态](../../../Task/TaskGraph/CrownChannelAnimation.md)。



### 2.4 调用链路梳理

共用图片的离线缩小复用 `CrownAnimationResolutionAssets.PlanSharedSprites`、`Start/Continue` 与 `Finish`，不增加运行时加载分支。`PlanSharedSprites` 可选择归档未登记的完整源图到 `ArtSources/General/Originals/`，已登记或已有动画原图继续沿原路径；源/运行映射、hash 与导出尺寸仍维护在同一 manifest。可选像素网格使图集输出宽高对齐单元边界，原有调用默认行为保持不变。`SourcePath` 优先解析登记源路径并缓存两类源目录，已登记源缺失时拒绝回退运行图；生成、重新登记与清理均保留该路径归属。

当前整理后的 UI 图片按最大实际显示需求生成，独立投射物按场景显示需求覆盖最高地图倍率。Sprite 裁切与子资源 ID 由 Unity 导入流程维护，PNG 与导入纹理尺寸一并核验；资源键、帧时序及业务布局不因离线精度变化而改变。

复苏之风、动作如潮和飞锤各级均为SkillAction单帧，前两者使用举剑生效姿态，后者使用锤子已脱手的姿态。CrownPresentation.SampleActionPose在实际往返期间保持脱手，返回时恢复Idle，总演出覆盖往返与命中反馈。投射物沿原飞行、旋转和命中系统执行，姿态帧数不决定飞行速度。车队采用两张完整车体与真实轮辐相位，原生审图及单位帧窗口沿同一正式资产展示。

持续施法状态沿单位作用域准备正式双帧、驱动配置Task并把当前姿态交给Board；关键入口为CrownChannelAnimations.Tick、TaskNodeCrownChannelAnimation、CrownBoardController.AnimateBreathing。开始与结束只记录零跨度的状态事件，供快照呈现施工关系；不播放独立起手/收势、不延迟实际施工结算。

帝国长矛兵使用双待机、独立低迈步四帧、两种Primary姿态和轻重受击；Move按表现时间交替。攻击候选沿条件Task与事件内随机缓存运行，命中在首姿态零时刻。Hit的轻重候选服务普通反应与致死渐隐；文件名中的Light/Heavy保留候选稳定ID，攻击图不按伤害轻重固定选择。

CrownPresentation.PoseAttack提供普通攻击或显式攻击姿态的事实；位移与虚影本身由正式动画的PresentationTaskKey和PresentationTaskParameters声明。CrownAnimationChoices在当前事件作用域缓存同步Task输出，CrownPresentation.PoseDuration将配置延迟与持续时间纳入演出跨度，Board与UnitController只按动作/实际命中时钟采样。近战默认沿双方占地中心连线朝受击者移动，支持上下、左右及斜向，不受人物左右朝向影响，中心重合时位移为零；受击默认远离攻击者，均为视觉偏移、不回写棋盘格。条件、方向、起止距离、时长和结束保持均可在图及资产参数中修改。致死沿同一Hit重受击候选渐隐，虚影是否显示由正式受击图条件控制。

模型通过IdleGroup与可选MoveGroup关联待机及移动作者资产。可移动单位必须配置MoveGroup，MoveVisualId也必须配套移动组；不移动的模型可以留空。瞭望塔24个完成态和两个施工态均不配置移动组，没有移动动画资产；待机、射击、出场、离场及受击仍沿各自正式组。

模型布局位于CrownPresentationData.Units。CanTurn默认为true；false时，ResolveFacing始终返回SpriteFacesLeft所定义的原画初始方向，MirrorForFacing始终不镜像。生产Controller的Face、Pose、布局切换与配准均遵守该开关，单位帧窗口、目标虚影及出手偏移共用相同镜像判定。全部瞭望塔外观关闭转向，其余模型保留默认转向；这一开关控制模型表现，不改变攻击目标和命中规则。

IdleFrameInterval在CrownAnimationData配置每帧停留的最小/最大秒数，Controller在区间内独立抽取，相同端点采用固定停留；飞行与地面共用。行动打断后从第一帧重新计时，闲置停留由Controller的原表现时钟推进。Move按正式Sequence采样；并行移动沿CrownMoveFlight.Time，逐格日志沿已完成移动秒数与当前PresentationTime，由CrownAnimationRules.MovementFrameAt共用连续游标。跨格累计实际秒数，暂停/资源等待不推进；结束、死亡/中断及回收释放资源与相位，活动模型切换沿同一时钟继续，不重播已过的事件。

当前49组移动外观中，45组非飞行外观使用四张独立完整图片，四组飞行外观保持原上下翼图和配准。新增过步分担原帧停留时间，总循环时长与原声音事件时刻保持；声音帧游标相应移到接触姿态。轮式外观以轮面相位表达移动，车架和武器固定；威尔各级与车队仍沿原移动模型作用域选择和恢复。模型目录、四相边界与循环事件由CrownUnitModelAssets.VerifyAnimationPlayback验证，资源等待与释放沿生产Controller及原移动作用域核验。

动作与受击虚影由TaskOnceCrownAnimationEcho显式提交；FromScale到ToScale决定向外/向内/固定大小，FromAlpha到ToAlpha决定淡入淡出，Delay、Duration、Ease、AlphaEase分别控制延迟、时间、比例缓动和透明度缓动。Enabled=false或无表现图时不生成虚影，也没有控制器默认补充。副本由Prefab预建PoseEcho承接，与当前主体共享图片、材质、配准和镜像；结束、换事件、隐藏、换绑、回池时清理引用。姿态Task只提交Frame，原Echo开关已移除。

项目只读工具为 Crown/单位帧预览，搜索框固定宽度且初始为空，不预选单位；新开窗口使用较大的默认尺寸，重复打开保留当前尺寸。支持中文名/ID搜索、外观和动作筛选、镜像与配置定位；“全部帧”按动作与帧序展示模型的全部时序帧，包括复用同一图片的帧，并显示总帧数，切换动作重置滚动位置。输入搜索文本时保留上次结果，停止输入半秒后才重新筛选；中文输入法组词期间继续等待。单位列表文本、模型选项以及按模型划分的动作、帧卡片说明与布局保存在窗口缓存中，刷新配置时清空重建；输入重绘不重新扫描动画。帧网格按当前视口计算可见行，只绘制这些行，完整条目数仍决定滚动范围；仅可见卡片在重绘阶段按原资源流程加载图片并复用图片缓存。关闭窗口取消待处理搜索并解除 Editor update 回调。工具栏的“缩小／放大”沿 CrownMapZoom.Step 切换游戏内的离散倍率，显示当前倍率并在上下限禁用对应按钮，默认一倍；倍率变化保留当前预览滚动位置。预览不提供取景范围控件，卡片及画框尺寸固定；仅帧图像和配准位置随倍率变化，地图单位到预览 GUI 坐标的比例等于所选倍率。超出画框的帧内容及地面参照裁切在画框内，不覆盖文字、按钮或相邻卡片。网格列数仅随窗口可用宽度变化，倍率不改变滚动范围、不清空模型或图片缓存，仍只绘制可见行。待机卡片从候选资产IdleFrameInterval显示实际固定或随机停留区间，飞行单位不再单列时间语义，也不依赖临时配置作用域结束后的单位数据查询。候选通过FramesForModel按Kind匹配模型对应的Idle、Move、Hit或Action组；移动单独使用MoveVisualId，公共依赖中的逃马Idle不会被当作本单位待机。Edit Mode读取临时配置作用域并恢复原DataApi/本地化状态，Play Mode不加载或覆盖运行时数据。项目帧窗口对Idle组展示配置的停留语义；原生Controller审图继续使用 CrownAnimationReviewAssets.Capture。CrownAnimationPresentationVerification.Run通过正式Task、全部动作/受击资产及生产CrownUnitController验证参数、镜像、延迟、方向、长时长、关闭、比例/透明度与清理；只创建并销毁隔离Edit Mode场景，不进入游戏。

弓箭手和长弓卫队均使用双待机、Primary单候选、Melee双候选与轻重受击。弓箭手MeleeA为前侧自然持弓的斜切；长弓卫队近战空手收拳，背弓以贴背绑带固定；双待机和受击均闭握中央握把。两者远程姿态均抬弓满弦抛射，射击图不含剑风。Select逐候选运行ConditionTask，通过者参与均匀随机选择，同一事件缓存选择结果。致死一律进入重受击候选，不依赖伤害是否达到普通重受击阈值；ReactionSeconds覆盖完整反应片段，箭矢仍按正式投射物配置抵达。

调用方通过 ResourceApi 申请动画租约，ResourceManager 准备去重图片、累计时长、帧事件参数与声明依赖，业务从 Runtime 直接取帧；主要入口为 ResourceApi.FrameAnimation、FrameAnimationAsset 和 FrameAnimationEventInvoker。

动画缓存与原 LoadSprite 共享资源记录。内存按唯一纹理与保守元数据计量，超限淘汰空闲 LRU；活动、可见帧和外部共享引用继续保留，属于软预算。原 LoadSprite 无释放契约，其共享对象按外部钉住；音频和 Task 原有常驻缓存不属于视觉预算。仅清空字典不代表卸载纹理。

纹理首次登记取 Profiler 测量与格式/mip/可读副本保守估值的较大值，避免 Editor 后续物化副本导致低估。卸载按配置批量推进；Editor 的 AssetDatabase 仍保留已请求卸载的导入对象时计入 PendingRelease，重新使用同一对象则移回常驻账目。目录解码的 Sprite/Texture 最后引用释放后由框架销毁。完整聚落静态模型显式沿原 LoadSprite 读取，即使同图也用于动画轨道，仍保留其外部持有。

Resources 使用原索引和字典；Mod 使用带格式标识及版本的通用序列 JSON，资源来源优先级不变。源变更后新请求使用新版本，旧租约继续持有其已复制序列。

Editor 保存动画时仍通过 BbxScriptableObject.ExportAssetPath 登记数据组；路径已仅登记在正确组时直接返回，不重复保存或导入 ScriptableObjectAssets 总表。首次登记、切换数据组或清理跨组重复登记仍沿原 SetAsset 和保存流程处理。BbxScriptableObject.RemoveAssetPaths提供Editor期注销已删除配置路径的公共入口；ScriptableObjectDeletionCallback仅在Unity实际删除完成后调用它，保留其他分组与路径，无现有注册表时不创建新资产。

Editor 的 BbxCommon/Frame Animation 窗口使用英文界面，按字符串筛选元数据、准备选中动画、播放或逐帧定位、显示事件和缓存统计，默认不执行事件。普通帧预览在加载后按整段动画所有完整图片的尺寸、Scale、Offset及GroundMotion计算共同取景范围，默认居中自适应当前视口，保留边缘余量；播放期间不逐帧重新缩放。窗口尺寸变化时重新适配同一范围，切换动画恢复默认缩放和位移；仍可手动Zoom及拖动，Show Origin标记实际动画原点，不设额外自适应按钮。预览只改变显示变换，不修改作者参数、图片或资源租约生命周期。FrameAnimationVerification.VerifyPreviewLayout覆盖整段边界、窄高/宽矮视口、原点、人工缩放和平移；可传入真实Runtime验证。

聚落特殊轨道继续通过IFrameAnimationPreviewExtension复用正式村庄材质并在隔离预览场景渲染，扩展自带提示同样使用英文；底层窗口不识别项目单位或聚落类型。作者资产的通用序列可经 Assets/BbxCommon/Export Frame Animation JSON 导出。

## 3. 所属GameStage

资源框架由 Game Engine 初始化；Crown 数据属于 CrownBaseStage，战场与地图编辑器的准备项按实际内容申请动画。Editor 预览独立于 Play Mode，不新增游戏 Stage。




