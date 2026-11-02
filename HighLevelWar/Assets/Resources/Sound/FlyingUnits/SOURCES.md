# 飞行单位音效来源

下载日期：2026-09-25。

| 文件 | 作者 | 来源页 | 许可 |
| --- | --- | --- | --- |
| Crown_WyvernWingFlap.wav | VishwaJai | https://opengameart.org/content/dragon-flap-0 | CC0；作者明确允许商业使用，署名可选 |
| Crown_LargeWingFlaps.ogg | AntumDeluge；原始拟音 dave.des | https://opengameart.org/content/large-wings-flap | CC0；原包README保留于同目录 |

飞龙素材为重型双翼拟音，原作者提醒低频较强；大翼原素材为三次翼振，源自真实挥动拟音。两者不是8-bit合成音。当前运行短片段通过动画资产的声音事件接入移动与死亡帧位，尚未完成主观听感验收。

许可链接：https://creativecommons.org/publicdomain/zero/1.0/ 。
# 猎鹰叫声与短扇翅衍生片段

- `Crown_FalconCry1.wav`、`Crown_FalconCry2.wav` 来自 [hawk.wav](https://freesound.org/people/UncleSigmund/sounds/42389/)，作者 UncleSigmund，许可 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)，2026-09-25 下载公开 HQ MP3 预览。原录音标注为 hawk（鹰类猛禽），用于游戏猎鹰的受击与死亡表现。
- 两个独立叫声先取原录音27.75–28.60秒及34.15–34.85秒，经单声道、180Hz高通、20ms首尾淡化和峰值0.7处理。2026-09-27在这两份派生源上分别保留0.135011–0.755011秒和0.135011–0.590000秒，即原录音约27.885011–28.505011秒和34.285011–34.740000秒；输出时长分别0.620000秒、0.454989秒，新增5ms淡入/15ms淡出，44.1kHz单声道16-bit PCM。保留一次连贯叫声及衰减，内部振荡不拆成多个叫声；并非同一叫声变调复制。
- `Crown_FeatherWingShort.wav` 取Large Wings Flap原文件0–0.61秒，只保留第一组完整拍翼及衰减，排除后两次翼振；5ms淡入、12ms淡出。
- `Crown_WyvernWingShort.wav` 取Dragon Flap原文件0.02–2.15秒，输出2.13秒；8ms淡入、25ms淡出。保留一次重型拍翼的释放峰与低频自然尾音，未沿用会截断释放的旧0.12–0.82秒区间。
- 两种拍翼均合并单声道，峰值归一至0.7，44.1kHz/16-bit PCM；原始长文件保留追溯。上述4个当前文件已通过Unity重新导入并保留GUID；独立波形、解码样本、边界和SHA256检查通过，但尚未完成主观听感及游戏混音验收。
- 当前SHA256：Cry1 `5f0455fa9ade9109fefdcf5d480c0b8fb067226bb510fcc0a223f6a707230076`；Cry2 `43eac1625f3440bdba40d26a476c642f475a1d807e8f48061686686224ea954f`；FeatherWingShort `80516ee7212363bae893f857ad53adea2948badd36d79910b315381fd8d8a017`；WyvernWingShort `2866de3b51cc905fe7191776c1040f200ab5f4fd862bd805b9a9a0f41f078e22`。
