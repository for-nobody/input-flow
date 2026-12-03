# InputFlow IPC golden fixtures

> 文档类型：参考
>
> Fixture 目录：`fixtures/protocol/`

`fixtures/protocol/v1/` 是 ADR-006 的 Rust/C# 共同 wire contract。Rust codec 测试和
`InputFlow.Protocol.ContractTests` 必须读取这些文件；修改字段、tag、版本或配置形状时，
必须同时更新 ADR、Rust DTO、C# client 和 fixture，不能只修改某一语言的副本。

Frame 的 4 字节 little-endian 长度不写入 fixture；fixture 内容就是长度所覆盖的 UTF-8
JSON payload。`get-config-response.json` 内嵌内容必须与 `fixtures/config/v4-valid.json`
语义相等。

Stage 6 继续以这些文件覆盖原协议 v1。v8 的配置往返另外使用
`fixtures/config/v8-panel-diagonal.json`，新版 Agent 在握手中公布
`config_v8` 和 `touchpad_virtual_panel`。兼容的 Settings 可从状态的
`numpad.active_layout` 和 `numpad.size_um` 读取活动布局 ID 和有效感应面尺寸。

品牌与托盘集成继续使用 IPC v1。携带 `config_v9` 的 Agent 在 `get_config` 结果中提供正式快照的
`config_revision`，在 `get_status` 结果中提供 `tray` 对象，含同一配置修订号、两个总开关、
实际暂停标志和健康原因。正式 Settings 保存时带 `expected_config_revision`。Agent 在同一提交锁内
校验修订号，过期时返回 `config_changed`，保持当前配置。旧版 fixture 原样保留作线协议兼容测试。
