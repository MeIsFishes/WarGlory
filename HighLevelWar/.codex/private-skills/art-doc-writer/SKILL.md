---
name: art-doc-writer
description: 编写2D图片美术风格、UI、模块与分类规格文档时使用。
---

# 美术文档写作规范

用本 skill 建立和维护 `AutoDoc/Art/` 下的美术文档，统一 2D 图片的视觉风格与生成规格。

## 文档类型与路径

1. **美术风格总文档**：记录整个项目共享的视觉语言。路径固定为 `AutoDoc/Art/Style/art-style-overview.md`。编写时读取 [美术风格总文档格式](references/art-style-overview-format.md)。
2. **UI 美术文档**：全部放在 `AutoDoc/Art/UI/`。总览 `ui-art-overview.md` 集中维护公共资产分组、界面索引及已引用但缺失的资产，使用 [UI 总览格式](references/ui-art-overview-format.md)；每个界面的专属构图、图片和规格单独写入 `AutoDoc/Art/UI/<screen-name>/<screen-name>.md`，使用 [UI 界面格式](references/ui-screen-art-format.md)。不在 `Modules/` 重复保存 UI 界面文档。
3. **模块美术文档**：按兵种、建筑、地图等较大的内容模块记录图片、规格及该模块使用的 UI 资产风格。路径固定为 `AutoDoc/Art/Modules/<module-name>/<module-name>.md`。编写时读取 [模块美术文档格式](references/art-module-format.md)。模块可以包含 UI 内容，但只说明模块相关资产及风格关联，不重复整篇界面文档。
4. **人物规格文档**：记录承担角色表现的主要主体规格，可包含角色、战机、坦克、机器人等多种分类。路径固定为 `AutoDoc/Art/Specifications/character-specifications.md`。编写时读取 [人物规格文档格式](references/character-specification-format.md)。
5. **场景规格文档**：记录背景、关卡空间和环境画面的多种分类规格。路径固定为 `AutoDoc/Art/Specifications/scene-specifications.md`。编写时读取 [场景规格文档格式](references/scene-specification-format.md)。
6. **物件规格文档**：记录道具、武器、装置、建筑部件和装饰物的多种分类规格。路径固定为 `AutoDoc/Art/Specifications/object-specifications.md`。编写时读取 [物件规格文档格式](references/object-specification-format.md)。

目录名和文件名使用英文小写、数字和连字符；标题和正文使用用户的语言。

按美术内容自身的职责划分文档：不同 UI 界面分篇，Modules 按较大内容模块划分，不因每种动作、视觉变体或使用位置另拆一篇；兵种的主体与动作、地图的地形与预览通常在同模块内分节。只有内容形成独立维护职责且合并后明显难以使用时才进一步拆分。同一资产类型的规格只维护一处，跨界面公共资产归 UI 总览；模块关联该分组及对应界面。整理旧文档时合并重复主题，将总览保留为导航，避免堆叠多主题修改记录。

## 规格与内容粒度

美术文档不设置“目前已有资产列表”或其他逐文件库存章节，不要求列出已有资产。具体资源路径可以用于说明当前用途或参考图片，不另建资产清单。

图标、人物、场景、物件等规格章节按资产类型或模块总结共用的画布与比例、构图、安全区、轮廓、材质、配色和变体规则，不逐个角色、兵种、建筑、技能、地图或文件列规格。存在稳定差异时按视觉职责分类，例如地面人形、骑乘主体、飞行主体、器械；在类别内说明差异范围，不把对象名称换成类别名称后保留一对一规格表。代表性图片可以辅助说明，不把示例扩展成完整对象名册。

每种规格文档可以定义多个分类；每个分类使用稳定的规格 ID，供模块美术文档引用。

所有美术文档只记录项目当前已经存在或可由资源、Prefab、配置确认的事实，不记录计划资产、未来风格或尚未落地的生成目标。

UI 总览根据美术风格把跨界面复用的资产类型划分为稳定分组；项目 UI 风格统一时只建立一个分组，并单独记录当前项目已有引用但实际缺失的资产。UI 界面文档及模块中的 UI 资产必须引用对应分组 ID。项目级 UI 视觉语言仍写入美术风格总文档，界面或模块资产的分类规格按职责归属维护，不在多处重复维护。
