# 连环爆炸音效来源

`hammer-blast.wav` 是单次爆响的制作稿，48 kHz 单声道 PCM，时长 0.245 秒。Unity 以相同音频导入 `Crown_Sfx_ChainBlast`，工作台也从该正式资源读取。

- 起音取自项目内 `Crown_UpgradeFirework.ogg`，原声为 rubberduck 的 `fw_01.ogg`，CC0。降速至 0.87 倍后，滤除 130 Hz 以下及 4.45 kHz 以上的频率，尾音在 0.14 至 0.228 秒间淡出。[项目内来源记录](../../../Assets/Resources/Sound/CrownBattleFoley/CrownBattleFoley-License.txt)
- 低频主体取自 Kenney 的 `lowFrequency_explosion_001.ogg`，CC0。升速至 1.21 倍，保留 100 至 610 Hz，并以较低音量混入，0.158 秒时淡出。[项目内许可证](../../../Assets/Resources/BbxCommon/Audio/Library/Sci-fi%20Sounds/License_Sci_fi_Sounds.txt)

混音峰值取满幅的 0.78。工作台每次起爆调用一次短音，按爆炸尺寸调整增益，轻微变化播放速率，对同时播放的爆点做衰减。

## 召唤入场

- 白光沿用游戏征召动画 `Knighthood` 的 `Crown_ActionSurge_FlashCast` 事件。
- `birth-smoke-puff.wav` 为工作台合成的短促烟团声，混合低频气团、带通气流噪声和延迟散开的细风声。48 kHz 单声道 PCM，长 0.53 秒。

## 弓箭脱手试听

三款素材均来自 Freesound 的高质量 MP3 预览，采用 CC0。

- `bow-release-ali.mp3`，Ali_6868 的 [Bow Release (Bow and Arrow)](https://freesound.org/people/Ali_6868/sounds/384915/)。
- `bow-release-lydmakeren.mp3`，Lydmakeren 的 [FX_bow&arrow.wav](https://freesound.org/people/Lydmakeren/sounds/511490/)。
- `bow-release-joedines-first.wav` 是工作台默认脱手声。以 `bow-release-joedines.mp3` 为源，取 0.076 至 0.280 秒，首尾分别淡化 2 和 15 毫秒，导出为 48 kHz、16 位立体声 PCM。 [JoeDinesSound 的 ARROW_SHOOT_SINGLE_03.wav](https://freesound.org/people/JoeDinesSound/sounds/534940/)

上述裁切版作为 Unity 的 `Crown_Sfx_BowRelease` 导入，工作台从同一正式资源导出默认音效。 [Unity 音频文件](../../../Assets/Resources/Crown/Audio/Crown_Sfx_BowRelease.wav)

巨弓射手、食人魔猎手和食人魔巨弩兵的射击绑定 Lydmakeren 短音效，工作台从同一命中动画事件读取正式音频。 [Unity 音频文件](../../../Assets/Resources/Crown/Audio/Crown_Sfx_BowReleaseLydmakeren.mp3)

## 炸弹脱手试听

战火游侠远程攻击的四个网页试听候选使用来源站公开的 MP3 试听版。

- `bomb-release-lasso.mp3` · [Lasso fast whip](https://mixkit.co/free-sound-effects/whip/#:~:text=Lasso%20fast%20whip)，Mixkit 音效免费许可，素材 1513。
- `bomb-release-wind.mp3` · [Throw hard wind woosh](https://mixkit.co/free-sound-effects/woosh/#:~:text=Throw%20hard%20wind%20woosh)，Mixkit 音效免费许可，素材 1488。
- `bomb-release-short.mp3` · mateusboga 的 [Woosh 4](https://freesound.org/people/mateusboga/sounds/614087/)，CC0。现行「短促挥动」使用从此预览解码的正式 WAV 音效。
- `bomb-release-cartoon.mp3` · olver 的 [Slingshot 1](https://freesound.org/people/olver/sounds/513934/)，CC0。

正式 `Crown_Sfx_BombRelease` 从 `Woosh 4` 转为 48 kHz 单声道 PCM。粗壮版 `Crown_Sfx_BombReleaseHeavy` 使用同一音源，以 0.78 倍速重新采样，提升 360 Hz 附近的低频并压低 3 kHz 以上的亮度。两版保持相近响度。工作台从 Unity 同一套资源导出。

## 战锚落地试听

五个候选均来自 Freesound，授权为 CC0。原始公开 MP3 试听文件随工作台存放。

- `anchor-heavy-metal-thud.mp3`，7of9Designs 的 [Heavy Metal Thud on Ground](https://freesound.org/people/7of9Designs/sounds/640204/)。
- `anchor-iron-clang.mp3`，Unstableuranium 的 [Iron Clang.wav](https://freesound.org/people/Unstableuranium/sounds/98867/)。
- `anchor-metal-drop.wav`，Tim_Verberne 的 [Metal Object Dropping 03.wav](https://freesound.org/people/Tim_Verberne/sounds/537758/)。从同名 MP3 的 0.105 至 0.450 秒截取一次落地。
- `anchor-brick-soil.wav`，[Brick on soil.wav](https://freesound.org/people/deleted_user_2104797/sounds/325268/)。从同名 MP3 的 1.450 至 1.730 秒截取一次落地。
- `anchor-chain-drop.mp3`，funkysandwich 的 [metal_chain_drop2](https://freesound.org/people/funkysandwich/sounds/871034/)。

两个截取版以 48 kHz 单声道 PCM 保存，首尾分别淡化 2 和 25 毫秒。

Unity 的正式战锚落地声为 `Crown_Sfx_AnchorImpact`。「重铁砸泥地」直接使用 7of9Designs 的约 0.75 秒公开试听音频，归档在 `ArtSources/Audio/Originals/Crown/Audio/`。工作台默认读取正式命中动画和音频资源。[Unity 音频文件](../../../Assets/Resources/Crown/Audio/Crown_Sfx_AnchorImpact.mp3)

## 火箭食人魔炮声

工作台导出项目内的 CC0 音源 CannonFire.ogg，来源为 Thimras 的 Battle at sea。沿用项目已有的音源登记与许可记录。 [项目音源许可](../../../Assets/Resources/BbxCommon/Audio/Library/Gunshots%20Audio/License_CC0_Gunshots.txt)
