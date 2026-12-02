# InputFlow 当前状态

> 文档类型：当前进度唯一权威
>
> 最后更新：2026-12-02（Australia/Brisbane）
>
> 迁移开工基线：`main`（`979c387`），任务参考代码 `f8bcca7`

## 当前结论

**防误触取证、第四版方案与已执行的自动验证结项，C02 仍为 FAIL。** 原始 T7 及第三版均确认跨窗口和同窗错投。
第三版出现板内全程可信、近乎静止的误击。同类快速输入也有主动点击成功的正例。维护者选择优先防止错投，
接受部分立即主动轻点被取消。第四版在现有置信度和几何保护上增加 100 ms 的合成短触窗口。
本候选联合构建、确定性回放、真实 IPC 与程序化覆盖层检查通过，第四版两条实体错投和主动送达均尚未复验。
[现行设计](../tasks/TOUCHPAD_ACCIDENTAL_ACTIVATION_DESIGN.md#0-第四版候选与选择性结项) · [原始自然打字取证](../tasks/TOUCHPAD_NATURAL_TYPING_CLOSEOUT.md) · [执行记录](../records/TOUCHPAD_ACCIDENTAL_ACTIVATION_HARDENING.md)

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
| 触控板防误触与接触生命周期加固 | 取证及第四版候选设计已结项，已执行的自动和 IPC 检查通过。第四版实体、H4 和正式联合验收仍开放。[执行记录](../records/TOUCHPAD_ACCIDENTAL_ACTIVATION_HARDENING.md) |

## Stage 6 收口

开发基线已接入实验性 Touch Click、演示激光笔和虚拟操作面板，以及普通规则同键双击。Schema v8
支持多布局和自定义区域，v7 数字键盘迁移为经典布局。现场已验证媒体六键、PowerPoint 翻页、双框焦点
和切层时旧接触取消。

G1 逐触得到 `a`、`b`、`a`，早期额外字符样本仍在原记录。锁屏恢复异常曾导致暂缓结项。后续修复后，
离板和保持接触锁屏两轮都在解锁后第一次双击 `F9` 进入面板，旧接触零输出，新轻触单次交付。
[按时间排列的 Stage 6 证据](../archive/touchpad/README.md#stage-6-收口)

O1 的 Num Lock 开关两态数字、四则运算及表格 Enter，以及 S2 的睡眠、物理断连等仍待实机。
其余条目沿用[Stage 6 最终验收矩阵](../archive/touchpad/records/TOUCHPAD_STAGE_6_VIRTUAL_PANEL.md#验收矩阵进度)。

## 延期与验证边界

- **G-POST 延期，正式长测尚未执行。** 采样工具改进尚未开始，1～2 小时、24 小时、72 小时和
  daily-drive 的要求保存在[发布后长测计划](../planning/POST_RELEASE_SOAK.md)。2026-10-26 的发布后构建复核记录在[首版归档](../archive/first-release/FIRST_RELEASE_RC_EXECUTION.md#7-发布后的一致性复核)。
- 首版的跨屏、混合 DPI、热插拔和部分硬件键没有代表性现场覆盖，G-PRE 的统计查询 RTT 尖峰留待
  长测观察。中文 Windows 系统匹配和第三语言回退仍为 `NOT TESTED`。已知范围见[首版发布说明](../releases/V0.9.0.md)和[RC-01 验证记录](../archive/first-release/patches/records/RC-01-WinUI3-i18n-en-US-verification.md)。

## 下一项工作

后续在固定的第四版候选上复验 C02。先校准 R1/R2，做两轮各 5 分钟的自然打字，并测量窗口内外的主动点击
实际送达和错拒，再补齐定向擦碰、原生操作及中断组。可以先做激光笔、面板数字和四则运算、切层和焦点取消、
锁屏后首次绑定及普通规则的独立预验收。正式[触控板联合验收](../tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)
待安全门槛通过，当前任务卡和记录保留原位。
