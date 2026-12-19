# 混沌之球选定音效归档

正式运行音频位于`Assets/Resources/Sound/RubberduckWaterSlime/ChaosOrb/`，三个资源键为`Crown_ChaosOrb_ExistLoop`、`Crown_ChaosOrb_Inject`、`Crown_ChaosOrb_Burst`，分别来自用户选定的A2L、B1L、C6LLL。

## 音量

相对听选文件的PCM振幅，存在乘0.8，注入和爆裂各乘1.5，倍率已写入最终WAV，不应在后续播放时再次叠乘。处理没有额外归一化、限幅或改动时长，逐采样量化误差最多半个16位PCM单位。源试听页的三个选中项具有相同播放器增益，因此本次调整保留其相互音量关系；浏览器统一主音量不作为资产制作参数。

## 源文件和处理

- `Selected/`：仅保留三份听选通过、尚未施加本次音量倍率的WAV，是最终导出的直接制作源。
- `Originals/`：四份必要原始OGG及其WAV解码副本：loop_bubbles_1、bubble_01、bubble_03、slime_08。不存在未选声音或旧候选混入运行目录。
- `manifest.json`：来源、听选编号、源/输出SHA、声道/采样率/时长、音量倍率、峰值/RMS与制作参数。爆裂最后一步实际降调为6半音、累计12半音，以结构化DSP记录为准；旧试听文字曾未随参数更新，已在归档记录澄清。
- `Sources/`：原始网页许可声明和历史滤波算法参考。算法参考不是当前导出入口。
- 在项目根目录执行`node ArtSources/Audio/ChaosOrb/export-selected.cjs`，从Selected重新生成正式WAV；应在编辑器停止时执行，再通过正式Editor导入/资源索引流程更新Importer。此脚本不产生新候选，也不依赖AutoDoc/Temp。

## 来源与许可

作者rubberduck，来源[40 CC0 water / splash / slime SFX](https://opengameart.org/content/40-cc0-water-splash-slime-sfx)。来源页标注CC0，2026-11-08获取并核对；许可为[CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/)，允许商用和修改，无强制署名。源页面完整快照保存在Sources；运行目录亦有唯一命名的来源说明。

三个键已接入混沌球表现：五级 Loop 动画的 CompanionTaskKey 执行 CrownChaosOrbCompanion 循环播放存在声，InteractionTaskKey 执行 CrownChaosOrbInject 播放一次注入声；五级 Burst 动画的 CompanionTaskKey 执行 CrownChaosOrbBurstCompanion。声音句柄由独立表现实例持有并在销毁时停止，原球销毁后才建立爆炸实例。Task 的局部音量基于已烘焙素材，不重复施加上述增益。资源证据为unity-import-verification.txt、resource-key-verification.txt及archive-verification.json；Task与生命周期验证见ArtSources/Audio/ChaosOrb/task-audio-verification.txt（编辑模式请求捕获，未进入游戏试听）。
