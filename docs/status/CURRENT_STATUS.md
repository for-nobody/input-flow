# InputFlow 当前状态

> 文档类型：当前进度唯一权威
>
> 最后更新：2026-12-04（Australia/Brisbane）
>
> 迁移开工基线：`main`（`979c387`），任务参考代码 `f8bcca7`

## 当前结论

**品牌集成与托盘专项已按维护者确认联合归档。** 通知区保留深浅两套六状态品牌图标，菜单顶部暂以原生只读文字显示状态。
规则页与托盘同步控制普通输入规则，Agent 状态区保留独立全局暂停。专项包通过双语同步、草稿保护、配置跨重启、
96 DPI 深浅与黑色高对比度，以及实体 F12、锁屏、S0 睡眠和 Explorer 重启回归。125%、150%、200% 缩放、
混合显示器与混合 DPI、专项候选的实际 Narrator 朗读为 `NOT TESTED`。品牌政策正文仍待单独审阅。
[品牌与原生托盘归档](../archive/artworks/README.md)

**v1.0.0 联合验收尚未结项。** 此前冻结的 `d4e74c2` ZIP 已通过解压审计、
本机程序化启动与故障回归、双语「关于」及真实 IPC 升级。实体测试通过 Num Lock 两态的四则运算及 Excel Enter，
以及面板离板／持触两轮锁屏和一次面板离板短时 S0 睡眠恢复。激光笔完整按放 Alt+4 的四次往返均通过，
持续按住左 Alt 时第二次 `4` 送达前台，保留 `FAIL`。同窗短样本未跑焦，C02 跨窗错投仍为 `FAIL`。
干净 Windows 为 `NOT TESTED`。早期普通 F5 组合交付异常和其余缺口见[本轮执行记录](../records/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)。

**Touch Click 防误触阶段经维护者接受后正式结项。** 发行选型保留第四版合成短触左击和长触右击，默认关闭。
第四版在置信度和边缘保护之外，取消打字后 100 ms 内起手的合成短触。维护者接受快速主动轻点可能被取消及仍可能错投的风险，
设置页和用户指南均提供双语说明。Windows 联合构建和确定性回放通过。原始 T7 及第三版确认过两种错投，完整 C02 实体矩阵仍待补齐。
第四版跨窗口仍发生一次标记误击并错投 3 个字符，C02 保留 **FAIL**。同窗观察 5 分钟未复现。主动组的标记首击跨窗口 10/10、同窗 9/10。
[防误触结项与证据](../archive/touchpad-accidental-activation/README.md)

触控板子系统迁移经维护者授权结项。主窗与 Touchpad Manager 共用草稿、Agent 连接及保存流程。联合构建、原生双窗、
真实 IPC 和 Schema v7／发布版 v4 兼容复验均有证据。现场覆盖触控点击、激光笔和两种锁屏后首次双击 F9。
未测分支及限制保留在[迁移结项记录](../archive/touchpad-subsystem-migration/records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md)。

触控板 Stage 1～6、规则页滚动与托盘修复，以及 RC-01 实施工作均已归档。
[归档索引](../archive/README.md)

`v0.9.0` 已于 2026-10-11 作为 Windows x64 GitHub Pre-release 发布，tag 指向 `c18a0a8`。
最终候选通过双语 Settings、UI Automation、Narrator、缩放、配置和物理输入 smoke，公开附件下载回读的
SHA-256 与发布记录一致。[发布说明](../releases/V0.9.0.md) · [发布及回读证据](../archive/first-release/FIRST_RELEASE_RC_EXECUTION.md)

## 阶段状态

| 阶段 | 状态与证据 |
|---|---|
| M1～M6 | 原型、匹配器与[可靠性加固](../archive/m6/)已完成 |
| M7 Phase A～E | 原生 Agent、完整键盘身份、IPC、Settings 和[联合验收](../archive/m7/M7_PHASE_E_AND_M6_ACCEPTANCE.md)已完成 |
| Phase F／M8 | 键盘激活鼠标四方向、Schema v4 和[实机验收](../archive/phase-f/PHASE_F.md)已完成 |
| G-PRE、H、RC | [短时可靠性](../archive/first-release/G_PRE.md)、[分发与用户生命周期](../archive/first-release/FIRST_RELEASE_H_EXECUTION.md)、最终包验收和首版发布均已完成 |
| 触控板 Stage 1～6 | 本轮开发收口，按阶段保留[原任务和执行证据](../archive/touchpad/README.md) |
| 规则页滚动和托盘打开设置 | 修复完成，保留[原任务和桌面证据](../archive/rules-scroll-and-tray-settings/README.md) |
| 触控板子系统迁移 | 已结项，[迁移记录及保留限制](../archive/touchpad-subsystem-migration/records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md) |
| 触控板防误触与接触生命周期加固 | 发行选型、构建与阶段结项完成。跨窗口错投仍为 FAIL，H4 未覆盖场景见[结项记录](../archive/touchpad-accidental-activation/README.md) |
| 便携包启动器 | 经维护者确认归档。干净 Windows 11 上检出 .NET 缺失，安装 .NET 10 后成功启动。其余依赖测试的覆盖范围见[结项记录](../archive/portable-launcher/records/PORTABLE_LAUNCHER.md) |
| 品牌资源与原生托盘 | 经维护者确认结项归档，实测结果与未测范围见[归档](../archive/artworks/README.md) |

## Stage 6 收口

开发基线已接入实验性 Touch Click、演示激光笔和虚拟操作面板，以及普通规则同键双击。现行 Schema v9 保留
v8 多布局和自定义区域，v7 数字键盘迁移为经典布局。现场已验证媒体六键、PowerPoint 翻页、双框焦点
和切层时旧接触取消。

G1 逐触得到 `a`、`b`、`a`，早期额外字符样本仍在原记录。锁屏恢复异常曾导致暂缓结项。后续修复后，
离板和保持接触锁屏两轮都在解锁后第一次双击 `F9` 进入面板，旧接触零输出，新轻触单次交付。
[按时间排列的 Stage 6 证据](../archive/touchpad/README.md#stage-6-收口)

正式 v1.0.0 候选已覆盖 O1 的 Num Lock 两态四则运算及表格 Enter，以及 S2 面板离板短时 S0 睡眠恢复。
完整指定数字串、其它睡眠分支和物理断连仍待实机。历史条目见 [Stage 6 最终验收矩阵](../archive/touchpad/records/TOUCHPAD_STAGE_6_VIRTUAL_PANEL.md#验收矩阵进度)。

## 延期与验证边界

- **G-POST 延期，正式长测尚未执行。** 采样工具改进尚未开始，1～2 小时、24 小时、72 小时和
  daily-drive 的要求保存在[发布后长测计划](../planning/POST_RELEASE_SOAK.md)。2026-10-26 的发布后构建复核记录在[首版归档](../archive/first-release/FIRST_RELEASE_RC_EXECUTION.md#7-发布后的一致性复核)。
- 首版的跨屏、混合 DPI、热插拔和部分硬件键没有代表性现场覆盖，G-PRE 的统计查询 RTT 尖峰留待
  长测观察。中文 Windows 系统匹配和第三语言回退仍为 `NOT TESTED`。已知范围见[首版发布说明](../releases/V0.9.0.md)和[RC-01 验证记录](../archive/first-release/patches/records/RC-01-WinUI3-i18n-en-US-verification.md)。

## 下一项工作

按[发行前 UI 微调与收口子卡](../tasks/PRE_RELEASE_UI_POLISH.md)推进 v1.0.0。规则页、设置页和触控板管理器的布局微调、双语深浅色检查和本机回归已取证。持续按住左 Alt 后第二次 `4` 漏到前台的 P02 问题已复现。两种触控板状态下六次 F5 规则有效命中正确交付，另保留一次较长持键触发队列旁路的观察。详情见[执行记录](../records/PRE_RELEASE_UI_POLISH.md)。

当前发行门槛为维护者使用干净提交的 VM 验收包在干净 Windows x64 验证并回报。按回报及已知风险决定发行范围、最终包与联合归档。C02 实验开启态跨窗口错投仍为 `FAIL`，按子卡延期。
