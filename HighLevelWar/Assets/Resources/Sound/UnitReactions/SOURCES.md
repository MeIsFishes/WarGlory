# 单位统一受击音效

轻受击：`Crown_Hit_Light.wav`，来自用户选定的 `03-Hit-Variant-2.wav`，对应 FEXP 社区存档的 `Hit2.ogg`。

重受击：`Crown_Hit_Heavy.wav`，来自用户选定的 `02-Hit-Variant-1.wav`，对应 FEXP 社区存档的 `Hit1.ogg`。

两份正式 WAV 均原样复制，采样、声道和文件内容不变；对应路径与 SHA256 记录在同目录 `audio-manifest.json`。Unity 按短音效解压预载，使用 PCM 导入。

来源：[FEXP Audio/SE](https://github.com/jrconway3/FEXP/tree/master/Audio/SE)。社区来源未逐段标示 GBA 原作归属，未将其标注为已核实的某部原作提取。

原始项目声明 Fire Emblem 属于 Nintendo / INTELLIGENT SYSTEMS；FEXP 自身许可不代表取得原作素材的独立使用许可。保留的来源版权声明见 `FEXP-License.txt`。

受击按轻重规则使用这两份声音，不按材质选择碰撞音效；致死直接使用同一重受击声音。
