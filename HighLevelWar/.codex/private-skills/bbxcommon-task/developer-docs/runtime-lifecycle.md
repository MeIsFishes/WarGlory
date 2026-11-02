# 运行时生命周期

## 入口

业务侧通过 `TaskApi.RunTask()` 或 `TaskBase.Run()` 把 Task 加入运行队列；`TaskApi.CreateTask()` 只创建图，不自动入队。

内部入口是 `TaskManager`：

- `NewEnterTasks`：当帧新加入、尚未 Enter 的 Task。
- `RunningTasks`：已经进入并持续运行的 Task。
- `m_Tasks`：按 key 缓存的 Task 桥接模板。

业务代码不直接访问 `TaskManager`。

## 作用域持有的事件图

`TaskApi.AttachTask(key, context)` 同步进入并初始化事件驱动图，要求图保持 Running，不加入帧队列；调用方持有根图，在作用域结束、Context回收前调用 `TaskApi.DetachTask(task)` 退出并归还整图。挂载失败由入口清理，Context仍由调用方回收。该入口适合单位被动监听，不驱动时间等待或演出，不替代 RunTask 与 RunImmediate。

可选参数`allowCompleted=true`允许一次性初始化图同步Succeeded，此时立即退出回池并返回null；失败仍抛错，默认false保持原契约。返回null只代表图已完成，技能身份与初始化去重记录仍由调用方持有，Context也由调用方管理。

## 调用方时钟作用域

`TaskApi.CreateScopedTask(key, context)` 沿相同配置加载与反序列化入口创建图，同步执行 Enter 和 Update(0)，返回 `TaskExecutionScope`。它不加入 TaskSystem 帧队列；调用方通过 `Tick(deltaTime)` 驱动，时间步必须是有限非负数。`State` 保存运行结果，成功或失败后后续 Tick 只返回结果。

作用域结束或中断时调用 `Dispose()`，由框架执行 Exit 并在 finally 回收整图；Context 仍归调用方，必须在图释放之后回池。此入口不发送全局帧队列的 OnFinished 通知，调用方读取 State 或 Tick 返回值。初始化失败也清理已创建图。

作用域句柄不回池，保证多次 Dispose 幂等且不会误伤后来分配的图；图节点与业务 Context 仍走现有对象池。业务代码不直接访问 TaskBase.Enter/Update/Exit 或 TaskManager，不另建全局播放器。事件监听使用 AttachTask，需要自主暂停的时间驱动图使用 CreateScopedTask。

## 即时决策树

`TaskApi.RunImmediate(key, context)` 用于必须在本次调用返回结果的有限、同步决策树。通过相同配置与反序列化入口创建节点，只接受 Root、Selector、Sequence、条件和一次性节点；持续、循环及其它驱动类型在创建前拒绝。一次性节点不得开启异步任务。该入口不加入帧队列，由框架执行一次 Enter/Update(0)/Exit 并在 finally 回收整图；调用方仍负责 Context。它不触发外部 OnFinished 回调，结果从返回状态及 Context 取得。一般演出和持续行为仍使用 RunTask。

## GameEngine 注册 TaskSystem（帧驱动）

GameEngine 内部 Stage 会调用：

```csharp
stage.AddGameEngineLateUpdateSystem<TaskSystem>();
```

因此 TaskSystem 运行在 GameEngine late update 侧。业务 Stage 不需要自己注册 `TaskSystem`。

## 每帧驱动顺序

`TaskSystem.OnSystemUpdate()` 的核心顺序是：

1. 遍历 `NewEnterTasks`，按加入顺序调用 `task.Enter()`。
2. 把这些 Task 加入 `RunningTasks`，状态标记为 `NewEnter`。
3. 遍历 `RunningTasks`：
   - `NewEnter` 首帧调用 `task.Update(0)`。
   - 后续帧调用 `task.Update(TimeApi.DeltaTime)`。
4. 记录本帧返回 `Succeeded` 或 `Failed` 的 Task 下标。
5. 对结束 Task 按加入顺序调用 `Exit()`。
6. 对结束 Task 按加入顺序调用 `OnFinished`。
7. 将结束根 Task 及其本次配置图创建的全部子节点回收到各自对象池，并从 `RunningTasks` 移除。

## TaskBase 内部生命周期

`TaskBase.Enter()`：

1. 状态置为 `Running`。
2. 逐个执行 EnterCondition。任一失败则当前 Task 失败，且不执行 `OnEnter()`。
3. 对普通 Condition 执行 `Enter()`。
4. 读取 Blackboard 来源字段。Blackboard 可能在运行期间变化，所以每次进入都重新读。
5. 调用业务重写的 `OnEnter()`。

`TaskBase.Update(deltaTime)`：

1. 如果已成功或失败，直接返回当前状态。
2. 逐个更新 Condition。任一失败则当前 Task 失败。
3. 逐个更新 ExitCondition。任一成功则当前 Task 成功。
4. 调用业务重写的 `OnUpdate(deltaTime)`。

`TaskBase.Exit()`：

1. 退出 Condition 和 ExitCondition。
2. 根据状态调用 `OnSucceeded()` 或 `OnFailed()`。
3. 调用业务重写的 `OnExit()`。

## 回池

Task 结束后，`TaskSystem` 会对根 Task 调用 `CollectToPool()`。根节点持有本次配置图反序列化产生的节点集合，回收根节点时会先把其余节点逐个归还对应类型对象池，再回收节点集合与根节点自身；无效根节点配置也会回收已经创建的全部节点。

根节点持有的节点集合是配置图节点的唯一回收所有者。Condition 连接点、驱动节点连接点和 Timeline 条目只保存运行时引用，清理时只能清空引用，不能再次对节点调用 `CollectToPool()`；否则同一节点会重复进入对象池，并可能被后续并行 Task 图同时分配。

驱动节点回池时保留 `TaskConnectPoint` 对象本身，只清空其中的节点引用和临时 id；再次反序列化时复用该连接点。即使配置没有导出任何子节点引用，空 Sequence、Selector 等驱动节点从对象池再次分配后也必须持有有效的空连接点，不能依赖字段反序列化回调重新创建它。

`TaskBase.OnCollect()` 会：

- 回收根节点持有的其余 Task 图节点与节点集合。
- 重置 EnterCondition、Condition、ExitCondition 连接点。
- 清空 `TaskValueInfo`、`TaskContext`、`OnFinished`、`SourceTaskKey`。
- 清空本图黑板绑定引用和字段最终槽位缓存，保留索引 List 的容量。
- 调用业务重写的 `OnTaskCollect()`。

通用对象池会记录实例是否已经在池中。重复调用 `CollectToPool()` 时不会再次执行回收钩子或加入新的池槽，并在 Editor 下输出警告；该保护用于阻止实例别名扩散，但不能代替 Task 图的单一回收所有权。

修改 Task 回收链路后至少检查：两张使用同类节点的 Task 图并行运行时实例互不相同；其中一张图结束后，另一张图仍继续更新；Condition、Timeline 和无效根配置路径均不会产生重复回收警告。

业务节点必须在 `OnTaskCollect()`、`OnConditionCollect()` 或 `OnContextCollect()` 中清理：

- public 字段。
- `List`、`Dictionary`、`HashSet` 等集合。
- 缓存的 Entity、GameObject、Component、Controller。
- 事件、委托和对象池对象。

## Context 生命周期边界

`TaskManager.CreateTask()` 会把同一个 Context 绑定到生成出的节点上，但 Task 结束时只回收 Task 节点，不自动回收外部创建的 Context。

业务侧应明确 Context 回收归属：

- 如果 Context 只服务一次 Task，通常在 `OnFinished` 后回收。
- 如果 Context 由上层流程复用，应由上层流程在结束时回收。
- 如果 Context 持有对象池对象或集合，必须保证最终调用 `CollectToPool()`。

黑板槽与图绑定也由 Context 持有。Context 回池时先执行 `OnContextCollect()`，随后在 finally 中清理黑板：逐个清空本次活跃值槽的 key、对象引用、数值和存在标志，槽对象及 List 高水位随 Context 复用；清空绑定对象并归还 SimplePool；清空实例字典并递增黑板版本。集合容量继续复用，Task key 级 schema 保留在 TaskManager 的模板缓存中。

节点中的通用输出 key 缓存会记录 Context 与黑板版本，并在节点回池时重置。Context 应在使用它的全部节点结束后回收；图结束不会替调用方提前回收 Context。跨图共享和并行图分别持有自己的节点绑定引用，槽值只属于实际 Context。
