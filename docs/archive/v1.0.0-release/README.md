# InputFlow v1.0.0 发行收口归档

> 已结项 · 2026-12-04（Australia/Brisbane）。维护者确认发行范围与最终包 VM 补验，v1.0.0 已正式发布并通过附件回读。[GitHub Release](https://github.com/for-nobody/input-flow/releases/tag/v1.0.0)

| 阶段 | 任务卡 | 执行记录 |
|---|---|---|
| 便携发行与联合回归 | [母卡](tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md) | [母卡记录](records/TOUCHPAD_INTEGRATED_ACCEPTANCE.md) |
| 发行前 UI 微调与收口 | [子卡](tasks/PRE_RELEASE_UI_POLISH.md) | [子卡记录](records/PRE_RELEASE_UI_POLISH.md) |

VM 验收对应 `9d035c4` 和 SHA-256 `F9A05D6823C9A8FD0FF689768571A468ACFD44B708BF87181DA6B1BDBC462D2A`。维护者在 VMware 的 Windows 11 Pro 26H2 build 26300.9457 上验证了缺 .NET 提示、补齐依赖后启动、Agent 与 Settings 连接、普通规则和托盘。触控板以鼠标方式映射，实体触控验证受限。其它运行时缺失、实际自启动和未回报的分发子试次保留原有状态。

本机已验证中英深浅色界面、规则和面板草稿、Schema v9 保存与旧版升级、F12、托盘及便携启动。C02 实验开启态与 P02 持住 Alt 后第二次按 `4` 维持 `FAIL`。T5 六次有效命中正确交付，另有一次较长 F5 持键触发队列旁路。后续试次集中在[发布后计划](../../planning/POST_V1_0_0_FOLLOW_UP.md)。

正式构建和 `v1.0.0` tag 对应 `12cdb00f21e3768ae87dc50c1b02e91738496fd9`。ZIP 的 SHA-256 为 `CB625970971C28C093D6E6003A3C29AA456A88F29F95DE005779D74812B34C17`。最终包 VM 校验、解压、首启、重开、普通规则和托盘退出通过。公开回读的两份附件与冻结文件一致。[构建、补验及回读证据](records/PRE_RELEASE_UI_POLISH.md#2026-12-04--正式构建补验与回读)
