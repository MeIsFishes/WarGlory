# 项目主代理规则

本文件由 `.codex/agents/MainAgent/MAIN_AGENT.md` 引用，作为本项目主代理的项目级规则与 skill 索引入口。文中配置路径相对项目根目录。

## 项目级 Skill 索引

### 共用约定

- 只处理受托范围及直接依赖，沿用稳定ID；先核对当前代码/配置与同类参照，不把制作要求当作已实现事实。引用按修改范围读取，已读内容不重复加载。
- 所有实现链路统一为一句话描述＋1～3个关键代码入口；字段语义、配置例子和检查项可保留，不逐层走读实现。
- 配置修改读[配置数据设计](../private-skills/config-data-design/SKILL.md)，文本修改读[本地化](../private-skills/bbxcommon-localization/SKILL.md)，Task修改读[Task工作流](../private-skills/task-workflow/SKILL.md)；通用CSV/黑板格式、转换和Context生命周期只引用对应底层说明，不在各skill复述。
- 美术资产说明只保留参考图与风格，制作/编辑遵循[美术设计](../private-skills/art-design/SKILL.md)及当前图像skill，Unity操作遵循[编辑器与官方MCP规则](../agents/MainAgent/MAIN_AGENT.md#团结编辑器与官方-mcp)；动画统一使用[单位动画规范](skills/edit-unit/animation-quality.md)，英雄/技能不复制检查内容。
- 每次新增、替换或重新导入美术资产前，先读[美术资产导入入口](skills/import-art-assets/SKILL.md)，按资产归属采用专项流程；没有专项 skill 接管的资产执行其兜底目录与精度规则。
- 动画源图目录、运行帧精度与导出规则统一见[动画精度](skills/animation-resolution/SKILL.md)，制作或导入动画时同时遵循。
- 动画参数直接维护正式 `.asset`，角色特有差异用配置表达；不新增按单位、等级或动作生成/覆盖动画参数的 Editor 脚本。Editor 保留通用图片处理、导入与预览。
- 最终审计沿[project-state-preflight](../private-skills/project-state-preflight/SKILL.md)执行；各skill仅补本领域专项检查，引用项在任务清单中合并一次，不重复创建流程或验证无关范围。

### 内容归属

| 单一维护位置 | 内容 |
| --- | --- |
| edit-unit | 单位/攻击/通用模型配置、单位文档、动画检查项 |
| edit-unit-ability | 独立技能CSV、主动/被动语义与生命周期、能力图标共用风格 |
| edit-technology | 研究、科技响应、科技授予及科技参考图 |
| edit-hero | 英雄身份/成长、升级项、等级外形特有配置 |
| edit-settlement | 据点占地/建设路线、完整四向模型、据点内道路与植被标注、素材和据点文档 |
| edit-terrain | 地图地形材质、阵营地表换皮、树林/地貌、纹理采样及跨格衔接 |

### 关联索引

每次处理请求时，先检查本索引的触发条件；匹配后读取并遵循对应 `SKILL.md`，再按其中条件读取实施细节等引用文件。不预先加载所有 skill 全文。

关联主 agent 的项目级 skill 统一在本节登记名称、触发说明及 `.codex/project-files/skills/<skill-name>/SKILL.md` 路径，不在底层主代理文件中逐个登记。只有用户明确要求关联的 skill 才加入索引；目录中仅有文件不代表已关联。

1. name: `edit-unit`
   desc: 编辑或创建单位，包括配置、动画制作与修复、动画剧本或单位文档时，读取并遵循此 skill。
   path: `.codex/project-files/skills/edit-unit/SKILL.md`
2. name: `edit-unit-ability`
   desc: 制作或修改单位主动/被动技能、Task、CSV、技能图标及科技或其他解锁方式时，读取并遵循此 skill。
   path: `.codex/project-files/skills/edit-unit-ability/SKILL.md`
3. name: `edit-technology`
   desc: 创建或编辑科技的CSV、效果Task、事件响应、授予主动/被动技能或科技图标时，读取并遵循此 skill。
   path: `.codex/project-files/skills/edit-technology/SKILL.md`
4. name: `edit-hero`
   desc: 创建或编辑英雄身份、单位关联、等级外形、升级项、技能关联及英雄文档时，读取并遵循此 skill。
   path: `.codex/project-files/skills/edit-hero/SKILL.md`
5. name: `animation-resolution`
   desc: 制作、导入、迁移或优化动画素材，或调整地图缩放范围时，读取源图目录与运行精度规则。
   path: `.codex/project-files/skills/animation-resolution/SKILL.md`
6. name: `edit-settlement`
   desc: 制作或修改据点、四向模型、建设外观、据点内道路、配套植被或据点文档时，读取并遵循此 skill。
   path: `.codex/project-files/skills/edit-settlement/SKILL.md`
7. name: `import-art-assets`
   desc: 每次新增、替换或重新导入美术资产前读取，先判断专项归属，再对未覆盖资产执行源图归档、Resources 目录及 UI 实际精度/非 UI 6× 规则。
   path: `.codex/project-files/skills/import-art-assets/SKILL.md`
8. name: `edit-terrain`
   desc: 制作或修改地图地形材质、阵营地表、树林或地貌素材时，读取并遵循此 skill。
   path: `.codex/project-files/skills/edit-terrain/SKILL.md`
9. name: `edit-karl-animation`
   desc: 制作、重绘或修复卡尔任一级动画帧、持剑姿态、剑体或握点时，读取并遵循此 skill；重点复用同级三维剑渲染与实际配准。
   path: `.codex/project-files/skills/edit-karl-animation/SKILL.md`
