# Changelog

## v1.1.0

### Added
- 解析置信度分级（高/中/低）：快速记录框实时显示默认时间与低置信提示，不阻塞 Enter 直接保存。
- 可选 Webhook 通知出口：支持 `json`、`text`、`wecom`、`bark`、`telegram` 格式，默认关闭；支持隐藏正文；失败有限重试与指数退避，不阻塞本地提醒。
- 结构化日志开关（`log=true`），默认关闭。
- 升级前自动备份提醒文件（`*.backup-<旧版本>-<时间>.md`）与版本标记。
- 表驱动单元测试、`build.ps1 -Test`、GitHub Actions CI。
- 发布产物包含版本号、CHANGELOG、SHA256 校验和与回滚说明。

### Changed
- `TaskStore` 保留无法解析的行与未知字段，读写往返不丢失。

## v1.0.0

- 首个版本：托盘常驻、全局热键、中文时间解析、系统通知与置顶提醒弹窗、Markdown 存储。
