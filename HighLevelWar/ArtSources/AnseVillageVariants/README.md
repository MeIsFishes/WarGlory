# 安塞村庄四向素材

南、北、西三套完整原画，东向镜像西向。`production.json`记录来源与提示词，`registration.json`记录只平移的屋脊/烟囱配准和功能区边界。完整导出母版在既有`ArtSources/Animations/Originals/`，运行图在`Assets/Resources/`。

农田与商站独立绘制六张中间图，正式动画直接在`.asset`维护，配合基础和对应成品共8帧。任何旧混合页或临时输入JSON均不是运行配置源。`Retired/`只作追溯，不能重新注册。

`Annotations/`每图保存植被、道路和叠加标注及来源hash；绿色标植物，青色标路面和显式节点。地表Alpha灰度标注沿既有GroundAnnotations目录保存。道路不画入运行PNG，始终由布局JSON点线生成。
