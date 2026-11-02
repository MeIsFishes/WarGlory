# 配置与反序列化

## 数据层级

运行时 Task 配置以三层结构表达：

- `TaskGroupInfo`：一个完整 Task 图，包含 Context 类型、根节点 id 和所有节点。
- `TaskValueInfo`：单个节点，包含节点类型、字段赋值、条件引用和 Timeline 子项。
- `TaskFieldInfo`：单个字段赋值，包含字段名、值来源和值字符串。

字段来源由 `ETaskFieldValueSource` 表达：

- `Value`：固定值，由导出字符串解析成目标类型。
- `Context`：从 `TaskContextBase` 注册字段读取。
- `Blackboard`：从 Context Blackboard 读取，适合运行时动态值。

## 加载路径

`TaskManager.CreateTask(key, context, run)` 先查缓存：

1. 如果 `m_Tasks` 中已有 key，直接使用缓存的 `TaskBridgeGroupInfo`。
2. 否则通过 `ResourceApi.LoadTextAsset(key)` 读取 JSON。
3. JSON 反序列化为 `TaskGroupInfo`。
4. `TaskGroupInfo` 转换为 `TaskBridgeGroupInfo` 并缓存。

业务也可以通过 `TaskApi.RegisterTask(key, TaskGroupInfo)` 直接注册代码构造出的模板。

## 桥接数据

行为树节点入口最多一条连线，包括全部普通连接点和 Enter/During/Exit 条件引用；根节点不得有入线。`TaskBridgeGroupInfo.FromTaskGroupInfo` 在重排和节点实例分配前拒绝多入口定义，代码注册和 JSON 加载均经过此入口；同步定义检查使用相同规则。多个分支使用相同条件时必须配置不同节点实例。Timeline 根图不套用此行为树限制。

桥接数据用于把编辑器导出的字符串结构转换为更便宜的运行时结构：

- `TaskBridgeGroupInfo`：保存 Context 类型、根节点连续下标、重排字典、节点列表和当前 Task key 的黑板 schema。
- `TaskBridgeValueInfo`：保存节点 `Type`、typeId、普通字段、Blackboard 字段、条件引用和 Timeline 子项。
- `TaskBridgeFieldInfo`：保存字段 int 下标、值来源、可复用的 `TaskBridgeConstValue`，以及首次读取时确定的黑板 key 编号。

节点 id 会被重排为 0 到 n-1 的连续下标，使连接子节点、条件节点和 Timeline 子项时可以直接访问 List。

## 创建节点

CreateTask 的节点创建流程：

1. 校验 Task 模板绑定的 Context 类型是否等于传入 Context 类型。
2. 调用 `context.Init(taskGroupInfo)` 注册 Context 字段。
3. 从 Context 取得当前 Task key schema 的黑板绑定，再遍历 `TaskBridgeValueInfo`，按节点类型从对象池分配 `TaskBase` 子类实例。
4. 写入 `TaskValueInfo`、`TaskContext` 与整图共享的黑板绑定引用。
5. 对普通字段调用 `ReadFieldInfo()`，并把字段标记为已初始化。
6. 初始化 `TaskConnectPoint` 引用。
7. 绑定 Timeline 子项和条件引用。
8. 取得根节点，必要时加入运行队列。

## 字段读值缓存

普通字段在 CreateTask 时读取。第一次读取时会把字符串解析结果写入 `TaskBridgeConstValue`，之后复用同一桥接字段时可以少做解析。

Context 来源字段第一次会把 Context 字段名转换成 int 下标，后续通过 `GetConstValue(index)` 读取。

Blackboard 来源字段在 Task 每次 `Enter()` 时重新读取当前值。首次读取后 `Inited` 也会置为 true，用于跳过初始化分支；值读取仍在独立的来源分支中执行。

## 黑板索引与精确值存储

`TaskManager` 按 Task key 缓存 `TaskBlackboardSchema`。schema 使用 ordinal 字符串 key，第一次遇到 key 时用当前 key 数分配连续编号；之后新增 key 追加在末尾。同一 key 重新注册模板会复用 schema，新模板字段重新缓存编号。schema 与 TaskManager 缓存共同存活。

Context 用一份 key → 实际槽位字典与 `List<BlackboardEntry>` 保存黑板值。`BlackboardEntry` 是由池化 Context 持有和复用的引用槽，写入直接更新槽内容；槽列表保留数量高水位，每次租用的活跃槽数由 key 字典记录。回池后槽的 key、对象引用、数值和标志全部清空，槽对象随 Context 复用。槽中分别记录整数族、浮点/小数族和引用族的存在状态，同名 key 可在三个族中独立保存值。

- 整数族用带标签的 long/ulong 原始值保存；泛型 ulong 及其枚举支持完整无符号范围。
- 浮点/小数族用带标签的 double/decimal 原始值保存；float 可提升为 double，decimal 保持原始精度。
- 引用族保存对象、string、List 和 Dictionary 的引用。
- 同类型存取保留原值；异类型请求仍按对应数值转换处理，超出目标范围时可抛溢出异常。通用数值计算节点仍执行其声明的 double 运算。
- 专用 long/double/object getter 对缺失类型返回 0/null；泛型 getter 严格要求对应类型族已写入，并保留对 null 引用的缺值判断。预留槽没有写入标志，和已写入零值不同。

每个 Context 对每份 schema 缓存 `TaskBlackboardBinding`，只在需要新编号时补充“图内编号 → Context 实际槽位”。同名 key 在不同图中映射到同一个 Context 槽位。不同图的编号 0 可以代表不同 key，各自通过绑定解析。

节点首次读取字段时，将最终槽位存入自身的字段索引 List；后续通过最终槽位直接访问值槽，跳过字符串哈希和图内编号映射。共享桥接字段只保存 Task key 编号，Context 槽位由节点实例缓存。嵌套子图依赖每个节点保存的绑定引用，父图返回后继续使用自己的绑定。

`TaskOnceBlackboardNumber`、`TaskOnceRandomNumber`、`TaskOnceRandomInteger` 和 `TaskNodeLoop` 使用统一的输出 key 缓存。缓存核对 Context、回池版本与当前 key；key 改变时重新绑定，相同时复用最终槽位。现有字符串 getter/setter 继续可用；已有 key 的字符串 setter 经一次字典查找写值，字符串 getter 仍需查找。类型化索引读写属于框架内部能力。

`CopyBlackBoardTo` 按 key 合并已写入的类型族，保留 ulong/decimal 精度和对象引用；预留空槽不作为值复制，自复制直接返回。CSV 注入继续通过统一 setter 写入，格式保持原样。

## CSV 初始黑板注入

需要从配置表为 TaskContext 注入一组初始 Blackboard 值时，统一使用 `TaskBlackboardInjection` 特殊类型，不在业务代码中逐项调用 setter。一个对象完整保存在一个 CSV 单元格中，内层格式为：

```text
Duration,int,8;Speed,double,1.2;Name,string,Missle
```

因为内层含逗号，CSV 文件中的完整字段必须使用双引号包裹：

```csv
"Duration,int,8;Speed,double,1.2;Name,string,Missle"
```

- 每项是 `Key,Type,Value`，多项以 `;` 分隔，Key 不得为空或重复。
- 类型只允许 `bool`、`int`、`long`、`float`、`double`、`string`。bool/整数进入 long 黑板，浮点数进入 double 黑板，string 进入 object 黑板。
- Key 或 string 值中的 `\`、`,`、`;` 分别使用 `\\`、`\,`、`\;` 转义。
- CSV 数据类公开同名 `TaskBlackboardInjection` 属性，并在 `ReadLine()` 中调用 `ParseTaskBlackboardInjectionFromKey`；元数据导出为 `TaskBlackboardInjection` Kind。
- 创建 Context 后调用 `context.ApplyBlackBoardInjection(data)` 一次写入。运行时计算出的值仍可随后通过普通 setter 覆盖。

## 字段类型支持

TaskBase 提供常用读取函数：

- 基础数值：`ReadBool`、`ReadShort`、`ReadInt`、`ReadLong`、`ReadFloat`、`ReadDouble` 等。
- 枚举：`ReadEnum<T>()`。
- 字符串：`ReadString()`。
- 引用或自定义对象：`ReadValue<T>()`。
- 列表：`ReadList<T>()`，常量支持 bool、char、sbyte、byte、short、ushort、int、uint、long、ulong、float、double、decimal、string 和枚举。
- 字典：`ReadDictionary<TKey, TValue>()`。
- 子 Task 连接：`ReadConnectPoint()`。

列表常量使用 `TaskExportCrossVariable.ListElementSplit` 分隔。当前列表常量主要支持基础类型、字符串和枚举；自定义类型列表不适合作为常量解析。

Dictionary 常量不使用列表分隔符，而是在 `TaskFieldInfo.Value` 字符串中嵌入 CrossLibrary `JsonApi.SerializeToString(dictionary)` 生成的完整字典 JSON。JSON 保留 `Default.TypeInfo`、`N, Key` 和 `N, Value` 旧协议结构；运行时由 `ReadDictionary<TKey, TValue>()` 调用 `JsonApi.DeserializeFromString<Dictionary<TKey, TValue>>()` 还原并缓存。Dictionary 的键和值只应使用 JsonApi 能稳定转换的基础类型、字符串或枚举，不应嵌套自定义类对象。编辑器侧必须检查泛型类型信息、连续完整的键值条目，以及按声明类型转换后的键唯一性；仅结构完整的早期 `%||%` 键值交替数据允许迁移。旧 JsonApi 把字符串字面量 `"null"` 解释为空引用，而 `Dictionary` 不允许空键，因此 string 键和值均不得使用该字面量。

## 修改风险

- 修改 Task 字段名会影响旧 Task 配置读取。
- 修改 Context 字段名会影响从 Context 来源取值的配置。
- 改动桥接结构、节点 id 重排或 `TaskBridgeFieldInfo.Inited` 行为，会影响运行时性能和旧配置兼容。
- 改动 Blackboard 读入时机，会影响依赖动态参数的节点。
- 改动黑板 schema 编号、节点最终槽位缓存或绑定池回收时，要覆盖多 Context 不同写入顺序、父子图共享同名 key、延迟首次执行分支、模板重注册与循环重入。
- 修改槽位类型与转换分派时，要覆盖 long/ulong 边界、decimal 精度、缺值与零值、同名三类型族和精确复制。缓存索引只在对应 Context 租用期内使用。
- 修改 `TaskBlackboardInjection` 的类型名、分隔符或转义规则会同时影响 Unity CSV、BbxEditor 校验和既有数据。
