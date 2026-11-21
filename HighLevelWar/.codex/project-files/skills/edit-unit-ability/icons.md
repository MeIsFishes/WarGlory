# 能力图标参考与共用风格

## 参考图

| 路径（相对项目根目录） | 参考重点 |
| --- | --- |
| `Assets/Resources/Crown/Art/Skills/Crown_Skill_Catapult.png` | 抛射意象、暖木/钢灰和动作轮廓 |
| `Assets/Resources/Crown/Art/Skills/Crown_Skill_Reload.png` | 火药壶/通条/弹丸袋组合及黄铜皮革块面 |
| `Assets/Resources/Crown/Art/Heroes/Elliott/Icons/Crown_Elliott_Upgrade_CONSTITUTION.png` | 斜向雕塑胸膛、简化解剖和体积感，主体约七成 |
| `Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Upgrade_HAMMER.png` | 飞锤动势；只参考内部插画，不复制历史暗边 |

## 共用风格

- 方形蓝底、中央器物或少量关联物件；粗深轮廓、简化手绘块面与高光，钢灰、棕木、黄铜、皮革及米白区分材质。手、木器、金属也保持同套简化画法，不使用写实皮肤、照片纹理或独立的高精细渲染风格。
- 主体占比、视觉中心和留白对齐同类参考，小尺寸可读；魔法色与动作线服务能力识别，避免照片感、密集场景或碎纹理。
- 背景铺满，不烘焙第二层边框、深蓝暗影框、文字、数值、锁、勾或灰板。
- 同一科技与被动共享视觉身份；等级/阵营变体可复用意象。当前事实见`AutoDoc/Art/UI/battle/battle.md`与`AutoDoc/Art/UI/ui-art-overview.md`。

## 主动与被动底色

- 以技能CSV的`Activation`区分：`Active`及空值用深蓝；`Passive`用浅蓝。免费主动、`SkillType=Other`和科技解锁的主动技能仍用深蓝，不按费用、授予来源或特效颜色猜分类。
- **深蓝以骑士冲锋主动技能为固定参照**：`Assets/Resources/Crown/Art/Skills/Crown_Skill_EmpireCharge_Active.png`，参考底色`#000F49`；所有主动技能图标与此底色匹配。
- **浅蓝使用既有较浅海军蓝**，参考底色`#0C213F`；被动参照为`Assets/Resources/Crown/Art/Skills/Crown_Skill_Construct.png`。这里的浅蓝是相对冲锋深蓝的既有配色，不新造天蓝、青蓝或第三种蓝底。
- 背景不透明铺满全图，保持同类底色一致，不用渐变、暗边、透明背景或UI临时盖色代替素材修复；主体原有蓝布、冰霜、护盾和魔法色不随背景统一而改色。
- 同一主体意象同时用于主动技能和被动技能/科技/英雄升级项时，必须分别维护深蓝主动版与浅蓝被动/科技版，使用不同文件与`IconKey`；不能共用一张纹理，也不能用运行时染色代替。科技即使解锁主动技能，其研究图标仍使用浅蓝科技版；技能栏使用深蓝主动版。被动与科技之间可共用同一浅蓝版本。
- 修改前后交叉核对技能、科技和英雄升级的`IconKey`；所有英雄升级项一律使用与被动技能相同的浅蓝版，即使升级会解锁主动技能；只有实际主动技能图标使用深蓝版。验收主动键集合与被动/科技键集合无交集，并核对实际纹理，不能只改名而保留错误底色。
- 验收同时看完整源图及实际60/76像素显示；旧内嵌暗框移除后，复核技能和升级项的`IconUv`，完整新图不继续沿用去旧边框的裁剪。
- 手绘缩图经`CrownRecruitmentArtAssets.ImportImage(pixelArt:false)`的区域平均采样导出，不得用最近邻放大手绘运行图作为风格预览。具体英雄的图标主体与专属资源约定写在对应英雄文档中。
