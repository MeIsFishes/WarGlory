# 投射物表现 Task 图集

## 1. Task图集概览

入口图：CrownProjectileStyle

配置位于 `Assets/Resources/Crown/Task/CrownProjectileStyle.json`，绑定 `HighLevelWar.TaskContextCrownAnimationEvent`。图根据已结算伤害是否高于该次伤害区间中点，返回一份投射物资源、尺寸、速度和弧高。没有有效伤害抽样或恰好等于中点时使用普通分支。图同步结束，不结算伤害、不消耗战斗随机数、不推进动画时钟。

`CrownProjectileStyles.Resolve` 由投射物准备入口调用，Task key 和样式参数来自动画资产的 `ActionSettings.ProjectileTaskKey/ProjectileTaskParameters`。当前正式投射动作均配置独立的 `CrownProjectileStyle` Task；代码中的未配置固定参数分支不再被正式投射动作使用。普通无光束治疗不准备飞行，光束治疗沿既有光束规则准备。

当前调用方覆盖正式单位与技能的全部投射动作，包括主副武器、瞭望塔外观、哥布林投射与法术、萨满连接法术及威尔各级回旋锤。新增接入的动作在Normal、Strong两分支填入相同的原图片、尺寸、速度与弧高，保持原飞行规则；此前已有Task的动作保留原轻重分支与端点解参数。动画时长只决定发射时刻，不缩放投射物速度或固定飞行时间。

Task同步提交唯一样式和可选端点弹道解后结束，`CrownProjectileSystem`沿原池化飞行对象和演出时钟推进，不将飞行对象的长期生命周期放入TaskContext。命中时刻为动作发射累计时间加实际飞行时间，回旋、光束与散射继续沿原规则消费同一结果；声音与受击从实际抵达后开始。

重力模式以H=max(y0,y1)+ArcHeight为基准弧顶，vy0=sqrt(2g(H-y0))，T0=(vy0+sqrt(2g(H-y1)))/g。时间倍率上下界均为1时沿用原vy0、T0；其他情况按现有端点数值和CombatEvent稳定字段哈希采样s∈[Min,Max]，T=T0*s，反推vy=(y1-y0)/T+g*T/2、vx=(x1-x0)/T。倍率须有限且1<=Min<=Max，端点和结果须有限且T>0。Gravity固定，各石初速度和实际弧顶可以不同。唯一输出包含HasBallisticTrajectory、Velocity=(vx,vy)、Acceleration=(0,-g)、FlightSeconds=T。表现系统使用p=p0+vt+0.5at²推进，Task在准备时结束。散射共用释放时刻，每颗石子使用自己的解；散射通用规则将资产尺寸22缩小到11。

同端点同基准弧高下T0与sqrt(g)成反比，当前g=12.5相对此前g=2缩短为0.4倍，再乘1～1.25，得到原飞行时间的40%～50%。同高端点飞行0.97980～1.22474秒，vy=6.12372～7.65466格/秒；水平速度为原来的2～2.5倍。此区间是物理端点解的倍率，非固定飞行秒数。稳定采样不改变战斗RandomState，重复准备不重采样。

## 2. 入口图与关联图

### 入口图：CrownProjectileStyle

- json 路径：`Assets/Resources/Crown/Task/CrownProjectileStyle.json`。
- 驱动类型：行为树。
- 图内职责：在 Strong、Default 两份样式中选择并提交唯一输出。
- 节点摘要：Root（TaskBtRoot）进入 Select（TaskNodeSelector）；Strong（TaskOnceCrownProjectileStyle）有两个独立 Enter 条件 HasRoll、AboveMidpoint（TaskConditionCompare）；两者均成立时输出 Strong，否则 Default（TaskOnceCrownProjectileStyle）输出 Normal。
- 字段来源摘要：HasRoll 比较 `Crown.Projectile.HasDamageRoll` 与常量真值；AboveMidpoint 比较 `Crown.Projectile.DamageRoll` 是否大于 `Crown.Projectile.DamageMidpoint`。输出节点的 SpriteKey、Speed、Size、ArcHeight、Gravity、FlightTimeScaleMin、FlightTimeScaleMax 分别读取 `Crown.Projectile.Strong.*` 或 `Crown.Projectile.Normal.*`。调用端先为两分支Gravity注入0、两倍率注入1，兼容未配置新键的资产。弹道端点读取Context.ProjectileStart/ProjectileEnd，并要求HasProjectileEndpoints；调用端根据发射配准和已提交落点提供，资产不能替换。
- Blackboard来源摘要：样式键由源动画资产的类型化参数注入；HasDamageRoll、DamageRoll、DamageMidpoint、HpLoss、ShieldLoss、HeavyAttack 由调用端随后从已结算事件写入，资产不能覆盖这些事实。HpLoss 不替代 DamageRoll，避免过量伤害截断影响样式。
- 可能打开的关联图：无。调用端拷贝 Context 输出，再回收 Context；飞行系统继续使用原事件时钟。
