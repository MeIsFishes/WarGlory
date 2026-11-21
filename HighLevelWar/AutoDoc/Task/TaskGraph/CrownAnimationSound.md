# 动画通用音效事件

## 1. Task图集概览

入口图：CrownAnimationSound。

配置为`Assets/Resources/Crown/Task/CrownAnimationSound.json`，绑定TaskContextCrownAnimationEvent。统一轻重受击、其他动画中的脚步、马蹄、魔法和治疗声音共享此模板。单位致死直接复用Hit重受击序列及其声音，不存在独立死亡序列或音频覆盖。同步提交一次音效请求后成功结束，播放句柄由棋盘表现管理。

## 2. 入口图与关联图

### 入口图：CrownAnimationSound

- 驱动类型：行为树。
- 节点摘要：Root（TaskBtRoot）调用Play（BbxCommon.TaskOnceFrameAnimationSound），复用底层音效节点。
- 字段来源摘要：Play.Key读取Blackboard Audio.Key；Play.Volume读取Blackboard Audio.Volume。
- 播放选项来源：Loop、Pitch、PanStereo、Priority、GroupKey、ConcurrencyKey、MaxConcurrent 和 ConcurrencyVolumeFalloff 为图内常量，经可选扩展音频输出提交给 AudioApi；旧黑板无需补充字段。
- Blackboard来源摘要：CrownAnimationData.Sequence.Events[].Parameters通过TaskBlackboardInjection写入；RandomStrings可覆盖Audio.Key为随机候选，不需要为每个音效建图。攻击声音同样配置在发射姿态的帧事件中；手枪骑兵手枪攻击使用CrownAnimationSound，Audio.Key为Crown_PistolShot_Single。
- 关联图：无。受击声音由各资产的事件参数及随机候选配置；通常注入 Crown_Hit_Light 或 Crown_Hit_Heavy，臼炮使用木质撞击变体；致死选择同一重受击资产并执行相同事件。

