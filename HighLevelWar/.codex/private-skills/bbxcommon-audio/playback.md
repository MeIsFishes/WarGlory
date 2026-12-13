# 播放与生命周期

在新增或修改音频播放代码前，读取实际接口：

- `Assets/Scripts/BbxCommon/Api/AudioApi.cs`
- `Assets/Scripts/BbxCommon/AudioManager/AudioPlayOptions.cs`
- `Assets/Scripts/BbxCommon/AudioManager/AudioHandle.cs`
- `Assets/Scripts/BbxCommon/Api/ResourceApi.cs`

## 基础播放

`AudioApi` 是运行时播放入口。编辑模式下，`Play` 与 `SetBgm` 返回无效句柄，`Prewarm` 不执行，不创建 AudioManager 或 AudioSource，也不发起资源加载。编辑器动画事件验证应捕获事件参数；不能以编辑模式调用成功作为声音实际播放的证据。

简单单次音效直接传资源键；需要初始音量时使用音量重载：

```csharp
AudioHandle handle = AudioApi.Play("ImpactWood001");
AudioHandle quietHandle = AudioApi.Play("MissileFlight001", 0.35f);
```

需要更多控制时，必须从 `AudioPlayOptions.Default` 开始。不要用 `new AudioPlayOptions()` 代替默认值，否则结构体字段会从零开始，语义不同。

```csharp
var options = AudioPlayOptions.Default;
options.Volume = 0.6f;
options.Pitch = 1.05f;
options.PanStereo = 0.2f;
options.Loop = false;
options.Priority = 96;
options.GroupKey = "Combat";

AudioHandle handle = AudioApi.Play("ImpactWood001", options);
if (!handle.IsValid)
{
    // 请求因空键、编辑模式或总声部上限被拒绝；不要继续操作该句柄。
}
```

参数语义：

- `Volume` 建议在 0～1 之间。运行中可用 `AudioApi.SetVolume` 修改，传入包含用户音量设置的最终增益。
- `Pitch`：播放速度和音高；当前底层规范化到 -3～3，非正值会回退为 1。通常使用小范围随机变化，避免夸张失真。
- `PanStereo`：-1～1；运行中可用 `AudioApi.SetPanStereo` 修改。
- `Loop`：是否循环。循环声音必须保存句柄或分组，并定义停止时机。
- `Priority`：0 最重要，256 最不重要。底层声部达到硬上限时，低重要度且较早的声音可能被更重要的新声音替换。
- `GroupKey` 用于生命周期和业务域分组，供 `StopGroup` 统一停止。
- `ConcurrencyKey`、`MaxConcurrent` 和 `ConcurrencyVolumeFalloff` 是旧版兼容字段。当前驱动忽略这三个字段。

## 高频叠音

高频声音应设置稳定的 `GroupKey`。需要同类并发限制或音量衰减时，由调用作用域跟踪有效句柄，使用 `AudioApi.IsPlaying` 清理已结束的请求，按当前声部数控制音量。

不要只依赖底层 64 声部硬上限；业务系统可以设置更低的总声部限制。连续事件还可组合以下手段：

- 为同类事件准备少量变体，随机选键或轻微改变 `Pitch`。
- 对不重要的密集命中声降低优先级和音量。
- 对长循环使用每个所有者唯一句柄，避免同一实体重复启动。
- 若 `Play` 返回无效句柄，直接跳过登记，不把它加入活动声音表。

## 循环与 BGM

```csharp
private AudioHandle m_BgmHandle;

void StartBgm()
{
    AudioApi.StopGroup("BGM");

    var options = AudioPlayOptions.Default;
    options.Volume = 0.55f;
    options.Loop = true;
    options.Priority = 32;
    options.GroupKey = "BGM";
    m_BgmHandle = AudioApi.Play("BgmWaiting8BitClear", options);
}

void StopBgm()
{
    AudioApi.Stop(m_BgmHandle);
    m_BgmHandle = default;
}
```

示例中先停止旧组再播放新曲。如需跨曲淡化，使用 `AudioApi.SetBgm`。对象销毁、Stage 卸载、战斗结束或实体回收时调用 `Stop(handle)`；同域全部结束时调用 `StopGroup(groupKey)`。

`AudioHandle.IsValid` 只表示播放请求已被底层接受，不表示异步资源已经加载完成。请求加载期间调用 `Stop` 是安全的；不要直接持有或销毁底层 `AudioSource`。

## 加载与预热

- `AudioApi.Play` 已自动调用 `ResourceApi.LoadAudio`，一般不需要预加载 `AudioClip`。
- 明确需要复用 `AudioClip` 的非播放逻辑才调用 `await ResourceApi.LoadAudio(key)`，并处理 `null`。
- 预计短时间爆发大量声音时，在对应 Stage 初始化阶段调用 `AudioApi.Prewarm(count)`，减少运行时创建；不要每帧调用。
- Resources 音频由 Unity 加载；Mods 目录音频异步解码，当前支持 OGG、WAV、MP3、AIF/AIFF。

## 静态核对

完成后检查所有循环播放都有对应停止路径，所有资源键不含目录和扩展名，高频事件均有并发策略，音量在 0～1 范围内。除非用户要求，不以进入游戏作为默认验证步骤。
