# InputFlow 品牌与托盘设计

> 现行设计说明。实施及验收见[品牌集成任务卡](../tasks/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md)。

InputFlow 的标识由两条交错的输入流构成，表示规则捕获、转换和交付输入。带深蓝背景的 `logo-layered.svg` 用于应用图标。透明背景的 `logo-symbol.svg` 用于 README 和「关于」。品牌标语为 **Flow your next input.**

维护者绘制的 SVG 保留 Inkscape 图层。软件与技术文档采用 MIT，正式品牌图形及发行导出物依 [InputFlow 品牌政策](../governance/BRAND_POLICY.md)使用。资源用途、来源、导出和可验证范围见[资源清单](../reference/ARTWORKS_RESOURCES.md)。

## 六种运行状态

普通规则和触控板各有独立总开关。三种启用组合分别显示 Rules Active、Touchpad Active、All Active。两项均关闭或执行 Pause All 时显示 Paused，提示文字说明具体原因。可观察的降级显示 Warning，确认核心运行时失效显示 Error。优先级为 Error > Warning > Paused > 三种启用组合。

通知区域按 Windows 系统主题选择深浅图标，检测失败使用深色资源。设置窗口按自身主题选用相应资源。原生右键菜单提供状态标题、打开设置、两个已保存偏好的勾选项、打开触控板管理器、暂停／恢复全部及退出。双击托盘打开设置。菜单使用系统样式，状态变化后更新图标和悬停文字。

## 设计参考

以下图片保存了设计讨论时的概念。正式图形由源文件定义，实际 Windows 呈现由对应执行记录取证。

- [品牌家族](../../artworks/figures/01-brand-family.png) · [几何](../../artworks/figures/02-geometry.png) · [色彩](../../artworks/figures/03-palette.png)
- [深浅状态](../../artworks/figures/04-tray-states.png) · [菜单概念](../../artworks/figures/06-tray-menu-reference.png) · [图标概念](../../artworks/figures/07-tray-icon-reference.png)
- [网站概念](../../artworks/figures/05-web-concept.png) · [原设计提案](../archive/artworks/INPUTFLOW_ARTWORKS_PROPOSAL.md)

网站、动画和完整功能图标库保留为未来设计方向。
