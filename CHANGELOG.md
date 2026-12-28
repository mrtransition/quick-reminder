# Changelog

## v2.1.0

### Added
- 合并 todolist-go 的任务管理能力，统一使用 Markdown 数据：清单（`+清单`）、子任务层级（两个空格缩进）、任务图标（`~icon`）与备注（`$"..."`）。
- 列表支持搜索（标题/标签/备注/清单）、标签/清单/完成状态/日期范围组合筛选，以及按提醒时间、优先级、标题排序。
- 拖拽调整层级：拖到行首设为子任务、拖到行中设为同级、拖到空白处设为主任务；另提供「子任务 / 取消子任务」按钮与 `F2` 编辑窗口。
- 删除任务（连同子任务）与清除已完成支持 `Ctrl+Z` /「撤销」恢复。
- 新增管理窗口：日期范围、完成状态、清单重命名/删除、清除已完成、深色主题切换。
- 启动自动轮转备份到 `backups/`，保留最近 10 份。
- 新增任务编辑窗口与「更多选项」高级字段（清单、优先级、重复、图标、标签、备注）。

### Changed
- `TaskStore` 扩展为 `TaskItem` 树形模型，保持旧 Markdown 行与未知字段完全兼容。
- 主题色改为动态属性，支持 `config.ini` 的 `theme=light|dark`。
- 单元测试覆盖清单/子任务/备注往返、查询排序、撤销、备份轮转（共 156 项）。

## v2.0.0

### Changed
- 架构解耦：源码拆分为 `src/Core`（`QuickReminder.Core`）与 `src/UI`（`QuickReminder.UI`），核心层不引用 WinForms/System.Drawing，可独立编译测试。
- 新增 `NotificationSink` 统一本地通知与 Webhook 出口，失败相互隔离。
- `Config.ExeDir` 改用程序集位置，移除核心层对 WinForms `Application` 的依赖。
- 单元测试仅链接核心层程序集，验证核心可脱离 UI 复用。
- README 与源码结构更新为 `src/Core`、`src/UI` 布局。

### Docs
- 新增 `docs/ARCHITECTURE.md` 架构说明与 `docs/DOTNET_MIGRATION_EVALUATION.md` .NET 8 迁移评估报告（结论：当前保持 .NET Framework 4.x 单文件发布，迁移作为独立提案）。

## v1.2.0

### Added
- 重复提醒：`@daily`、`@weekly:<1-7星期集合>`、`@monthly:<1-31日期>`；完成后自动生成下一次实例并保留历史（逾期完成会顺延到下一次未来时间）。
- 可选结构化字段：`#tag` 标签与 `!high` / `!normal` / `!low` 优先级；未知字段原样保留。
- 预置筛选视图：全部、今天、即将到期（7 天内）、已逾期。
- 列表显示标签、优先级与重复标记。

### Changed
- 优先级参与排序：高优先在前，低优先在后。
- 存储与旧数据完全兼容，旧行无字段时按默认普通优先级处理。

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
