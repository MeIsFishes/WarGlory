# 下马马穆鲁克

## 1. 基本信息与一句话描述

下马马穆鲁克 `DesertNomads_DismountedMamluk` 是沙漠游牧民的近战单位，可连续打击两次。

## 2. 单位定位

披甲持盾步兵，适合近身对抗有护甲的敌人和构装体。需要靠近目标才能攻击，受伤后可饮用甘露恢复生命。

## 3. 外观与武装

步行持长柄棱头锤与钢圆盾，前刺时深跨一步，下砸时以肩臂带动锤头。

## 4. 攻击与特殊行为

普通攻击对同一目标连续打击两次。锤击具有穿甲效果，对构装体有额外伤害。

## 5. 天生技能

- 甘露 `nomad-nectar` 为主动技能，受伤时可使用，恢复自身生命，使用后进入冷却。
- 二连击 `double-strike` 为被动提示，说明普通攻击连续打击两次，技能本身不增加打击次数。

## 6. 可获得技能

研究特级甘露 `desert-premium-nectar` 后，额外获得主动技能特供甘露 `nomad-royal-nectar`，受伤时可使用，恢复量高于甘露。

## 7. 动画清单

以下动画 ID 以 `DesertNomads_DismountedMamluk_` 为前缀，详见[动画剧本](#8-动画剧本)。

| 动作 ID 后缀 | 条件 | 姿态 |
| --- | --- | --- |
| `Idle`、`Fatigue` | `CrownAnimationNotMoving` | 各两帧循环 |
| `Movement` | `CrownAnimationMoving` | 四帧循环 |
| `PrimaryAttack_Light` | `CrownAnimationNotMoving` | 盾击、下砸或前刺，单次命中选一张 |
| `HitReaction_Light` | `CrownAnimationLightHit` | 轻受击单帧 |
| `HitReaction_Heavy` | `CrownAnimationHeavyHit` | 重受击单帧，死亡复用 |

## 8. 动画剧本

站定时按疲劳状态切换双帧待机，移动时四帧连续循环。[近战攻击](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_DesertNomads_DismountedMamluk_PrimaryAttack_Light.asset)即时命中，播放 `Crown_Attack_Melee`。每次命中选用盾击、下砸或前刺。姿态向前移动 1.2 秒，叠加的虚影在前 0.6 秒内放大并淡出。轻重受击分别选用对应姿态，动作结束后恢复当前状态，死亡时以重受击姿态渐隐并使用 `Crown_Death_Human`。

甘露与特供甘露共用 `Shared_Priest_Healing` 治疗表现，接触音效分别为 `Crown_Nomad_Nectar_Contact` 和 `Crown_Nomad_RoyalNectar_Contact`。二连击没有单独施放动作。

## 9. 配置与资源索引

`CrownUnitCsvData` 和 `CrownUnitModelCsvData` 共用 ID `DesertNomads_DismountedMamluk`。攻击见 `CrownAttackCsvData` 的 `DesertNomads_DismountedMamluk_PrimaryAttack`。技能与科技见 `CrownSkillCsvData`、`CrownTechnologyCsvData`。名称和描述键为 `CROWN_UNIT_DNM_DMM_NAME`、`CROWN_UNIT_DNM_DMM_DESC`。预览键为 `Crown_DNM_DMM_Preview`。动作见 [Animations](../../../../Assets/Resources/Crown/Data/Animations/)。
