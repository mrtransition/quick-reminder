# 回滚说明

1. 保留上一版本的可执行文件（例如将 `QuickReminder.exe` 另存为 `QuickReminder-v1.0.0.exe`）。
2. 升级前程序会自动将提醒文件备份为同目录下的 `reminders.md.backup-<旧版本>-<时间戳>`；也可手动复制一份。
3. 回滚步骤：
   - 退出托盘程序（右键托盘 → 退出）。
   - 用上一版本 exe 覆盖 `QuickReminder.exe`。
   - 如需恢复数据，将备份文件复制回 `reminders.md`（新版写的 `reminders.md` 仍可被旧版读取，因为格式向后兼容）。
   - 启动旧版；`config.ini` 中新增的 `webhook*`、`log` 键会被旧版忽略。
4. 建议保留至少一份升级前备份，直到确认新版运行稳定。
