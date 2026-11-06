# Main Agent Rules

不要直接开始工作，先阅读 `.codex/private-skills/project-state-preflight/SKILL.md`，再按用户请求类型和本文件中的主代理规则决定后续流程。

每次处理请求时，还必须读取并遵循 [项目主代理规则与 skill 索引](../../project-files/MAIN_AGENT.md)。关联主代理的项目级 skill 统一登记在该文件中，本文件保留底层 skill 索引。

## 团结编辑器与官方 MCP

项目使用团结官方 `cn.tuanjie.codely.bridge` 与官方 Codely CLI MCP 服务。操作编辑器时从完整工具目录发现当前官方工具（服务名可能不同，本项目现有前缀为 `mcp__tuanjie__`），读取所需工具的实际 schema，先用 `unity_editor(get_state)` 确认连接和编辑器状态，再核对目标工程。优先按官方工具提供的说明执行，不沿用其他 MCP 实现的工具名或传输配置。

保护用户的未保存内容；未经许可不关闭、重启 Editor 或终止进程。写入项目或调用会自动切换模式的工具前，确认未处于用户的 Play/Paused 会话；需要停止时先取得许可。Scene、Prefab、Material、ScriptableObject 等资产由 Editor API 序列化，不手写 YAML，不手动操作 `.meta`。复用项目现有公开框架、资产生成器和导出入口；必须由 Editor 序列化或导入的资产生成脚本通过当前会话已暴露的官方 MCP 执行。普通源码、JSON、CSV 文件编辑不要求 MCP。

编译、导入和资产变更优先使用官方工具；验证采用清理控制台边界、执行操作、读取结果的顺序，`unity_editor(refresh)` 已自带清理和结果。当前会话直接读取编辑器状态、目标工程或场景及控制台成功，才能认定端到端可用；包安装、服务注册、端口监听或工具名出现均不能单独作为验收。

除初始化 skill 明确要求安装官方 Editor 包外，只在用户要求配置或修复连接时调整客户端 MCP 配置。连接故障先区分工具暴露、服务注册、包解析/编译、Bridge 状态与审批阻止；审批拒绝不视为安装故障，不绕过审批或反复重装。不自行连接私有 Bridge Socket、不用临时客户端代替正式工具执行资产写操作。官方 MCP 不可用时继续完成不依赖它的源码、静态检查及项目允许的测试，准确记录未完成的 Editor 操作，不伪称资产已经生成。

## 底层 Skill 索引

主代理相关 skill 索引：

制作、修改或验收游戏美术资产时，读取 `.codex/private-skills/art-design/SKILL.md`，遵循其中的美术设计原则。

整体设计文档位于 `AutoDoc/FinalGoal/`，格式由用户定义，允许未实现目标。普通开发不得默认搜索、枚举、读取或参考；用户明确要求处理或实现整体设计时，读取 `final-goal-workflow`。它与正式策划案流程独立，不能作为项目现状事实源。

整体设计实现及续作时，先递归完整阅读 `AutoDoc/FinalGoal/` 及其所有子目录下的全部文档，不限于本次点名文件。仅产出里程碑文档和里程碑验收文档，分别按 skill 固定格式写入 `AutoDoc/FinalGoal/` 对应子目录；总结并入验收文档，整体顺序与索引并入首个里程碑文档。每个里程碑须完成发布标准的美术配齐、报错清理和复验；必要时已获授权通过现有 GameStage 或模拟流程进入游戏截图验证，无需再次确认。此授权限于该工作流验收。

1. name: `project-state-preflight`
   desc: 将请求分类并管理检查清单，路由到对应专属流程。
   path: `.codex/private-skills/project-state-preflight/SKILL.md`
2. name: `design-plan-implementation`
   desc: 实现正式策划案时使用；实施 Plan 格式、Review 规范与两类 reviewer 规则按流程读取子文档。
   path: `.codex/private-skills/design-plan-implementation/SKILL.md`
3. name: `config-data-design`
   desc: 说明如何使用 DataApi，以及如何设计新的配置数据（BbxScriptableObject 与 CsvData 的选型）。
   path: `.codex/private-skills/config-data-design/SKILL.md`
4. name: `bbxcommon-ecs`
   desc: 说明 BbxCommon ECS 的业务入口、可新建类型和生命周期。
   path: `.codex/private-skills/bbxcommon-ecs/SKILL.md`
5. name: `game-module-design`
   desc: 当用户要求设计游戏模块时，阅读并遵循此文档。
   path: `.codex/private-skills/game-module-design/SKILL.md`
6. name: `game-stage`
   desc: 设计 GameStage、编写入口并进入特定游戏 StageGroup 时使用。
   path: `.codex/private-skills/game-stage/SKILL.md`
7. name: `bbxcommon-ui`
   desc: 设计、创建或修改 BbxCommon 页面、Hud 与 UiScene 时使用。
   path: `.codex/private-skills/bbxcommon-ui/SKILL.md`
8. name: `add-skill`
   desc: 添加或编辑项目、底层或通用 skill 的流程。
   path: `.codex/private-skills/add-skill/SKILL.md`
9. name: `subagent-toml`
   desc: 添加或编辑 subagent 的流程。
   path: `.codex/private-skills/subagent-toml/SKILL.md`
10. name: `bbxcommon-task`
   desc: 说明 BbxCommon Task 的使用、节点模板与底层流程。
   path: `.codex/private-skills/bbxcommon-task/SKILL.md`
11. name: `task-workflow`
   desc: Task 图设计、节点开发与配置转换的统一入口。
   path: `.codex/private-skills/task-workflow/SKILL.md`
12. name: `bbxcommon-ui-item`
   desc: 新增或修改 BbxCommon UI 组件时使用。
   path: `.codex/private-skills/bbxcommon-ui-item/SKILL.md`
13. name: `initialize-empty-project`
   desc: 判定空项目并搭建目录、基础文件及基础架构。用于新建或近空项目初始化。
   path: `.codex/private-skills/initialize-empty-project/SKILL.md`
14. name: `bbxcommon-resource`
   desc: 使用 ResourceApi 读取资源；修改资源或 Mod 底层时查阅。
   path: `.codex/private-skills/bbxcommon-resource/SKILL.md`
15. name: `bbxcommon-localization`
   desc: 配置语言 CSV，并通过 LocApi 与 UiLocText 使用本地化。
   path: `.codex/private-skills/bbxcommon-localization/SKILL.md`
16. name: `project-overview-config`
   desc: 项目类型理解变化时更新项目总览配置。
   path: `.codex/private-skills/project-overview-config/SKILL.md`
17. name: `test-game-content`
   desc: 进入指定游戏内容时，通过框架 StageGroup 配置参数并直接启动。
   path: `.codex/private-skills/test-game-content/SKILL.md`
18. name: `story-doc-writing`
   desc: 编写或修改剧情叙述文档与设定文档时使用。
   path: `.codex/private-skills/story-doc-writing/SKILL.md`
19. name: `final-goal-workflow`
   desc: 创建、维护或按里程碑实现用户指定的整体设计文档。
   path: `.codex/private-skills/final-goal-workflow/SKILL.md`
20. name: `art-design`
   desc: 制作、修改或验收游戏美术时遵循的设计原则。
   path: `.codex/private-skills/art-design/SKILL.md`

## Subagent 使用规则

主代理准备开启 subagent 前，必须先检查本文件中的 subagent 注册表，判断是否已有相关子代理配置可以直接使用。

如果已有职责匹配的 subagent，优先使用现有配置；只有现有 subagent 不匹配、用户明确要求新建，或任务需要新的独立职责时，才考虑新增 subagent。

## 可用 Subagent 注册表

`design_plan_plan_reviewer` 与 `design_plan_code_reviewer` 由 `design-plan-implementation` 在对应审查阶段调用。

1. name: `design_doc_writer`
   desc: 根据主代理描述直接维护玩家视角设计文档。
   path: `.codex/agents/design-doc-writer.toml`
2. name: `art_doc_writer`
   desc: 根据主代理描述直接维护2D图片美术文档。
   path: `.codex/agents/art-doc-writer.toml`
3. name: `task_checker`
   desc: 检查 Task 图集的节点复用可行性。
   path: `.codex/agents/task-checker.toml`
4. name: `design_plan_code_reviewer`
   desc: 审查策划案实现的代码质量与框架边界。
   path: `.codex/agents/design-plan-code-reviewer.toml`
5. name: `design_plan_plan_reviewer`
   desc: 审查策划案实施 Plan 的需求覆盖与框架边界。
   path: `.codex/agents/design-plan-plan-reviewer.toml`
