---
name: task-workflow
description: Task 图设计、节点开发与配置转换的统一入口。
---

# Task 工作流

当用户要求设计、创建、修改、接入或部署 Task 时，主代理使用本 skill 作为流程入口。Task 图设计、代码确认、节点实现、配置转换和文档维护都由主代理推进；不要把 `task_checker` 当作 Task 图集设计或实现入口，它只用于准备新增节点前的方案检查。

本 skill 是 Task 开发的唯一流程入口，只规定主流程、责任边界和子流程读取条件。具体设计格式、配置格式与转换脚本用法进入对应子文档后按其说明执行，不在这里重复展开。

## 1. 子流程与相关知识索引

根据传入的需求按条件阅读，不要在每次 Task 任务中无差别加载全部子文档：

- [Task 图设计子流程](task-graph-design.md)：设计、创建或调整 Task 图集时读取，用于判断图拆分、选择 Timeline/行为树并记录缺失节点规格。
- [Task 配置子流程](task-setting-config.md)：创建或修改 `.task.setting`，或执行正向/反向转换时读取；该子流程会继续按图类型要求读取行为树或 Timeline 配置文档。
- `task-doc-writer`：`.codex/private-skills/task-doc-writer/SKILL.md`，用于维护 Task 节点、TaskContext、Task 图集和通用子图文档。
- `bbxcommon-task`：`.codex/private-skills/bbxcommon-task/SKILL.md`，用于了解 Task 节点代码模板、生命周期和底层 Task 使用方式。

## 2. 允许范围

行为树必须为单入口树：每个节点（包括 Condition）的入口端最多连接一条线，根节点不得有入线。禁止多个父节点、不同条件端口或同一端口重复引用同一个节点实例。相同条件需要在多个分支使用时，为各分支分别配置独立节点，复用节点类型和字段值，不共用节点实例。不得以运行时可以执行或校验放行为理由保留多入口图；连线程序必须拒绝第二条入线，正向和反向转译工具必须在写出任何产物前报错。此规则适用于行为树，不改变 Timeline 的调度规则。

读代码时，如果发现 Task 节点、Context、Task 图配置或运行入口的代码事实与现有文档不符，可以即时修正文档。文档修正仍要遵循 `task-doc-writer` 的格式，并只修正能从代码、配置或本次修改确认的事实。

## 3. 设计并实现 Task 图集流程

将以下条目加入当前任务检查清单，供结束审计逐项复核；不以清单限制实际执行顺序：

1. 读取本 skill 的索引中必要的 Task 子流程、相关 skill 和正式文档，确认当前任务涉及的 Task 图集和 Context。
2. 明确本次需求对应哪些 Task 图集；为每个图集确定入口 Task 图、绑定 `TaskContext`、调用来源和配置目录。

随后对于每一个 Task 图集，把以下要求作为子检查项；实际工作按配置依赖组织，不因编号逐项暂停：

1. 如果修改已有 Task 图，先用 .bat 文件把配置文件反向转为 `.task.setting`；如果是新建 Task 图，则先确定目标 Task key 和输出路径。
2. 按 [Task 图设计子流程](task-graph-design.md) 设计 Task 图集方案，并把方案输出到 `AutoDoc/Temp/`。设计时需要能说明每张图的类型、节点、结构或时间项、字段赋值和跨图调用。
3. 如果发现有游戏逻辑端暂未支持的功能，则回到游戏逻辑端支持该项功能。如果该逻辑功能较复杂，则须按照 `project-state-preflight` 的流程进行完整实现。
4. 如果准备新增或修改 Task 节点，先启动 `task_checker` 进行方案检查。子代理返回后不要盲目采用其方案；主代理结合职责边界、合理性、可读性、复用性和维护成本做最终决定。
5. 如设计发现现有节点、Context、条件或持续节点仍不足，先记录缺失规格，再按 `bbxcommon-task` 的模板补代码，并按 `task-doc-writer` 更新对应正式文档。
6. 如果实际设计中还有缺漏，则重复步骤 2-5，直到设计方案完整且可行。
7. 将设计方案按 [Task 配置子流程](task-setting-config.md) 转写或修改为 `.task.setting`，并执行该子流程规定的转换与校验。
8. 按 `task-doc-writer` 更新 Task 图集、Task 节点、TaskContext、通用子图和相关索引文档。

## 4. 只修改或新增 Task 节点流程

当需求只涉及修改或新增 Task 节点，不需要设计或调整 Task 图集时，将以下条目加入当前任务检查清单，供结束审计逐项复核：

1. 读取 `bbxcommon-task` 中对应的 Task 节点代码模板和生命周期说明，确认应继承 `TaskBase`、`TaskOnceBase`、`TaskDurationBase` 还是 `TaskConditionBase`。
2. 编写或修改 Task 节点代码，并在代码事实与现有节点文档不一致时同步修正文档。
3. 按 `task-doc-writer` 为该 Task 节点新增或更新正式文档，并维护 Task 节点总文档。
