# 格里兹克召唤物四帧移动素材

本批素材覆盖召唤配方表的 41 个分支。每种单位的四张透明 PNG 分别存放在 `frames/<单位>`，按接触 A、过步 A、接触 B、过步 B 循环。每帧建议停留 0.3 秒，整轮 1.2 秒。

| 内容 | 文件 |
| --- | --- |
| 单位名、正式动画路径、四张帧图和配准建议 | [素材清单](movement-review.json) |
| 同行四帧对照 | [第 1 页](review-1.png) · [第 2 页](review-2.png) · [第 3 页](review-3.png) · [第 4 页](review-4.png) · [第 5 页](review-5.png) · [第 6 页](review-6.png) |
| 图像生成提示和参照图索引 | [生成记录](generation-index.json) |
| 旗本武士中文显示名、说明和召唤文案 | [本地化交付表](localization-proposal.csv) |
| 旗本武士与项目原帧对照 | [画风对照](review-hatamoto-style.png) |
| 旗本武士 13 张独立动作帧 | [动作总览](review-hatamoto.png) |
| 旗本武士独立背弓素材及逐帧挂点 | [背弓 PNG](components/hatamoto/BackBow.png) · [挂点与角度](components/hatamoto/layout.json) |
| 旗本武士共享旗面 | [旗面 PNG](components/hatamoto/BackFlags.png) |

`frames` 是选用素材，`sheets` 和 `redesigns` 存放绘制源稿与改稿候选。基础食人魔共用同外观的正式四相素材。食人魔战锚手的接触帧沿用已确认的网页重绘，过步帧沿同样的握锚姿势补绘。

素材清单保留初始配准值和制作记录。游戏读取 CrownAnimationData 作者资产及对应的 Resources 运行图。四相移动和旗本武士新版姿态已接入正式资产，完整采用图另归档于 Originals。

## 旗本武士造型参考

- 造型以项目原版武士弓手为主，保留裸露头部、轻甲、蓝围巾、赭色衣料和宽色块。栃木县立博物馆藏铃木家五枚胴具足用于考察历史装备。 [藏品展页](https://www.muse.pref.tochigi.lg.jp/exhibition/thema/bushinoyosooi/bushinoyosooi.html)
- 日本国立公文书馆藏《旗幟図鑑》记录各番组的不同旗指物。大都会艺术博物馆的旗指物条目说明这种标识旗可使用 L 形旗杆固定于胴甲背面。两面旗采用项目的哥布林阵营绿和白色野猪头徽记，前旗遮住约半幅后旗。 [《旗幟図鑑》](https://www.archives.go.jp/exhibition/digital/hatamotogokenin2/contents/55.html) · [大都会艺术博物馆旗指物](https://www.metmuseum.org/art/collection/search/894756)
- 背弓以项目北境猎手的背弓为结构参考。弓腰收在背具旁，弓弦在靠身体的内侧，上下端分别扣住对应的弓梢。
- 非移动姿势位于 `other-poses/SamuraiArcher`。射箭时，原近战造型的长弧刃武士刀插在画面左侧，刀尖和双脚处于同一落地线。

13 张动作帧共用同一张旗面源图。旗帜绕各自的背具挂点向外各倾 1.6°，沿用统一比例，整体位置随动作配准。12 张背弓帧共用一个背弓 PNG。离线合成按后旗、前旗、背弓、人物底图的顺序绘制，身体遮住弓弦中段和旗杆末端。布局文件记录挂点，运行 [合成脚本](components/hatamoto/Compose-Hatamoto.ps1) 可重建离线 PNG。两张近战帧分别带上挑和下劈的剑风。
