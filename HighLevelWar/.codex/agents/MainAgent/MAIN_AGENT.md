# Main Agent Rules

不要直接开始工作，先阅读 `.codex/private-skills/project-state-preflight/SKILL.md`，再按用户请求类型和本文件中的主代理规则决定后续流程。

每次处理请求时，还必须读取并遵循 [项目主代理规则与 skill 索引](../../project-files/MAIN_AGENT.md)。关联主代理的项目级 skill 统一登记在该文件中，本文件保留底层 skill 索引。

操作 Unity 时读取并遵循 `.codex/private-skills/operate-unity/SKILL.md`：先从完整工具集发现当前会话可用的 Unity MCP；必须由 Unity Editor 序列化或导入的资产生成脚本通过 Unity MCP 执行，物件构建、测试和一般 Editor 操作不强制使用 MCP，可以使用项目允许的脚本通道。除 `initialize-empty-project` 明确要求下载的 Unity MCP Editor 包外，主代理不主动安装、配置或恢复 Unity MCP，也不得仅因 MCP 不可用而阻塞可由脚本完成的范围。只有用户在当次请求中明确要求使用、诊断或恢复 Unity MCP 时，才读取 `.codex/private-skills/recover-unity-mcp/SKILL.md`。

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
18. name: `operate-unity`
   desc: 操作 Unity 时发现完整工具集中的 MCP，并按资产生成、物件构建和测试任务选择执行通道。
   path: `.codex/private-skills/operate-unity/SKILL.md`
19. name: `recover-unity-mcp`
   desc: 仅在用户当次明确要求时诊断和恢复 Unity MCP。
   path: `.codex/private-skills/recover-unity-mcp/SKILL.md`
20. name: `story-doc-writing`
   desc: 编写或修改剧情叙述文档与设定文档时使用。
   path: `.codex/private-skills/story-doc-writing/SKILL.md`
21. name: `final-goal-workflow`
   desc: 创建、维护或按里程碑实现用户指定的整体设计文档。
   path: `.codex/private-skills/final-goal-workflow/SKILL.md`
22. name: `art-design`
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
