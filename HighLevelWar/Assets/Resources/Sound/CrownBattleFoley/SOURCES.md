# 战场拟音来源

马蹄 `Crown_HorseHoof.ogg` 来自EZduzziteh的 [Horse trotting / Trot.ogg](https://opengameart.org/content/horse-trotting)，CC0。当前保留原录音2.29–2.36秒的一次蹄击，即旧派生文件的0.29–0.36秒；48000Hz单声道，时长0.07秒，4ms淡入、7ms淡出。保留现有源中的主瞬态及主要衰减，不能声称恢复原录音截点之外的尾声。

马嘶 `Crown_HorseWhinny.ogg` 来自Joseph SARDIN / BigSoundBank的 [Horse neighing #4](https://bigsoundbank.com/horse-neighing-4-s1541.html)，[CC0许可说明](https://bigsoundbank.com/licenses.html)。当前截取原下载OGG的0.085–1.100秒，48000Hz单声道、1.015秒，5ms淡入、10ms淡出，并做幅度控制以避免Vorbis重建过冲；保留完整连贯嘶鸣及其内部振荡尾音。

烟花 `Crown_UpgradeFirework.ogg` 的来源及处理沿用[同目录许可证](CrownBattleFoley-License.txt)，本次未修改。

上述马蹄、马嘶于2026-09-27重新导入，资源键与GUID保持。当前文件及原源SHA256见同目录许可证。独立波形、解码样本和边界检查通过，未进行主观试听或游戏混音验收。音效以单次事件播放，动画结束不应代替音效自然尾音的完成。

动作如潮的「闪光施法」Crown_ActionSurge_FlashCast.wav 来自 SpritePilot 的 [Spell cast](https://spritepilot.com/free-game-assets/sound-effects/magic#spell-cast)，CC0。沿用选定试听版本的起音与包络，转换为 48 kHz 单声道 PCM，时长 1.220 秒。

英雄升阶的「短施法音」Crown_HeroLevelUp_ShortCast.wav 来自 Bastianhallo 的 [Magic spell](https://freesound.org/people/Bastianhallo/sounds/682635/)，CC0。沿用选定试听版本的起音与包络，转换为 48 kHz 双声道 PCM，时长 0.857 秒。

寒冰护体的「霜盾展开」使用 spookymodem 的 Magic Shield。游戏音频 Crown_Sophia_Ward.wav 截取原录音约 1.145 至 1.410 秒，调整音量并淡入淡出。[原作](https://opengameart.org/content/magic-shield) · [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/)

月圆之夜的 `Crown_WolfHowl.wav` 采用 beautifuldaymonster1968 录制的影视拟声 [THE CLASSIC WOLF TV HOWL.wav](https://freesound.org/people/beautifuldaymonster1968/sounds/640986/)，以 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 发布。取自 Freesound 高质量 Ogg 预览，截取 4.80–13.50 秒的完整单声长啸，保留中间持续音和尾部混响。成品 8.70 秒，48 kHz 单声道 16 位 PCM，全段 RMS −23.2 dBFS，峰值 −6.51 dBFS。

上等佳肴的 `Crown_CookSizzle.wav` 为原创程序拟音。分频噪声叠加独立的油脂爆点、铁锅短共鸣和离锅气声，无外部采样。采用 48 kHz 单声道 16 位 PCM，时长 2 秒。首帧播放一次，底声持续覆盖两轮颠锅，末尾渐弱。收声后静置 0.5 秒，抛出时复用市场摊主的 `Crown_Sfx_BombRelease.wav`，治疗雨开始时复用 `Crown_Sfx_Heal.wav`，均位于 `Assets/Resources/Crown/Audio/`。

月圆之夜的 `Crown_MoonRise.wav`（9.5 秒）和 `Crown_MoonFall.wav`（7.5 秒）沿用上面的 CC0 长啸，分别保留完整原声和降调后的持续段，叠加合成寒风、低鸣及混响。月落尾部的呼气取自 _stubb 的 [Breathe 2](https://freesound.org/people/_stubb/sounds/389651/)，2026-12-13 获取 Freesound 高质量 MP3 预览，滤波、降调并添加短混响。[CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 允许修改及商用，无强制署名要求。

单位的 `Crown_MoonFur.wav` 和 `Crown_MoonShed.wav` 为合成的毛发翻动与消散声，以带通噪声、短颗粒、扫频及渐弱尾音制作。各 3 秒，单声道，随单位独立定位。两段全局混音为立体声，均不含毛发声。四段为 48 kHz、16 位 PCM。
