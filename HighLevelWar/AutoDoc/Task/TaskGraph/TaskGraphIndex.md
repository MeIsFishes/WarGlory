# Task 图集总文档

## 1. Task图集索引

Crown AI默认图集驱动独立战略支点与单位战术，角色开局作弊图保持独立入口。
| Task图集文档 | 入口Task图 | 调用来源说明 |
| --- | --- | --- |
| CrownExpansion.md | AiExpansionUnitBehavior | 配置引用 `Assets/Resources/Crown/AI/shared/CrownAi_expansion.json` 的 `BehaviorTask=AiExpansionUnitBehavior`，为扩展兵种选择技能或常规行动。 |
| CrownAnimationDirectionalAttack.md | CrownAnimationDirectionalAttack | 攻击动画可由 PresentationTaskKey 按结算格方向选姿态，保留显式技能姿态。 |
| CrownFactionAbility.md | CrownFactionCastCells | CSV配置 CrownFactionSkillCsvData.csv / full-moon / CastCellTask 目标模式。 |
| CrownFactionAbility.md | CrownFullMoonStart | CSV配置 CrownFactionSkillCsvData.csv / full-moon / EffectTask 开始变身并切换月夜地形。 |
| CrownFactionAbility.md | CrownFullMoonEnd | CSV配置 CrownFactionSkillCsvData.csv / full-moon / EndTask 先施加全军疲劳，再解除形态、恢复地表。 |
| CrownGeoriSpells.md | CrownSkillFireblast、CrownSkillIgnite、CrownSkillBloodlust | 格奥里主动技能的 EffectTask。 |
| CrownAiConsulStartCheat.md | AiConsulStartCheat | CrownAiRoleCsvData.csv 的 republic-consul.CheatTask；InitializeConfiguredPlayers 的开局作弊入口。 |
| CrownMorganSkills.md | CrownSkillLifeDrain、CrownMorganChannelAnimation、CrownSkillForestCells、CrownSkillForestDamage、CrownSkillLineCells、CrownSkillLineTargets | CrownSkillCsvData 的摩根技能行通过正式选格、效果与持续动作流程调用。 |
| CrownAiBaronStartCheat.md | AiBaronStartCheat | CrownAiRoleCsvData.csv 的 empire-baron.CheatTask；InitializeConfiguredPlayers 的开局作弊入口。 |
| CrownAi.md | AiFiveLayerDecision | 配置引用，角色 Core.GrandStrategyTask 指定默认决策图，负责选择战略支点、通路、经济与单位行动。 |
| FrameAnimationSound.md | FrameAnimationSound | 配置引用：FrameAnimationAsset.Sequence.Events.TaskKey；通用动画事件音效入口。 |
| CrownPassiveAttributes.md | CrownPassiveAttributes | CrownSkillCsvData的科技优势、蝙蝠突袭、刺客背袭及二连击提示被动行，经科技授予或单位初始SkillIds注册来源；英雄成长、坚韧与具装甲胄通过LevelChangedTask在升级时重算同源属性。 |
| CrownPassiveBattleExample.md | CrownPassiveBattleExample | CrownSkillCsvData 的 elliott-battle-example 行，单位初始技能授予后持有监听挂载；整体死亡事件同步触发。 |
| CrownIncomingDamage.md | CrownIncomingDamage | CSV配置：Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv，republic-anti-magic-training 行的 IncomingDamage 响应及 TaskKeys；伤害规则同步派发受击方监听。 |
| CrownProjectilePresentation.md | CrownProjectileStyle | 攻击ProjectileId或动作继承值引用CrownProjectileCsvData；通用图按已结算掷值选择表行，叠加动画挂点与 Task 微调后求解发射位置。 |
| CrownShaderPresentation.md | CrownShaderFromConfig / CrownShaderMageImpact / CrownShaderHolyImpact / CrownShaderFireReaction / CrownShaderHolyReaction / CrownShaderPriestHealing / CrownMageFireImpactSound | 投射物表、命中动画资产和攻击表按槽位启动 Shader 或命中音频配置。 |
| CrownReload.md | CrownBuffEvents | CrownBuffRules.Dispatch通过TaskApi.RunImmediate启动；战斗、创建时、创建后、治疗、所属回合开始/结束及实际移动完成调用；CrownActionRules负责移动结算回调，并发移动提交共用该入口。 |
| CrownCombat.md | CrownAttackGroup | CrownCombatRules.Resolve 通过 TaskApi.RunImmediate 执行主动及反击组。 |
| CrownTechnology.md | CrownTechnologyApply | 科技CSV的Attributes响应通过TaskKeys选择图，CrownTechnologyRules完成、出生、恢复及来源描述调用。 |
| CrownHealing.md | CrownBuffEvents | CrownHealingRules.Resolve主治疗结算后同步派发HealCompleted并关联CrownAfterHeal。 |
| CrownEmpireTechnology.md | CrownBuffEvents | 正式攻击后、单位出生、回合开始/结束事件关联。 |
| CrownTagEffects.md | CrownTagFlying | CSV配置：Assets/Resources/Crown/Data/CrownTagEffectCsvData.csv / Tag=Flying / TaskKey；CrownTagEffectRules.Resolve通过TaskApi.RunImmediate执行标签能力图。 |
| CrownAnimationLightAttack.md | CrownAnimationLightAttack | 配置引用：Assets/Resources/Crown/Data/Animations/ / CrownAnimationData.ConditionTask=CrownAnimationLightAttack 的候选资产；选择本次合法动画。 |
| CrownAnimationHeavyAttack.md | CrownAnimationHeavyAttack | 配置引用：Assets/Resources/Crown/Data/Animations/ / CrownAnimationData.ConditionTask=CrownAnimationHeavyAttack 的候选资产；选择本次合法动画。 |
| CrownAnimationLightHit.md | CrownAnimationLightHit | 配置引用：Assets/Resources/Crown/Data/Animations/ / CrownAnimationData.ConditionTask=CrownAnimationLightHit 的候选资产；选择本次合法动画。 |
| CrownAnimationHeavyHit.md | CrownAnimationHeavyHit | 配置引用：Assets/Resources/Crown/Data/Animations/ / CrownAnimationData.ConditionTask=CrownAnimationHeavyHit 的候选资产；选择本次合法动画。 |
| CrownAnimationMoving.md | CrownAnimationMoving | 配置引用：Assets/Resources/Crown/Data/Animations/ / CrownAnimationData.ConditionTask=CrownAnimationMoving 的候选资产；选择本次合法动画。 |
| CrownAnimationNotMoving.md | CrownAnimationNotMoving | 配置引用：Assets/Resources/Crown/Data/Animations/ / CrownAnimationData.ConditionTask=CrownAnimationNotMoving 的候选资产；选择本次合法动画。 |
| CrownAnimationAlways.md | CrownAnimationAlways | 配置引用：Assets/Resources/Crown/Data/Animations/ / CrownAnimationData.ConditionTask=CrownAnimationAlways 的候选资产；选择本次合法动画。 |
| CrownVillageIncome.md | CrownVillageIncome | CrownEconomyRules.BuildingIncome按已完成科技VillageIncome响应读取TaskKeys执行；预览与结算共用。 |
| CrownGlobalIncome.md | CrownGlobalIncome | CrownEconomyRules按已完成科技GlobalIncome响应读取TaskKeys，每位玩家结算与预览各调用一次。 |
| CrownTechnologyModifier.md | CrownTechnologyModifier | CrownTechnologyCsvData.Modifier按UnitModifiers响应读取TaskKeys；生产、维护、阵型及效果查询复用。 |
| CrownRepublicTechnology.md | CrownBuffEvents | 战斗事件监听回调按科技CSV ResponseTargets及TaskKeys派发共和国效果图。 |
| CrownAnimationSound.md | CrownAnimationSound | 配置引用：CrownAnimationData.Sequence.Events[].TaskKey；普通音效帧事件。 |
| CrownPresentationAudio.md | CrownChaosOrbCompanion、CrownChaosOrbInject、CrownChaosOrbBurstCompanion、CrownSound 系列 | 动画 CompanionTaskKey/InteractionTaskKey、CrownPresentationData.BattleSounds/CaptureFlagLandSoundTask、CrownFactionSkillCsvData.CastSoundTask（CrownSoundFullMoon）及语义提示入口；声音由实例或调用方作用域持有。 |
| `CrownAttributeSourceSet.md` | `CrownAttributeSourceSet` | 待确认：配置位于 `Assets/Resources/Crown/Task/CrownAttributeSourceSet.task.setting`；开发检查已通过 TaskApi.RunImmediate 调用，尚无正式建筑业务调用入口。 |
| CrownSkillCatapult.md | CrownSkillCatapult | CrownSkillCsvData 中攻击与治疗技能的默认 EffectTask；公共攻击与治疗载荷结算。 |
| CrownSkillFrostBreath.md | CrownSkillFrostBreath、CrownSkillDirectionalCells、CrownSkillDirectionalTargets | CrownSkillCsvData.csv / northern-frost-breath 的选格、选目标、预览与效果入口。 |
| CrownSkillReload.md | CrownSkillReload | CSV配置：Assets/Resources/Crown/Data/CrownSkillCsvData.csv / Id=reload / EffectTask；重装填技能的独立结算入口。 |
| CrownTechRestoreSp.md | CrownTechRestoreSp | CSV配置：Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv / Id=republic-justification / HealCompleted对应TaskKeys；治疗完成恢复目标SP。 |
| CrownTechCaptureSpawn.md | CrownTechCaptureSpawn | 科技 SettlementCaptured 响应。 |
| CrownTurnEndHeal.md | CrownTurnEndHeal | 沙漠之舟被动的回合结束监听。 |
| CrownTechSkillCompletedAttributes.md | CrownTechSkillCompletedAttributes | 科技 SkillCompleted 响应。 |
| CrownTechnologyApplyTwoSources.md | CrownTechnologyApplyTwoSources | 科技 Attributes 响应。 |
| CrownAgricultureIncome.md | CrownAgricultureIncome | CSV配置：Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv，Id=republic-agriculture-guild，ResponseTargets=VillageIncome与TaskKeys；满繁荣普通村庄食物固定加成。 |
| `CrownKillRecovery.md` | `CrownKillRecovery` | CSV配置：CrownHeroUpgradeCsvData.csv / ELLIOTT-BATTLE_VIGOR / ResponseTargets、TaskKeys，整体击杀回复。 |
| `CrownKillAura.md` | `CrownKillAura` | CSV配置：CrownSkillCsvData.csv / elliott-battle-example / PassiveBlackboard，经CrownPassiveBattleExample监听整体死亡后执行队友奖励。 |
| `CrownModelMatch.md` | `CrownModelMatch` | CSV配置：CrownUnitModelCsvData.csv / ConditionTask。 |
| `CrownSkillBuildWatchtower.md` | `CrownSkillBuildWatchtower` | CSV配置：CrownSkillCsvData.csv / Id=will-build / EffectTask。 |
| `CrownSkillCancelChannel.md` | `CrownSkillCancelChannel` | CSV配置：CrownSkillCsvData.csv / Id=will-cancel / EffectTask。 |
| `CrownSkillFlyingHammer.md` | `CrownSkillFlyingHammer` | CSV配置：CrownSkillCsvData.csv / Id=will-hammer / EffectTask。 |
| `CrownSummonWatchtower.md` | `CrownSummonWatchtower` | CSV配置：CrownSummonCsvData.csv / Id=WillWatchtower / BehaviorTask。 |
| `CrownHeroSummonAttributes.md` | `CrownHeroSummonAttributes` | CSV配置：CrownHeroUpgradeCsvData.csv / WILL-LOOKOUT、WILL-PORTS、WILL-MUSKET、WILL-REINFORCE / SummonAttributes 对应 TaskKeys。 |
| `CrownWillKillSp.md` | `CrownWillKillSp` | Task配置：CrownSkillFlyingHammer / Listen.EffectTask，技能死亡监听回调。 |
| CrownSkillCells.md | CrownSkillCastCells、CrownSkillCrossCells | CSV配置：CrownSkillCsvData.csv / CastCellTask，普通和按形状选格的技能入口。 |
| CrownSkillTargets.md | CrownSkillAreaTargets | CSV配置：CrownSkillCsvData.csv / Id=catapult、goblin-mortar / TargetTask。 |
| CrownSkillChainTargets.md | CrownSkillChainTargets | CSV配置：CrownSkillCsvData.csv / goblin-healing-wave、goblin-chain-lightning、martin-healing-wave / TargetTask与显式PreviewTargetTask。 |
| CrownAttackRangedPhysical.md | CrownAttackRangedPhysical | CSV配置：CrownAttackCsvData.csv / BuildTask。 |
| CrownAttackMammothSweep.md | CrownAttackMammothSweep | CSV配置：CrownAttackCsvData.csv / 半猛犸长矛和持剑军士换装人形、狼形普攻共用的 BuildTask。 |
| CrownAttackMeleePhysical.md | CrownAttackMeleePhysical | CSV配置：CrownAttackCsvData.csv / BuildTask。 |
| CrownAttackMagical.md | CrownAttackMagical | CSV配置：CrownAttackCsvData.csv / BuildTask。 |
| CrownAttackGreekFire.md | CrownAttackGreekFire | CSV配置：CrownAttackCsvData.csv / Republic_Will_Watchtower_GreekFireShot 的 BuildTask，正式、预览与观察快照共用。 |
| CrownAttackHealing.md | CrownAttackHealing | CSV配置：CrownAttackCsvData.csv / BuildTask。 |
| CrownAttackArmorPiercing.md | CrownAttackArmorPiercing | CSV配置：CrownAttackCsvData.csv / Id=Republic_WarhammerInfantry_PrimaryAttack / BuildTask，构建部分忽略护甲攻击。 |
| CrownSkillRingTargets.md | CrownSkillRingTargets | karl-windmill的TargetTask |
| CrownSkillRestore.md | CrownSkillRestore | CSV 配置：CrownSkillCsvData 中 karl-second-wind、karl-action-surge、nomad-nectar 和 nomad-royal-nectar 的 EffectTask。 |
| CrownSkillCastConditions.md | CrownSkillRequireWounded、CrownSkillRequireSpentAction、CrownSkillFindUnits | CrownSkillCsvData.CastConditionTask，主动技能同步资格检查。 |
| CrownPassiveDamage.md | CrownPassiveDamage | 卡尔、哥布林、北境圣愚及沙漠游牧民毒素等监听被动的 PassiveTask |
| [CrownGoblinTechnologyHits](CrownGoblinTechnologyHits.md) | CrownHitStun / CrownHitBleed / CrownKillRestoreSp / CrownAttackLifesteal | 哥布林科技授予的被动监听命中或死亡结算。 |
| CrownDamageCritical.md | CrownDamageCritical | CrownPassiveDamage的EffectTask参数 |
| CrownDamageShield.md | CrownDamageShield | CrownPassiveDamage的EffectTask参数 |
| CrownSkillDelayedAreaCells.md | CrownSkillDelayedAreaCells | CrownSkillRules.QueryCells，延迟区域只读选格。 |
| CrownSkillDelayedArea.md | CrownSkillDelayedArea | CrownSkillRules.Execute，延迟区域正式效果。 |
| CrownAnimationActionPresentation.md | CrownAnimationActionPresentation | CrownAnimationData.PresentationTaskKey，普通攻击逐击选帧与显式配置的技能动作；同资产PresentationTaskParameters注入。 |
| CrownSkillPreparedAttack.md | CrownSkillPreparedAttack | 技能 EffectTask 在单体伤害前提交施法者姿态或独立叠层，供艾略特强力攻击和北境强力一击共用。 |
| CrownAnimationHitPresentation.md | CrownAnimationHitPresentation / CrownAnimationEchoHitPresentation | 显式Hit组使用轻重受击；HitGroup为空时经Shared_NoHitReaction复制待机虚影后退，本体不动。 |
| CrownChannelAnimation.md | CrownChannelAnimation | CSV配置：CrownSkillCsvData.csv / Id=will-build、northern-prayer / ChannelTask；单位独立持有持续施法图，单帧保持、多帧轮换。 |
| CrownPassiveMovementModel.md | CrownPassiveMovementModel | CSV配置：CrownSkillCsvData.csv / Id=will-caravan / PassiveTask；由WILL-CARAVAN升级授予的自身移动外观监听。 |
| CrownAnimationPairedOverlayPresentation.md | CrownAnimationPairedOverlayPresentation | 配置引用：Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Blacksmith_FineWeapons.asset / PresentationTaskKey，分别指定主体与互动方的特效及微调。 |
| CrownAnimationOverlayPresentation.md | CrownAnimationOverlayPresentation | 配置引用：Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_ActionSurge.asset至Level5同名资产 / PresentationTaskKey；独立叠层按动画挂点和通用偏移定位。 |
| CrownAnimationAimedOverlayPresentation.md | CrownAnimationAimedOverlayPresentation | 普通龙息及定向叠层，支持挂点微调。 |
| CrownAnimationImpactFootprint.md | CrownAnimationImpactFootprint | 约翰洗礼的目标光翼和招募入场光柱调用，按附着单位占地短边缩放并贴合脚底。 |
| CrownGroundImpactPlacement.md | CrownGroundImpactPlacement | 食人魔插地箭矢的命中动画调用，按命中格与射击朝向放置特效。 |
| CrownAnimationAreaOverlayPresentation.md | CrownAnimationAreaOverlayPresentation | 主动龙息，主体持帧、带挂点微调的喷口至区域的独立喷流及末帧渐隐。 |
| CrownAnimationWindmillPresentation.md | CrownAnimationWindmillPresentation | Windmill资产的PresentationTaskKey，配置挥击虚影。 |
| CrownAnimationRecoveryPresentation.md | CrownAnimationRecoveryPresentation | CrownSkillRingTargets恢复声明，配置恢复姿态虚影。 |
| CrownSkillWeaponLoadout.md | CrownSkillWeaponLoadout | 精良武器的 EffectTask，给军士换装并同步播放出生光柱。 |
| CrownSkillKnighthood.md | CrownSkillKnighthood | 两条乔治授勋技能的 EffectTask，沿统一执行入口调用。 |
| CrownSkillTimedAttributes.md | CrownSkillTimedAttributes | CrownSkillCsvData.csv 的 EffectTask，经统一技能入口为自身、命中单位或选定友军挂载限时属性。 |
| CrownSkillPrayer.md | CrownSkillPrayer | CrownSkillCsvData / northern-prayer / EffectTask |
| [CrownSkillContactCharge](CrownSkillContactCharge.md) | CrownSkillContactChargeCells / CrownSkillContactCharge | northern-crushing-charge 的范围查询与正式结算。 |
| [CrownSkillHornToss](CrownSkillHornToss.md) | CrownSkillHornCells / CrownSkillHornToss | northern-horn-toss CastCellTask / EffectTask |
| CrownSkillCharge.md | CrownSkillChargeCells / CrownSkillCharge / CrownAnimationCharge / CrownAnimationChargePush | 冲锋查询与效果共享CrownSkillChargeScan，按图组合扫描、移动、伤害与反伤；正式动画表现入口。 |
| CrownDamageSplash.md | CrownPassiveDamage | CSV配置：CrownSkillCsvData.csv / 半猛犸横扫、狼人军士的横扫、贯穿、霰弹扩散和格里兹克融合部队的爆破被动，按 PassiveTask 和 PassiveBlackboard.EffectTask 接入。 |
| CrownDelayedAreaBurst.md | CrownDelayedAreaBurst | CSV配置：CrownSkillCsvData.csv / Id=goblin-chaos-orb / EffectBlackboard.AreaBurstTask；区域到期时按捕获等级解析炸裂动画。 |
| CrownAttackDynamic.md | CrownAttackDynamicRanged | CSV配置：CrownAttackCsvData.csv，Empire_RobinHood_PrimaryAttack、Empire_RobinHood_Snipe与Empire_RobinHood_Volley的BuildTask；远程动态伤害构建。 |
| CrownAttackDynamic.md | CrownAttackDynamicMelee | CSV配置：CrownAttackCsvData.csv，Empire_RobinHood_MeleeAttack.BuildTask；近战与反击动态伤害构建。 |
| CrownSkillTimedAttributes.md | CrownSkillTimedWeaponAttributes | CSV配置：CrownSkillCsvData.csv，robinhood-aim.EffectTask；同期限的单位与武器筛选属性。 |
| CrownSkillTargets.md | CrownSkillAllCells | CSV配置：CrownSkillCsvData.csv，robinhood-volley.TargetTask；保留完整范围格且不抽样。 |

| CrownHeroSummonSkills.md | CrownHeroSummonSkills | CrownHeroUpgradeCsvData的Attributes响应 |

| CrownSkillSummonUnit.md | CrownSkillSummonUnit | CrownSkillCsvData.EffectTask |


| CrownSkillBaptism.md | CrownSkillBaptism | CSV配置：CrownSkillCsvData.csv，john-baptism.EffectTask；实际治疗及周边魔法溅射。 |
| CrownSkillBaptism.md | CrownSkillBaptismCells | CSV配置：CrownSkillCsvData.csv，john-baptism.CastCellTask；读取友军施放范围与溅射邻格。 |
| CrownApplyAttackFatigue.md | CrownApplyAttackFatigue | CSV配置：CrownSkillCsvData.csv，john-original-sin.PassiveBlackboard 的 EffectTask；指定普攻命中后触发疲劳。 |
| CrownSkillRelocate.md | CrownSkillRelocate | CrownSkillCsvData.csv 中 martin-teleport 的 EffectTask。 |
| CrownSkillDrainSp.md | CrownSkillDrainSp | CrownSkillCsvData.csv 中 martin-debate 的 EffectTask。 |
| CrownSkillAttackTimedAttributes.md | CrownSkillAttackTimedAttributes | CrownSkillCsvData.csv 中 martin-tracer 的 EffectTask。 |

| CrownSkillLocalAreaEffects.md | CrownSkillLocalAreaEffects | CSV配置，CrownSkillCsvData.csv 中 werewolf-heal-potion、werewolf-power-potion、werewolf-fatigue-potion 的 EffectTask。 |
| CrownSkillAreaBarrier.md | CrownSkillAreaBarrier | CSV配置，CrownSkillCsvData.csv 中 anna-ward 和 werewolf-spirits 的 EffectTask。 |
| CrownSkillPounce.md | CrownSkillPounce | CSV配置：CrownSkillCsvData.csv / werewolf-pounce / EffectTask，恐蝠飞扑。 |
| CrownSkillKillCooldown.md | CrownSkillKillCooldown | CSV配置：CrownSkillCsvData.csv / werewolf-blunderbuss / PassiveBlackboard.EffectTask，喇叭枪。 |
| CrownSkillPounce.md | CrownSkillPounce | CSV配置：CrownSkillCsvData.csv / empire-hunt / EffectTask，飞龙骑士猎杀。 |
| CrownSkillSummonUnit.md | CrownSkillSummonUnit | CSV配置：CrownSkillCsvData.csv / werewolf-outpost / EffectTask，直接建造。 |
| CrownSkillTimedAttributes.md | CrownSkillTimedAttributes | CSV配置：CrownSkillCsvData.csv / werewolf-ward / EffectTask，施法方回合开始移除。 |
| CrownKillRecovery.md | CrownKillRecovery | CSV配置：CrownSkillCsvData.csv / werewolf-hunger / PassiveBlackboard.EffectTask，亲自击杀回复。 |
| CrownSkillCharge.md | CrownAnimationCharge | 配置引用：CrownAnimation_Empire_WyvernKnight_Pounce.asset 的 PresentationTaskKey，猎杀升空与俯冲。 |
| CrownSkillCharge.md | CrownAnimationCharge | 配置引用：CrownAnimation_Werewolf_Pigeon_Wolf_Pounce.asset 的 PresentationTaskKey，恐蝠升空与俯冲。 |
| CrownSkillShareRecovery.md | CrownSkillShareRecovery | CSV配置：CrownSkillCsvData.csv / Id=musa-dew / EffectTask，甘露赐福。 |
| CrownSkillRefreshAlly.md | CrownSkillRefreshAlly | CSV配置：CrownSkillCsvData.csv / Id=musa-foresight / EffectTask，预知未来。 |
| CrownSkillRestore.md | CrownSkillRestore | 代码调用：Assets/Scripts/HighLevelWar/Gameplay/CrownSkillRules.SharedRecovery.cs 的 CrownSharedRecovery.Recover 通过 TaskApi.RunImmediate 执行恢复技能的 EffectTask。 |
