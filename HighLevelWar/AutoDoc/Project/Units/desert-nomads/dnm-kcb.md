# 眼镜王蛇

## 1. 基本信息与一句话描述

沙漠游牧民的野兽单位 `DesertNomads_KingCobra`，可穿过敌军阵列，用毒牙威胁后排。

## 2. 单位定位

适合穿过前线连续咬击同一目标，快速叠加中毒。

## 3. 外观与武装

金褐鳞片、浅色腹甲和带蓝边的宽颈罩，平时盘身抬头。以毒牙近身攻击。

## 4. 攻击与特殊行为

毒牙是近身物理攻击，连续咬击两次，各次命中均可施毒。

## 5. 天生技能

- 二连击 `double-strike` 为被动提示，说明毒牙连续咬击两次，技能本身不增加打击次数。

- 毒素 `nomad-poison` 为被动技能。攻击命中敌军或受到敌军近战攻击时使对方中毒，最多三层。每层在目标回合开始时造成两点伤害，持续两回合。
- 穿行 `nomad-passage` 为被动技能，移动时可穿过敌军。

## 6. 可获得技能

无。

## 7. 动画清单

以下动画 ID 以 `DesertNomads_KingCobra_` 为前缀，详见[动画剧本](#8-动画剧本)。

| 动作 ID 后缀 | 条件 | 姿态 |
| --- | --- | --- |
| `Idle`、`Fatigue` | `CrownAnimationNotMoving` | 各两张，循环 |
| `Movement` | `CrownAnimationMoving` | 四帧循环 |
| `PrimaryAttack_Light` | `CrownAnimationNotMoving` | 3 张咬击姿态 |
| `HitReaction_Light` | `CrownAnimationLightHit` | 轻受击单帧 |
| `HitReaction_Heavy` | `CrownAnimationHeavyHit` | 重受击单帧，死亡复用 |

## 8. 动画剧本

普通待机在盘身抬头的两帧间切换，疲劳时压低头颈。[`DesertNomads_KingCobra_Movement`](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_DesertNomads_KingCobra_Movement.asset) 由 `CrownAnimationMoving` 选用，四帧各 0.3 秒，跨格连续循环。金色眼镜王蛇抬颈前行，蓝边颈罩保持展开，腹部弯曲向细尾传递。同一镜头下的待机与移动见[朝右](../../../media/art/movement-ground-1219/units-1-right.png)和[朝左](../../../media/art/movement-ground-1219/units-1-left.png)对照。移动片段未配置脚步声。

毒牙近身命中，无飞行弹体。咬击姿态配合向前探身和 `knifeSlice` 声，虚影放大淡出。轻重受击分别触发 `Crown_Hit_Light` 和 `Crown_Hit_Heavy`，动作结束后恢复当前状态，致死时以重受击姿态渐隐。

## 9. 配置与资源索引

单位与模型在 `CrownUnitCsvData` 和 `CrownUnitModelCsvData` 中共用 ID `DesertNomads_KingCobra`。攻击表 `CrownAttackCsvData` 使用 `DesertNomads_KingCobra_PrimaryAttack`。技能见 `CrownSkillCsvData`。名称和描述使用 `CROWN_UNIT_DNM_KCB_NAME`、`CROWN_UNIT_DNM_KCB_DESC`。预览键为 `Crown_DNM_KCB_Preview`。各动作位于 [Animations](../../../../Assets/Resources/Crown/Data/Animations/)，[移动原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/DesertNomads_KingCobra/)与运行帧共用资源键。
