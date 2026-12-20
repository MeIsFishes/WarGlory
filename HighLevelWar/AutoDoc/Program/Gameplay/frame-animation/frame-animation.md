# 逐帧动画资源与事件

同一来源代次的在途精灵加载由资源层使用多等待者完成源共享。多个动画同时等待同一未完成精灵时，各自取得引用；加载只执行一次，失败与取消向等待者传播，临时持有在等待者建立引用后归还。公开ResourceApi、动画序列格式与业务表现时钟不变。

## 1. 核心数据来源

### 1.1 Component

CrownBattleComponent 的 Animations 维护当前表现事件候选与准备租约，CrownMoveFlight 持有自身移动动画资源。UI 控件与原生 SpriteRenderer 的 FrameAnimationViewResources 持有实际显示帧，避免暂停、末帧或遮挡副本被空闲缓存淘汰。

`CrownAnimationRules.Select` 按 DataApi 枚举顺序建立动作组索引。解析模型后，在组内依次匹配当前外观和通配外观，执行各候选的条件 Task，并对通过的候选等概率抽取。动画注册或替换、卸载及编辑器修改后，下一次选择读取更新后的目录。

ChannelAnimations按单位身份持有本次持续施法的Task作用域、专用Context及资源准备租约。CrownChannelState保存SkillId与施工关系；表现快照复制这些状态，切换快照时先重绑Context再回收旧快照单位，不复制Task或另起时钟。

### 1.2 Csv和ScriptableObject配置项

新增正式动画除保存作者资产外，还必须经BbxScriptableObject.ExportAssetPath登记到ScriptableObjectAssets中对应数据组。强力攻击的共用起手光线与目标冲击光线均属于 Crown 组；正常Stage只按登记表加载，不能以Editor扫描目录后手动Load作为启动可用证据。CrownRulesVerification.RunRegisteredStartup按正式登记路径验证模型并执行自定义光标初始化，RunPowerStrike默认使用同一登记来源；离线美术预览仍可显式扫描作者资产。

艾略特强力攻击与北境强力一击共用 CrownSkillPreparedAttack。前段通过 TaskOnceCrownSkillAnimation 提交施法者叠层，金光首帧由 CrownAnimationSound 播放低沉起手音。后段由原攻击节点提交命中事件。CrownAttackProfile 以 `@melee` 从单位攻击列表中选出第一项普通近战攻击，其伤害及动画组分别供结算和出手使用。CrownPresentation 按共用起手动画的完整时长推进，随后沿近战接触时钟同步播放攻击帧和目标 Impact。特效由既有 FrameAnimation 资源租约及 UnitController.AnimationEffect 管理。

单位模型表`CrownUnitModelCsvData.DeathSoundKeys`保存死亡表现的音频资源键，分号分隔表示同次死亡按列出顺序提交多条声音，空值表示不附加死亡叫声；缺少该可选列的旧表也保持静音。目录验证通过ResourceApi核对资源存在，声音不写入共享重受击动画资产。当前人类、马、龙、双足飞龙、哥布林、食人魔分别使用`Crown_Death_Human`、`Crown_HorseWhinny`、`Crown_Death_Dragon`、`Crown_Death_Wyvern`、`Crown_Death_Goblin`、`Crown_Death_Ogre`。马骑兵与天马取马声，双足飞龙骑兵取飞龙声，野猪骑兵取骑手种族声，熊骑兵取人声；猎鹰、蝙蝠、半猛犸、北极熊、野猪分别使用Falcon、Bat、Mammoth、Bear、Boar后缀的Crown_Death资源键；投石车与弩车共用Crown_Death_WoodMachine，哥布林臼炮使用Crown_Death_Mortar。死亡运行音频位于`Assets/Resources/Sound/UnitDeath/`，马声复用既有资源，原始文件与授权归档于`ArtSources/Audio/UnitDeath/`。

本批建筑器械与兽类选择记录见`ArtSources/Audio/UnitDeath/SOURCES.md`。猎鹰、蝙蝠、半猛犸、熊和猪的音频仅保留一次完整发声，器械与建筑保留完整一次解体尾声；原始候选与裁剪区间留在Assets外，运行WAV采用单声道PCM预加载。当前所有单位模型均配置一个死亡资源键，字段仍允许为空以供后续模型显式静音。

单位染色由 `CrownPlayerColors.ConfigureSource` 选择来源色板与可选排除区域。`CrownPresentationData.DyeExclusions` 按精灵键保存最多四个归一化矩形。格里兹克五级的二十张移动图沿用待机的红布色板，每张按实际眼位保护红色眼睛。移动帧键包括 `Grizzik_L` 和 `Crown_Goblin_Grizzik_L` 两类前缀。`CrownUnitModelAssets.VerifyAnimationPlayback` 逐模型核对移动各帧与待机首帧的源色板。

`CrownFrontEndComponent` 按[单位染色](../unit-dye/unit-dye.md)的材质参数复用缓存，有保护区域的精灵再按资源名区分。复用时清零无用区域，回收沿原对象池销毁缓存材质，编辑模式使用 DestroyImmediate，运行模式使用 Destroy。地图预览、编辑器虚影、临时建筑材质及正式动画预览共用该入口。

单位特效挂点由动画资产标定。主体叠层与投射物优先取所选帧的 `ActionSettings.FrameEffectOrigins`，缺省用相对单位绘制原点的 `LaunchOffset`。独立牵引点启用 `OverrideTetherOrigin` 时取 `TetherOriginOffset`。Task 的 `EffectOffsetX` 和 `EffectOffsetY` 是地图像素微调，向右和向上为正，缺省为 0。动画的 `PresentationTaskParameters` 提供默认值，攻击行的 `AttackEffectBlackboard` 逐轴覆盖，例为 `EffectOffsetX,float,4;EffectOffsetY,float,-2`。挂点与微调相加后，可转向模型绕 `FacingCenterX` 镜像一次。互动方使用自己的原点或脚底。显式世界起点和连锁续段跳过单位挂点。

格奥里的引燃和索菲亚的寒冰护体通过 `SpellFramePoint` 读取 `SpellFocusPoint`，以当前帧中心为原点，横纵分量分别按帧宽高换算，向右、向上为正。帧的 `Head` 以前两项记录从图片左下角起算的归一化头部中心，第三项为相对图宽的半径。眩晕和甘露按姿势及朝向使用该位置，半径为零时沿用各自的默认定位。

动作配置的 ActionSettings.ConcurrentPoseSeconds 可让施法者和杖尖叠加动画使用独立的表现时长。事件切换后，由原表现轨道保留动作和叠加动画的资源租约，结束或跳过时释放。杖尖位置按各级动画资产的挂点设置，Impact 帧的 SourceUv 选择图集内的子帧。CrownAnimationData.ActionSettings.FrameEffectOrigins 可按候选帧存储相对单位绘制锚点的坐标，填写时覆盖完整序列。攻击叠层使用所选姿态的挂点，随模型镜像和纯表现位移。穆萨杖击通过攻击表的 CrownAnimationOverlayPresentation 选择 Musa_StaffTrail。各近战姿态的 OverlayShaderConfig 指定覆盖尺寸及 `_Sweep`，CrownUnitController 通过材质属性块传入进度和可见度，分别绘制前推直线和下挥弧线。

碾压冲锋的移动事件通过模型 `CrushingCharge` 动作组读取各自四帧 `SkillAction` 资产。移动段按恒加速至上限的累计路程安排时长，棋盘沿同一曲线采样位置；跑步时钟跨格连续，在碰撞期间冻结。移动中的脚底特效使用动作资产的程序化材质。棋盘按当前姿态的脚底、身宽及朝向确定后足发尘点，按地图行进方向和跑步时钟展开尘迹。扬尘透明度由移动阶段控制，独立于受击闪光强度。碰撞批次在起点一次更新双方伤害，存活的冲锋者只显示伤害反馈，保留奔跑姿态和位置。冲锋者阵亡则由致死受击占用剩余表现时间。普通攻击与反击沿现有各自动作时钟播放。

正式动画ActionSettings.ContactSeconds声明从动作开始至接触或投射物发射的表现时间，省略或零保持立即命中；负数与非有限值无效。CrownAnimationData创建动作时复制该字段，CrownPresentation.ImpactAt和ScatterImpactAt沿原接触/飞行时钟使用它，伤害数字与受击共用同一命中边界；不延迟或重复权威伤害结算。帧间隔、主体HoldSeconds与尾段FadeOutSeconds仍分别由正式资产配置，修改特效帧速不自动改变主体保持时间。

`CrownAttackTimeline` 提供连击起点、出手、弹道弧长和抵达、受击反馈及溅射延迟的共用计算。游戏在原投射物和表现事件中调用该计算，网页工作台从同一源码生成离线模块。两个入口都从正式动画与投射物配置读取演出参数，工作台按当前预览的阵位和掷值生成时间点，供画布、标记和音效使用。

哥布林臼炮的PrimaryAttack声音事件读取共享枪炮库`CannonFire`；该单位轻、重受击声音事件从原发射用的`impactWood_heavy_000`至`impactWood_heavy_004`随机选取。配置直接保存在对应CrownAnimationData.Sequence.Events，经既有CrownAnimationSound图和IFrameAnimationAudioOutput提交；不修改通用受击素材、不增加硬编码单位分支，候选声音沿原事件依赖准备和音频作用域管理。

混沌球音频单独归档于`Assets/Resources/Sound/RubberduckWaterSlime/ChaosOrb/`，待爆与注入资源键为`Crown_ChaosOrb_ExistLoop`和`Crown_ChaosOrb_Inject`，棋盘爆裂和首滴触地分别使用`Crown_ChaosOrb_BurstWet`和`Crown_ChaosOrb_Land`；完整源文件、许可证、制作参数与逐采样音量核验位于`ArtSources/Audio/ChaosOrb/`。音量调整已经写入WAV，播放时不重复叠乘素材增益。五级 Loop 资产的 CompanionTaskKey 与 InteractionTaskKey 分别选择存在和注入音效图，五级 Burst 资产的 CompanionTaskKey 选择独立爆炸音效图；爆裂仍由独立陪伴作用域执行音效 Task，棋盘的音效输出将原爆炸键绑定到新版水花混音。首滴触地由同一作用域去重播放，使用战场音效音量设置。

攻击配置的 VisualCue 选择弹道和命中表现。ReleaseSound、BounceSound、ContactSound 与 BounceContactSound 分别登记发射、二次发射、首次命中和弹射命中的声音键及音量。延迟区域按技能效果黑板 AreaBurstStyle 选择爆裂表现。混沌之球的区域 Task 提供等级和音效配置，棋盘使用 Crown/ChaosOrb VFX 着色器表现原地压缩、回弹和独立液舌。CrownDelayedAreaRules.Cells 提供按棋盘边界裁剪的有效格，CrownBoardController 以同一爆裂时钟采样贝塞尔飞行，每格生成一个格心晕圈。CrownDelayedAreaPresentation 保留镜头前置和整个结果批次，爆裂本段为 3.5 秒。首滴触地时统一应用已提交的伤害与治疗反馈，范围、足印、实际结算和事件顺序沿用原规则。通用CrownSpriteSheetAssets.Extract支持可选alphaFloor去除拆帧时的低Alpha底色残留，默认不处理；完整生成图集留在ArtSources，拆出的完整帧沿ImportSprite及RecordFullResolutionImports登记，参数仍只由正式动画资产维护。

CrownAnimationCompanion 由棋盘按区域稳定身份与球体/爆炸类型持有，通过项目对象池复用。创建时执行一次伴随音效图，句柄存活到该表现实例销毁；注入用表现代次和事件索引去重。升级及视图列表换位不重启循环声，爆炸先回收原球作用域再创建自己的作用域；不可见、表现结束、战斗切换及棋盘隐藏/关闭/销毁均停止对应句柄。注入只有一条从接收球体上方下降的独立流光，每次注入仅发声一次。

Loop资产的InteractionAnimationKey引用独立注入动画，InteractionTaskKey仍提供同次注入的声音图。CrownDelayedAreaRules.Commit先记录技能动画及其BattleFrame，再创建区域或增加注入等级并记录区域事件；施法快照保留旧等级，创建时尚无球，区域事件捕获改变后的等级。相邻同施法者的技能动画与区域注入通过CrownDelayedAreaPresentation.ConcurrentInjection配对，施法事件的PresentationTime同时驱动祭司、细线和去重音效；其跨度覆盖人物表现及完整注入尾部，后继区域事件保留日志和快照但时长为零，不再等待或重播注入。CrownDelayedAreaPresentation.Injection解析已捕获能量等级的交互动画；CrownPresentation.Duration采用该动画的完整跨度，CrownAnimationChoices.PrepareCurrent同时准备当前及前一等级球体、专用细线序列及其声音依赖。棋盘等待资源就绪后才启动去重音效，细线插入和球面融合沿同一 PresentationTime 采样。棋盘用一个着色表面持有两级纹理的动画租约，注入进度 25% 接触，85% 完成。局部凹陷、两圈紫色尾迹和尺寸增长均由接触后进度驱动。显示等级不改写事件快照或规则状态。注入与存在循环声均按音效Task声明的原始Pitch播放。暂停保持当前视觉采样，结束/跳过隐藏流光并释放显示资源。祭司放大虚影仍由施法正式动画的PresentationTaskParameters声明，沿原CrownAnimationActionPresentation输出，不新增技能专用虚影时钟。

非背景音乐的通用声音资源与播放参数保存在 CrownAnimationSound 及 CrownSound 系列图中，CrownPresentationData.BattleSounds 配置战斗事件到声音图的映射，CaptureFlagLandSoundTask 配置旗帜落地声。代码保留可见性、动画事件优先与语义触发时机，不再用素材键分支选择声音；普通提示按语义 cue 选择 CrownSound 图。BGM 保持 CrownAudioSystem 原入口。

投射物表通过CsvDataBase加入Crown数据组并在DataApi登记。Id用于动作引用；SpriteKey、AnimationId指向图片和可选投射动画；Speed、Size、ArcHeight、Gravity、FlightTimeScaleMin/Max定义速度或重力弹道；Beam、BeamHoldSeconds、ReturnProjectile、SpinSpeed定义特殊表现；StrongProjectileId可引用另一个不再带Strong的表行，空值沿用自身，拒绝自引用、链与环。目录验证核对资源、动画与动作约束，非法值或缺ID明确失败。

投射物行的 `MaterialPath` 可引用独立材质。火球、单体电束和落雷沿投射物自身的播放时钟更新材质参数。`DescentSeconds` 和 `HoldSeconds` 控制扫掠前的下落与驻留，`GroundOffset` 对齐地面落点，`AfterglowSeconds` 控制接触后的留存。颜色、宽度和闪烁等造型参数保存在相应材质中。

持续连线和树林传播的材质从 `CrownPresentationData` 按技能 ID 选择。`ChannelLinks` 设置默认两端偏移与连线宽度。有持续动作时，ChannelAnimations 帧游标选择施法端挂点并叠加通用偏移，`PropagatingCells` 设置地格尺寸、层间间隔和消退时间。传播事件保留每个格子的深度及可见性，覆盖没有单位的树林格。燃烧术把同一传播深度的伤害放在同一法术节拍，地格火焰、生命变化和受击表现按同一播放时钟触发。

Stage先加载动画SO，再加载CSV。动画加载只检查自身结构；投射物数值与跨表引用在数据组完成后的既有目录验证中检查。FrameAnimationAsset.AdditionalDependencies默认空，业务资产从投射物表枚举普通/强分支图片和动画帧；资源框架合入本次准备序列并沿原租约管理，CSV改动不要求回写动作依赖。

FrameAnimationAsset 定义通用 Sequence，保存完整帧图片 Key、时长、配准、UV、可选头部圆、事件参数、随机池和显式依赖。CrownAnimationData 派生该类型，保留外观路由、条件、动作参数及根级 SettlementBody 扩展；通用配置只维护一份。单位帧的 Head 以左下为原点保存圆心的帧内比例，半径以帧宽归一化。准备序列与 JSON 导出共用此字段，旧帧缺省为零。

单位普通攻击在同一正式资产的Sequence.Frames中配置候选列表，规格见[单位 skill](../../../../.codex/project-files/skills/edit-unit/SKILL.md)。同一动作组的兼容旧候选已合并，保留主资产的稳定ID；旧附加资产移至Assets/Editor/ArchivedAnimationCandidates，保留GUID且不参与Resources加载。候选图片SpriteKey及PNG文件名按列表顺序使用01、02等连续数字后缀，当前109个列表共179张图片；列表资产稳定ID保留历史名称。普通攻击逐击选帧，持帧时间来自攻击间隔及Task末击保持字段，邻击在多候选时排除上次结果；近战接触和投射物释放从零时刻开始，投射物受击从实际抵达时刻开始，声音使用该事件的独立游标。

Hit组分别保存轻、重受击姿态，覆盖已配置受击动画的英雄、兵种与科技外观。受击开始时点沿实际命中计算。同一目标只绘制已命中事件里实际命中时刻最新的一条，命中时刻相同按日志末条优先；同目标连击使用首末实际命中跨度延长固定距离的后退曲线，位移沿首击时钟连续采样，帧、虚影与声音沿本击局部时钟；位移、虚影及反应跨度来自正式表现Task，结束后沿原反应绘制逻辑回到待机。

Action的帧列表表示可选的完整单姿态，每次命中播放本次选中的一张，多击沿已提交事件逐次切换；连击受击前轻后重，早死使用重受击；Hit仍为单帧，Move由正式Sequence配置不同图片，独立Impact效果分别维护帧数。角色单姿态不限制特效序列长度。模型配置DeathGroup时，致死命中优先选择Kind=Death的专用序列，释放原显示帧并由同一生产Controller按FrameAt播放全部帧，不叠加原本体或通用渐隐；连击致死从致死命中重新保留完整序列时长。未配置DeathGroup时沿Hit重受击渐隐回退。

投射物静态参数唯一来源为CrownProjectileCsvData.csv，动作保存 ActionSettings.ProjectileId 和模型挂点；攻击、技能和各等级外观共用表行，位置配准仍归动作。普通/强分支由CrownProjectileStyle图根据已结算掷值选择Normal或StrongProjectileId；实际选中行完整决定图片、动画、弹道、光束、回旋与旋转，原飞行池和表现时钟保持。具体图见[投射物Task图集](../../../Task/TaskGraph/CrownProjectilePresentation.md)。

火枪军士常态远程普攻沿用手枪骑兵的 CrownAnimationOverlayPresentation 与枪口烟雾材质。动作的 ProjectileId 留空，FrameEffectOrigins 标出枪口，首帧提交枪声并立即命中。

Fan 模式复用光束表现与当前轨道空闲的散射槽。霰弹射击的各方向均由 CrownProjectileStyle 使用动作挂点和通用偏移确定枪口位置，随模型朝向镜像。CrownProjectileFlight.Spread 以事件信息为随机种子，先确定烟线总数，再按裁切后矩形的完整宽高为每条烟线独立取样。以格中心换算边界，横纵坐标连续分布，允许落点聚集和局部留空。整排越界时，烟线止于主目标靠近地图边缘的一格。主轨与各烟线的飞行时间均为零，发射时刻即命中时刻。CrownBoardController 只绘制各条烟线，按烟线起点与落点间距设置 _BeamSpan。Crown_SummonEntranceSmoke 在该参数为正时沿烟线长度从灰白渐变为金黄和橙红，烟雾消散时降低暖色强度。默认值保留召唤烟雾。霰弹射击通过主攻击行的 ReactionAudioKey 绑定 Shotgun，沿用战斗表现层的命中音效去重。后排扩散与各条烟线均不触发枪声。

帝国法师、共享牧师、摩根火球和哥布林萨满治疗波的投射物从投射物表读取 Shader 材质、属性及各阶段参数。法师和牧师的轻重命中动画通过 `ImpactShaderTask` 绘制独立命中层。`ImpactAtTargetCenter` 让弹道终点对齐目标命中时的模型中心。攻击表可为受击 Shader 提交单独配置，法师用 `ReactionAudioTask` 提交火焰轻击音效，圣光弹和治疗波用 `ReactionAudioKey` 在各跳生效时播放独立音效。共享牧师的治疗动画首帧提交 `Crown_Priest_Heal_HarpUp`。

单位受击与持续状态通过 `CrownUnitController.ShowElementalHit` 读取当前帧适配后的绘制尺寸，`_ReactionLayout` 的前两项记录特效画布相对本体的扩展比例，后两项记录包含姿态缩放的本体宽高。受击期间 `ApplyRegistration` 保留特效层尺寸，退出后普通闪光恢复使用当前帧画布。Shader 按帧坐标采样轮廓与发射点，再把粒子相对发射点的偏移换算到等比例的棋盘坐标。区域表现通过 `CrownAreaEffectController.Surface` 的 `_SpellScale` 前两项传递源尺寸，后两项传递绘制平面宽高。

`CrownBoardController.DrawEventTarget` 对无专属命中组或使用 `Shared_Effects_HealingImpact` 的治疗、区域治疗统一提交 `HealingLight`。保留动画事件与声音，跳过原命中帧绘制。没有单独配置时采用反馈时长和模型受疗透明度。共享材质的 `_HealingWave` 默认为零，`HealingLeaves` 在当前姿态上复用轻火焰亮度场，独立绘制上浮叶片。哥布林萨满的治疗波由攻击配置显式开启专属分支。

穆萨施法由战斗事件的 `HitPresentation` 区分。甘露赐福只在 `AimCell` 绘制一株嫩芽。`Blessing.Sprout` 固定茎基与叶心位置，按施法进度驱动双叶展开和分层雾气。着色器用距离渐变柔化叶缘，在植株局部坐标中模拟空气折射，茎下端随雾气渐隐。十字治疗范围仍由技能规则确定。`RenderEventSurfaces` 按同一表现时钟为本批各受疗者绘制甘露，水珠和涟漪分别对齐各自头部与脚底。落地时统一更新生命条，每名受疗者独立显示治疗量，接触音只播放一次。预知使用目标当前帧的轮廓与脚底锚点。`CrownBoardController.RenderBlessings` 复用区域表现控制器与 `Crown_MusaBlessingSurface`，通过 `_Effect` 传入图形、进度、变体和强度。砂砾连跳按 `ScatterProjectiles` 和 `ScatterImpactAt` 分别采样。声音由当前表现游标的 `SpellReleaseCues` 记录已播节点。

正教牧师使用共享圣光的弧形弹体、中心命中层和圣轻受击 Task。祷告用 `ChannelStartAudioKey` 和 `ChannelStartAudioVolume` 配置衣袖声，在开始持续施法的零时长事件完成时播放。祷告实际治疗时走帝国牧师的治疗 Shader，治疗事件用 `ReactionAudioKey` 和 `ReactionAudioVolume` 播放竖琴。

各层的 Shader Task 通过 `TaskOnceCrownShader.Config` 接收 JSON 字符串，沿原有投射或命中时钟提交材质及属性块参数。调参和引用位置见[战斗 Shader 表现](../../../Task/TaskGraph/CrownShaderPresentation.md)。

单位、攻击和模型标识使用英文阵营名与完整单位名；模型追加Level、Caravan、UpgradeCombination等完整变体名，跨阵营共用单位以Shared开头。单位动画业务Id与资产文件名一致，例如`Empire_Archer_PrimaryAttack_Light`；实际GroupId同样带完整模型前缀。模型的IdleGroup、MoveGroup、可选HitGroup和DeathGroup与ActionGroups右值指向这些实际组，左值保留通用行为请求名，攻击及技能沿原请求映射选择。共享命中特效使用Shared_Effects前缀。图片SpriteKey、本地化Key及Task key属于各自独立资源契约，不从新单位ID推导。

持续施法技能成对配置CrownSkillCsvData.ChannelTask与ChannelAnimationGroup，施工技能必填。后者经当前模型ActionGroups映射到SkillAction双姿态；威尔各级ConstructionPoses仅保存举锤、落锤，两帧无事件、无表现Task和投射物。实际轮换时间来自持续Task节点FrameInterval，Sequence作者时长仅供通用预览，不再消费旧的持续、起手或收势动画组。

FrameAnimationCacheSettings 提供视觉缓存预算、水位与准备批量。CrownUnitModelCsvData 和 CrownAttackCsvData 继续路由动画组。资源 Key 是不带扩展名的文件名，区别于业务 Id。CrownAnimationData 在公开 Load 生命周期中将业务 Id 与 ResourceKey 同时注册到 DataApi，两者指向同一个对象，枚举不重复；Unload 仅在引用仍指向自身时释放两个索引。大本营 UpgradeAnimationKeys 使用 ResourceKey，原有按业务 Id 查找的调用继续有效。

动画完整帧原图位于 `ArtSources/Animations/Originals/`，历史制作描述保存在 `ArtSources/Animations/FrameBakeSources/`，不参与当前配置和加载；`Assets/Resources/Crown/` 中的动画图片是保持原键与配准的运行派生图。`CrownAnimationResolutionAssets` 由布局的 MapSize、帧 Scale 与 CrownMapZoom.Maximum 计算地图像素需求，manifest的MaximumZoom记录实际地图最高缩放需求。共用图片取最大需求，未独立量测的非单位图集保留原精度。预览生成读取原图，不从运行图累积降采样。完整UV的同一Move序列还统一每显示单位的纹理采样精度：某帧因独立消费者保留较高原图精度时，其余帧提高需求以避免清晰度交替，输出仍以各自原图为上限，不插值扩大。默认导出只调整离线图片精度。个别完整帧可通过 `CrownAnimationResolutionAssets.SetCanvasTransform` 指定画布中心缩放与归一化平移，导出采样把变换写入运行纹理并保留透明画布。设置按 Sprite GUID 保存在动画 manifest，重新规划后继续应用。源 PNG、Sequence 与资源租约沿原入口。

`CrownAnimationResolutionAssets.Plan(visuals)`支持按已登记外观限定重算范围，范围外的原图和输出记录原样保留。范围内无精度保留原因、且未被其他外观动画或显式图片依赖引用的图片，按当前正式帧重算需求，使配准尺度修正后能去掉历史过高需求；跨外观共享或有保留原因的图片继续保留既有最大需求。不传外观集合时沿用全量规划。`Start(background, spriteKeys)`可限定本次生成的已规划图片键，继续沿原Continue、导入验证与Finish流程执行；未指定图片集合时沿用全量生成。原图hash、运行图并发修改检测和GUID检查在两种范围下相同，范围筛选不构成新的参数配置源。运行PNG尺寸变化后先完成Editor重新导入，再核对纹理尺寸和Sprite，不能只验证磁盘PNG。

仅迁移已登记图片名称时，CrownAnimationResolutionAssets.RenameSprites预检源图和运行图hash、GUID及目标冲突，通过AssetDatabase.MoveAsset迁移运行PNG并同步移动外部完整源图，由原精度工具保存manifest。目标GUID占用检查使用OnlyExistingAssets，避免Unity保留已删除路径的GUID缓存时误拒绝合法重编号；实际存在的目标仍拒绝覆盖。该入口保留像素、尺寸、导出hash和GUID，不重新采样；引用由Editor序列化更新，随后VerifyImports与Finish验证导入并重建既有资源索引。已退役图片先通过AssetDatabase删除运行资产并删除外部源图，再用ForgetRemovedSprites移除导出记录。它仅用于空闲Edit Mode，不改变运行时动画或ResourceApi契约。

离线完整帧制作可用CrownSpriteRepairAssets.ComposeLayers把已有画稿、刚体渲染层及同帧前景合成到指定画布。图层输入为源图片、像素空间的枢轴/位置、统一缩放、旋转、水平镜像和可选裁取多边形，采用预乘透明度采样及source-over合成；输出限定ArtSources下的PNG。该工具只处理图片，不写动画资产、布局、事件或资源索引，正式接入仍走原图登记和通用精度导出流程。

同一通用像素工具的Outline可在独立素材后方添加黑色外轮廓，保持原画布和完全不透明像素不变；描边素材仍作为普通图层参与ComposeLayers，角色手指前景继续遮挡武器。它不添加运行时材质或描边组件，也不修改动画参数。

动作主体比例校正也沿该通用图片入口处理完整源图，然后由ImportSprite捕获原图、重新导出并导入运行PNG。主体比例依据同外观待机的身体地标量测，不用整图alpha包围框归一化。扩展透明画布时，正式帧Scale与Offset只补偿画布长边和中心变化，维持原图像素到地图单位的映射；不改变GroundMotion、UV、时长、事件、条件或表现Task。该处理不新增运行时缩放分支，也不把审图记录作为动画配置来源。

CrownPresentationData 的模型布局统一维护 MapSize、MapOffset 与 FacingCenterX，CrownUnitController.Pose 将其与原帧 Scale、Offset 共同应用；整套动作的尺度校正直接维护布局，原序列与事件保持独立。模型落脚基线按实际逻辑占地底边登记，属性条由 CrownUnitController 统一按占地宽高适配，具体契约见[战场单位操作](../../UI/crown-board/crown-board.md)。CrownUnitPreviewAssets.Build 支持按单个模型或模型集合筛选预览，共用既有原图读取与资源索引更新流程；导出在独立PreviewScene中创建相机、灯光和画布，完成后关闭该预览场景，不要求用户先保存未命名场景。CrownAnimationReviewAssets.Start 可指定统一取景范围，扩大取景时按 pixelsPerUnit 同步增加渲染像素，保持真实模型尺度与原帧配准。

217 条可移动模型路由共用 208 个 Move 组。195 组使用四张不同姿态，每帧 0.3 秒；13 组飞行外观按顺序复用各自两张普通待机姿态，每帧 0.6 秒。两种移动循环均为 1.2 秒。移动与待机保留各自的动画组和事件配置。移动姿态与脚步事件共用正式 Sequence，帧数、各帧时长及默认时长由资产配置。作者资产和准备后的序列均拒绝单帧、重复图片和非法时长，模型移动组必须引用Move类型。统一按既有移动表现秒数采样，使用同一绝对帧游标驱动循环事件；原程序摇晃、距离模式及布局循环距离参数已删除。投射物动作可独立配置锁链根部和出手点。战锚手在原出手点放出巨锚，锁链根部以当前面向配准至握链手。

CrownAnimationReviewAssets.Capture 在一次受控调用中完成有界的原生帧采样，适用于跨Editor update的预览被脚本域重载中断的情况。它与Start共用同一个Session、Sequence.FrameAt、CrownUnitController.Pose、固定相机和PNG/事件日志输出；时间步小于当前动作的最短帧时长，逐帧覆盖校验保持不变，不执行声音或事件Task。开始时将回执标为running，失败标为failed，成功释放资源并恢复原场景后才写入complete；读取时核对状态，避免复用目录时误认旧回执。异常和采样预算耗尽也沿同一Dispose释放临时场景、纹理和数据作用域。此入口只生成AutoDoc中的预览证据，不修改单位作者参数或运行时播放时钟。

普通技能以脱手或生效单姿态在零时刻更新已提交的可见快照；显式姿态步骤使用事件记录的命中时间。BattleFrame保存long MovementSpent，应用快照时恢复，回池时清零；权威技能结算和原表现时钟不变。

CrownBoardController 的自目标技能动画由Actor绘制一次，随后不执行同体空目标反馈，避免CrownUnitController.Animate将已绘制动作重置为待机。普通攻击与自疗沿DrawEventTarget的ApplyActionPose与AnimationEffect；异体目标与召唤使用原分支。独立主体叠层沿DrawActorOverlay采样；治疗只在目标Impact层绘制一次。animatedActor参与原Breathe抑制及结束清理。

无方向叠层取动画挂点和通用偏移，以角色的绘制锚点为基准，由PlaceAnimationEffect按当前朝向镜像，无需捕获目标方向。约翰洗礼以本级举锤帧的锤面位置配置偏移，沿主表现时钟播放缩小后的共用圣光序列。洗礼载荷通过 `ImpactAnimationGroupId` 选择 `John_BaptismTargetLight`，五级模型共用八帧、1.2 秒的目标光柱。首帧通过 `CrownAnimationSound` 播放 1.2 秒合唱，脚底的横向薄光绘制在帧资源内。溅射的受击选项由洗礼 Task 写入战斗事件，治疗事件承载本次溅射批次。CrownPresentation 在治疗接触时同时应用已结算的治疗与溅射，CrownBoardController 保留主施法和目标光柱并同步绘制各敌军受击。正式洗礼配置保持原位置与朝向，将受击音频发往静音输出，独立死亡音效沿原通路播放。Impact 可选用 CrownAnimationImpactFootprint。同步图以目标为 Actor，读取占地短边并由 Board 的现有表现缓存保留。贴脚 Impact 可用 `EffectFootprintGrowth` 配置尺寸增量，洗礼设为 0.6，因此 2×2 使用 1×1 的 1.6 倍尺寸。Controller 用精灵物理轮廓的最低点确定脚下落点并缓存当前精灵的测量值。轮廓缺失时使用占地下缘基线，尺寸变化围绕落点，未选择该图的 Impact 沿原位置和尺寸。

CrownUnitPoses.HealingEffectOpacity为治疗叠层透明度，SetPoseLayout读取并校验，与Flash及显式效果透明度共同作用于AnimationEffect。效果按正式Sequence采样图片、Scale与Offset；AnimationEffect在绑定帧并写入本次布局后调用CrownSpriteVisual.Refresh，同步原生SpriteRenderer几何，首次绑定及复用同帧改变模型布局均立即生效，不依赖后续重绑；EffectScaleWithModel决定EffectSize是否随模型画布尺寸缩放，GroundAnchor决定落地基准，结束清除图片租约。当前治疗粒子保持整场Offset固定，流动来自各张图中不同年龄粒子的绘制，不以整图平移替代。

独立主体特效由PresentationTaskKey及类型化参数解析为CrownAnimationPresentationStyle.Overlay；TaskOnceCrownAnimationOverlay只提交正式Impact资产、Delay、PlaybackRate与Opacity，拒绝自引用及递归表现图。资源由CrownAnimationRules.PrepareCurrent在原事件作用域准备，跨度计入原表现时长，Board按同一时钟采样既有Effect层，暂停不另起时钟。治疗反应跨度覆盖实际效果序列，防止尾部帧被固定反馈时长截断。

招募部署提交带新单位快照的叠层事件，复用授勋的金白光柱和动作如潮首帧施法音。新单位在自身的事件开始时进入可见快照，并按观察者可见性播放。叠层经 CrownAnimationImpactFootprint 以占地短边确定最终等比倍率，位置锚定脚底。CrownAnimationEvents.Trigger 按叠层事件的招募快照识别英雄，在帧音效任务执行前将本次音量乘以 1.10，上限为 1。关键入口为 CrownPresentation.RecordRecruitment、CrownAnimationRules.Style 和 CrownBoardController.DrawActorOverlay。

CrownAnimationReviewAssets.Capture可用candidateSources按已选正式帧键替换离线PNG像素，在相同生产Controller、正式布局/帧参数和固定镜头下检查候选；源图须位于ArtSources，日志保存来源、尺寸及SHA256。候选Sprite/Texture只存在于预览会话并在结束或异常时释放，不导入图片、不修改正式资产或资源索引；未提供替换时继续采样运行Sprite。

`Start` 和 `Capture` 默认采样常规主体动作。指定 `onlyGroup` 时可按正式组 ID 追加采样仪式出场、离场与坍塌等主体序列。独立命中特效通过 `CaptureEffect` 取样。

CrownAnimationReviewAssets.CaptureEffect在隔离Edit Mode场景使用生产CrownUnitController采样固定人物姿态及独立特效，输出双向PNG、联系图与效果帧/位置/透明度日志；不执行战斗或新增运行时播放器。

配置化单格挥击由目标Task同步执行有限姿态声明图，每步保存相对格、动作组、帧与保持时间，另配恢复姿态及纯表现Task。目标与效果Context复制值规格；公共攻击入口重新核对敌军、存活、可见与占格去重，无效项不产出事件、不占用时间。有效步骤压紧后把明确姿态、命中时刻、实际次数和总时长写入原战斗事件。资源、日志、快照、中断与受击尾部继续沿原事件生命周期管理。关键入口为CrownSkillRules.BuildPoseSequence、CrownCombatRules.Resolve和CrownPresentation.SampleActionPose。

人物动作不按累计帧时长轮播候选列表：普通攻击表现图CrownAnimationActionPresentation使用已有TaskOnceRandomInteger抽取合法索引，TaskOnceCrownAnimationFrame提交到PresentationStyle；原CrownAnimationChoices按事件缓存输出，播放、音效与保持时间使用同一索引。空列表及越界提交拒绝，单候选固定取首帧。配置化步骤显式选帧，复用该表现图时上下界固定为指定索引；持续施法仍由其Task输出Frame。步骤保留施放前捕获的显示朝向，朝左时相对格仅镜像X，避免首个受击格使施法者转身；需要指定目标的其他技能仍先朝向所选位置。独立特效和投射物继续动态采样其序列。

共享完整图片通过 `CrownAnimationResolutionAssets.ImportSprite` 捕获原图并导入；`RecordFullResolutionImports` 只登记显式完成的全精度图片，不触发无关动画重导出。删除的原图与运行图同时不存在后，可由 `ForgetRemovedSprites` 清理显式指定的旧清单条目。帝国升级的首末帧引用静态主堡键，中间施工使用共同画布的独立完整帧，沿原 Sequence 和租约流程播放；模型原图与施工帧仍由同一原图清单记录。

召唤武器选择沿原攻击数据与升级来源叠加；选定武器的基础属性与加成共同用于展示和攻击范围。多击显示槽与规则允许的最大攻击次数一致，事件、投射物、声音游标均随原表现池回收。

普通攻击CSV的Strikes声明攻击次数，StrikeInterval声明相邻攻击间隔；空白或零使用通用默认间隔，散射显式零保持同时发射。普通攻击Task提交候选和HoldSeconds，FinalHoldSeconds定义末击保持。表现仅消费已结算事件，复用原聚合投射物与知识快照推进，不增加战斗结算或战斗随机消耗。多击缓存按事件作用域、攻击ID及击次区分，收尾沿原作用域清理。

限定外观导出使用 `CrownAnimationResolutionAssets.Plan(visuals)` 与 `Start(false, spriteKeys)`，完成选中图片生成和导入校验后调用 `Finish(spriteKeys)`。该收尾入口验证指定键完整存在且已生成，只统计该范围并沿正式资源索引刷新；无参调用仍要求整份清单完成。未选中的旧待导出项不被伪造完成或自动重导出。脚底校正直接维护正式帧 Offset，整套体型放大维护正式布局并重算 MapOffset，不在 Controller 中添加按兵种的缩放分支。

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

底层 FrameAnimationSound 图与业务 CrownAnimationSound 图分别绑定具体 Context，共用 TaskOnceFrameAnimationSound。默认轻受击使用 Crown_Hit_Light，重受击与致死使用 Crown_Hit_Heavy，具体声音仍由各动画事件配置；声音事件直接读取同一反应时钟的帧并保持独立游标，阻塞期间不前推，换事件重置。节点提交包括循环、音高、声像、优先级、分组、并发上限与衰减的配置；IFrameAnimationAudioOptionsOutput 经 AudioApi 执行，业务仅叠乘玩家音效设置并维护句柄停止范围。旧简版输出保留默认请求兼容，遇到扩展配置明确拒绝。

持续施法入口由技能表ChannelTask读取，绑定TaskContextCrownChannelAnimation；通过TaskApi.CreateScopedTask创建，调用方只用TaskExecutionScope.Tick/Dispose管理时钟和退出，不访问Task内部生命周期或加入全局帧队列。当前CrownChannelAnimation图输出Frame；Board只读取当前Frame与已准备资源并调用原Pose，不发送声音或特效。图集和配置见[持续施法双姿态](../../../Task/TaskGraph/CrownChannelAnimation.md)。



### 2.4 调用链路梳理

独立叠层保留历史HorizontalSweepToCell时间反向采样；新ActorToCapturedArea布局将镜像后的挂点与微调之和作为固定喷口，消费已结算事件AimArea矩形，沿口到区域轴线投影布局，序列GroundAnchor及帧Offset保持喷口配准。HorizontalToCell决定图片左右变体，时间始终正向。CrownAnimationOverlay的FadeOutSeconds在序列后保持末个视觉帧并线性渐隐；事件游标仍按原局部时钟触发。TaskOnceCrownAnimationFrame已有HoldSeconds，原SampleActionPose在主体持帧结束时选回Idle而保留Overlay，事件与租约延续到较长的表现跨度；无需新增播放器或持续Task。上下目标不改变主体原有左右面向，喷流从嘴部导向选定区域。

主动冰霜吐息的独立序列与声音均由正式动画资产声明。音频制作复用`CrownAudioAssets.BuildWindCue`，以确定性噪声、阵风包络和可选冰晶泛音生成原创PCM；运行时仍经`CrownAnimationSound`事件、`CrownAudio`及玩家音效设置执行。

共用图片的离线缩小复用 `CrownAnimationResolutionAssets.PlanSharedSprites`、`Start/Continue` 与 `Finish`，不增加运行时加载分支。`PlanSharedSprites` 可选择归档未登记的完整源图到 `ArtSources/General/Originals/`，已登记或已有动画原图继续沿原路径；源/运行映射、hash 与导出尺寸仍维护在同一 manifest。可选像素网格使图集输出宽高对齐单元边界，原有调用默认行为保持不变。`SourcePath` 优先解析登记源路径并缓存两类源目录，已登记源缺失时拒绝回退运行图；生成、重新登记与清理均保留该路径归属。

当前整理后的 UI 图片按最大实际显示需求生成，独立投射物按场景显示需求覆盖最高地图倍率。Sprite 裁切与子资源 ID 由 Unity 导入流程维护，PNG 与导入纹理尺寸一并核验；资源键、帧时序及业务布局不因离线精度变化而改变。

复苏之风、动作如潮和飞锤各级均为SkillAction单帧，前两者使用举剑生效姿态，后者使用锤子已脱手的姿态。CrownPresentation.SampleActionPose在实际往返期间保持脱手，返回时恢复Idle，总演出覆盖往返与命中反馈。投射物沿原飞行、旋转和命中系统执行，姿态帧数不决定飞行速度。车队采用两张完整车体与真实轮辐相位，原生审图及单位帧窗口沿同一正式资产展示。

持续施法状态沿单位作用域准备正式双帧、驱动配置Task并把当前姿态交给Board；关键入口为CrownChannelAnimations.Tick、TaskNodeCrownChannelAnimation、CrownBoardController.AnimateBreathing。开始与结束只记录零跨度的状态事件，供快照呈现施工关系；不播放独立起手/收势、不延迟实际施工结算。

帝国长矛兵使用双待机、独立低迈步、Primary候选列表和轻重受击；Move按表现时间交替。动作组仍沿条件Task筛选正式资产，普通攻击在表现Task内抽取列表中的帧，命中在选中姿态零时刻。Hit的轻重候选服务普通反应与致死渐隐；列表资产ID中的Light/Heavy保留历史资源标识，候选图片使用数字编号，攻击图按列表随机选择。

CrownPresentation.PoseAttack提供普通攻击或显式攻击姿态的事实；位移与虚影本身由正式动画的PresentationTaskKey和PresentationTaskParameters声明。CrownAnimationChoices在当前事件作用域缓存同步Task输出，CrownPresentation.PoseDuration将配置延迟与持续时间纳入演出跨度，Board与UnitController只按动作/实际命中时钟采样。近战默认沿双方占地中心连线朝受击者移动，支持上下、左右及斜向，不受人物左右朝向影响，中心重合时位移为零；受击默认远离攻击者，均为视觉偏移、不回写棋盘格。条件、方向、起止距离、时长和结束保持均可在图及资产参数中修改。致死沿同一Hit重受击候选渐隐，虚影是否显示由正式受击图条件控制。

模型通过IdleGroup与可选MoveGroup关联待机及移动作者资产。可移动单位必须配置MoveGroup，MoveVisualId也必须配套移动组；不移动的模型可以留空。瞭望塔24个完成态和两个施工态均不配置移动组，没有移动动画资产；待机、射击、出场、离场及死亡沿各自正式组；HitGroup为空时本体不动、待机虚影后退。

模型布局位于CrownPresentationData.Units。CanTurn默认为true；false时，ResolveFacing始终返回SpriteFacesLeft所定义的原画初始方向，MirrorForFacing始终不镜像。生产Controller的Face、Pose、布局切换与配准均遵守该开关，单位帧窗口、目标虚影及出手偏移共用相同镜像判定。全部瞭望塔外观关闭转向，其余模型保留默认转向；这一开关控制模型表现，不改变攻击目标和命中规则。

IdleFrameInterval在CrownAnimationData配置每帧停留的最小/最大秒数，Controller在区间内独立抽取，相同端点采用固定停留；飞行与地面共用。行动打断后从第一帧重新计时，闲置停留由Controller的原表现时钟推进。Move按正式Sequence采样；并行移动沿CrownMoveFlight.Time，逐格日志沿已完成移动秒数与当前PresentationTime，由CrownAnimationRules.MovementFrameAt共用连续游标。跨格累计实际秒数，暂停/资源等待不推进；结束、死亡/中断及回收释放资源与相位，活动模型切换沿同一时钟继续，不重播已过的事件。

沙漠游牧民的 Move 资产以两张支撑帧和两张过渡帧组成循环。脚步、蹄声和翼拍事件绑在支撑帧，第一张过渡在一格移动结束前播放。普通移动的速度和起收步速度比例来自 `CrownPresentationData`。启用 `EaseMovementEndpoints` 时，棋盘并行移动和逐格日志复用 `CrownPresentation.MovementProgress`，连续格交界保持正常速度。网页工作台从同一批 Move 资产与战场表现配置导出逐帧时长、事件、移速和缓动参数，供普通移动及移动后攻击行进段共用。

格里兹克的四十一种召唤外观使用四张独立移动图，与其他四相外观沿同一动画序列和时钟播放。飞行外观继续使用各自配置的原翼姿。新增过步分担原帧停留时间，总循环时长与原声音事件时刻保持；声音帧游标相应移到接触姿态。哥布林与北境移动组通过 CrownAnimationSound 分发移动音效。哥布林步行、骑乘、轮式和飞行外观分别引用脚步、蹄声、木车和翼拍素材。轮式外观以轮面相位表达移动，车架和武器固定；威尔各级与车队仍沿原移动模型作用域选择和恢复。模型目录、四相边界与循环事件由CrownUnitModelAssets.VerifyAnimationPlayback验证，资源等待与释放沿生产Controller及原移动作用域核验。

动作与受击虚影由TaskOnceCrownAnimationEcho显式提交；FromScale到ToScale决定向外/向内/固定大小，FromAlpha到ToAlpha决定淡入淡出，Delay、Duration、Ease、AlphaEase分别控制延迟、时间、比例缓动和透明度缓动。Enabled=false或无表现图时不生成虚影，也没有控制器默认补充。副本由Prefab预建PoseEcho承接，与当前主体共享图片、材质、配准和镜像；结束、换事件、隐藏、换绑、回池时清理引用。姿态Task只提交Frame，原Echo开关已移除。

多次普通攻击与反击的每一击均使用本击局部时钟重播配置的攻击虚影，并复用本击选中的主体姿态；只有一张攻击帧时，重复该帧仍会重播虚影。下一击开始时复用同一个PoseEcho并重新采样比例与透明度，最后一击的虚影结束后按原配置释放。RunMultiStrikeEcho 通过正式采样入口和 CrownUnitController 按时间顺序检查卡尔全部等级的普通攻击、反击和三类瞭望塔射击。每击核对局部时钟和动作配置的虚影开关。在有效时段内核对当前虚影的图片、比例与透明度，在未启用或有效时段外核对当前虚影已隐藏并释放图片与材质引用。各击的虚影时段可以重叠，整组结束后再检查清理。该测试不统计同屏虚影数量。

项目只读工具为 Crown/单位帧预览，搜索框固定宽度且初始为空，不预选单位；新开窗口使用较大的默认尺寸，重复打开保留当前尺寸。支持中文名/ID搜索、外观和动作筛选、镜像与配置定位；“全部帧”按动作与帧序展示模型的全部时序帧，包括复用同一图片的帧，并显示总帧数，切换动作重置滚动位置。输入搜索文本时保留上次结果，停止输入半秒后才重新筛选；中文输入法组词期间继续等待。单位列表文本、模型选项以及按模型划分的动作、帧卡片说明与布局保存在窗口缓存中，刷新配置时清空重建；输入重绘不重新扫描动画。帧网格按当前视口计算可见行，只绘制这些行，完整条目数仍决定滚动范围；仅可见卡片在重绘阶段按原资源流程加载图片并复用图片缓存。关闭窗口取消待处理搜索并解除 Editor update 回调。工具栏的“缩小／放大”沿 CrownMapZoom.Step 切换游戏内的离散倍率，显示当前倍率并在上下限禁用对应按钮，默认一倍；倍率变化保留当前预览滚动位置。预览不提供取景范围控件，卡片及画框尺寸固定；仅帧图像和配准位置随倍率变化，地图单位到预览 GUI 坐标的比例等于所选倍率。超出画框的帧内容及地面参照裁切在画框内，不覆盖文字、按钮或相邻卡片。网格列数仅随窗口可用宽度变化，倍率不改变滚动范围、不清空模型或图片缓存，仍只绘制可见行。待机卡片从候选资产IdleFrameInterval显示实际固定或随机停留区间，飞行单位不再单列时间语义，也不依赖临时配置作用域结束后的单位数据查询。候选通过FramesForModel按Kind匹配模型对应的Idle、Move、Hit或Action组；移动单独使用MoveVisualId，公共依赖中的逃马Idle不会被当作本单位待机。Edit Mode读取临时配置作用域并恢复原DataApi/本地化状态，Play Mode不加载或覆盖运行时数据。项目帧窗口对Idle组展示配置的停留语义；原生Controller审图继续使用 CrownAnimationReviewAssets.Capture。CrownAnimationPresentationVerification.Run通过正式Task、全部动作/受击资产及生产CrownUnitController验证参数、镜像、延迟、方向、长时长、关闭、比例/透明度与清理；只创建并销毁隔离Edit Mode场景，不进入游戏。

弓箭手和长弓卫队均使用双待机、Primary单候选帧、Melee候选帧列表与轻重受击。弓箭手MeleeA为前侧自然持弓的斜切；长弓卫队近战空手收拳，背弓以贴背绑带固定；双待机和受击均闭握中央握把。两者远程姿态均抬弓满弦抛射，射击图不含剑风。ConditionTask筛选正式动作资产，普通攻击表现图在该资产的帧列表中抽取，单候选自然固定；同一事件缓存选择结果。致死一律进入重受击候选，不依赖伤害是否达到普通重受击阈值；ReactionSeconds覆盖完整反应片段，箭矢仍按正式投射物配置抵达。

调用方通过 ResourceApi 申请动画租约，ResourceManager 准备去重图片、累计时长、帧事件参数与声明依赖，业务从 Runtime 直接取帧；主要入口为 ResourceApi.FrameAnimation、FrameAnimationAsset 和 FrameAnimationEventInvoker。

动画缓存与原 LoadSprite 共享资源记录。内存按唯一纹理与保守元数据计量，超限淘汰空闲 LRU；活动、可见帧和外部共享引用继续保留，属于软预算。原 LoadSprite 无释放契约，其共享对象按外部钉住；音频和 Task 原有常驻缓存不属于视觉预算。仅清空字典不代表卸载纹理。

纹理首次登记取 Profiler 测量与格式/mip/可读副本保守估值的较大值，避免 Editor 后续物化副本导致低估。卸载按配置批量推进；Editor 的 AssetDatabase 仍保留已请求卸载的导入对象时计入 PendingRelease，重新使用同一对象则移回常驻账目。目录解码的 Sprite/Texture 最后引用释放后由框架销毁。完整聚落静态模型显式沿原 LoadSprite 读取，即使同图也用于动画轨道，仍保留其外部持有。

Resources 使用原索引和字典；Mod 使用带格式标识及版本的通用序列 JSON，资源来源优先级不变。源变更后新请求使用新版本，旧租约继续持有其已复制序列。

Editor 保存动画时仍通过 BbxScriptableObject.ExportAssetPath 登记数据组；路径已仅登记在正确组时直接返回，不重复保存或导入 ScriptableObjectAssets 总表。首次登记、切换数据组或清理跨组重复登记仍沿原 SetAsset 和保存流程处理。BbxScriptableObject.RemoveAssetPaths提供Editor期注销已删除配置路径的公共入口；ScriptableObjectDeletionCallback仅在Unity实际删除完成后调用它，保留其他分组与路径，无现有注册表时不创建新资产。

Editor 的 BbxCommon/Frame Animation 窗口使用英文界面，按字符串筛选元数据、准备选中动画、播放或逐帧定位、显示事件和缓存统计，默认不执行事件。普通帧预览在加载后按整段动画所有完整图片的尺寸、Scale、Offset及GroundMotion计算共同取景范围，默认居中自适应当前视口，保留边缘余量；播放期间不逐帧重新缩放。窗口尺寸变化时重新适配同一范围，切换动画恢复默认缩放和位移；仍可手动Zoom及拖动，Show Origin标记实际动画原点，不设额外自适应按钮。预览只改变显示变换，不修改作者参数、图片或资源租约生命周期。FrameAnimationVerification.VerifyPreviewLayout覆盖整段边界、窄高/宽矮视口、原点、人工缩放和平移；可传入真实Runtime验证。

聚落特殊轨道继续通过IFrameAnimationPreviewExtension复用正式村庄材质并在隔离预览场景渲染，扩展自带提示同样使用英文；底层窗口不识别项目单位或聚落类型。作者资产的通用序列可经 Assets/BbxCommon/Export Frame Animation JSON 导出。

`CrownUnitPreviewAssets.Build`默认只导出已经绑定模型的待机预览。显式传入外观ID或外观集合并开启`includeStaged`时，也可读取未绑定外观唯一的正式Idle组；没有Idle时跳过，候选不唯一时明确失败，不创建临时模型或玩法绑定。预备预览从完整原图渲染，按UI预览需求与地图最大倍率的实际展示尺寸选择输出精度，并以原图有效像素密度为上限；裁切后的位置和大小继续保存为原布局的PreviewSpriteKey、PreviewScale、PreviewOffset，不改MapSize/MapOffset或动作帧。生成图随后沿ImportSprite、完整源归档、RecordFullResolutionImports与Finish登记及更新双索引。已绑定模型的默认渲染路径保持，隔离PreviewScene及临时相机、纹理和图像引用沿原生命周期清理。

`CrownUnitPreviewAssets.ExportPoseContactsAsync`在隔离Edit Mode场景通过生产Controller导出固定相机的姿态、玩家色与左右朝向样本。可选`cellPixels`只调整输出单元像素分辨率，默认调用保持原输出，相机视口和作者布局不变；超出单元范围或设备纹理上限时明确拒绝。预览分辨率不改写动画参数、源图或运行精度配置。

致死反应在共用受击时钟越过`CrownPresentation.DeathSoundDelay`时调用`CrownAudio.PlayModelDeath`，沿既有`CrownAnimationSound`图及对象池Context提交音频；非致死反应与死亡日志标记不触发。棋盘在当前轨道的受击游标中按单位去重，散射和范围伤害各目标独立；模态阻挡不推进时钟，跳过不补播，事件完成回调负责长帧跨越触发点时的补发。音频句柄由棋盘独立的ScopedAudioOutput持有，轨道结束或尸体回收不会截断尾段；结束句柄定期裁剪，隐藏、关闭、销毁或显式跳过时清理。关键入口为`CrownPresentation.PlayDeathAudio`、`CrownBoardController.DrawEventTarget`及`CrownBoardController.CompleteProjectileEvent`。

## 3. 所属GameStage

资源框架由 Game Engine 初始化；Crown 数据属于 CrownBaseStage，战场与地图编辑器的准备项按实际内容申请动画。Editor 预览独立于 Play Mode，不新增游戏 Stage。







模型HitGroup可空，空时不选择轻重受击动画：显示待机姿态，Shared_NoHitReaction正式资产经CrownAnimationEchoHitPresentation提交1.2秒后退0.4格、透明度0.5至0的虚影样式。CrownUnitController.Present只把该视觉位移施加于复用PoseEcho，本体保持原站位；无攻击者的环境伤害亦可按反朝向采样。显式规则位移继续沿原位移流程。

威尔塔26个模型的HitGroup均为空，DeathGroup分别引用同模型前缀_Death：六张独立坍塌帧，每帧0.2秒，共1.2秒。旧52份轻重受击资产保留GUID归档到Assets/Editor/ArchivedAnimationCandidates/TowerHit，不参与Resources加载。死亡音效沿死亡局部时钟0.3秒触发，游标去重与结束补发沿用原作用域；木、石塔模型分别配置Crown_Death_WoodBuilding与Crown_Death_StoneBuilding，含对应施工态。
