# ClipLingo 更新日志

从 v1.0.0 开始独立编号。新增兼容功能递增次版本，修复问题递增补丁版本，不兼容的重大改动递增主版本。

v1.0.0 至 v1.4.0 是根据 Git 历史补记的开发里程碑。日期为对应提交日期，标签指向原始代码，未重新打包或补发历史安装包。

## v1.5.0 · 多服务翻译与独立版本管理 · 2026-12-22

- 可分别保存多套内网及外网服务，在主窗口切换并记住上次选择。首次读取旧配置时保留原有模型和提示词。
- 支持自定义 OpenAI 兼容接口、OpenAI、DeepSeek、DeepL Free / Pro 和微软翻译。界面显示服务主机，请求失败不会自动改用其他服务。
- 项目更名为 ClipLingo，程序、托盘及离线帮助统一名称。主窗口和文件属性显示独立版本号。
- 升级时先退出旧程序，再解压运行 ClipLingo.exe。原有模型和替换规则沿用本机加密配置。请重新检查快捷键、翻译模式和开机启动。

[多服务实现](https://github.com/LoimyZh/ClipLingo/commit/7f36d5e) · [更名记录](https://github.com/LoimyZh/ClipLingo/commit/acdb1bf) · [正式发布](https://github.com/LoimyZh/ClipLingo/releases/tag/v1.5.0)

## [v1.4.0](https://github.com/LoimyZh/ClipLingo/tree/v1.4.0) · 静默翻译提示 · 2026-12-22

- 不弹窗时显示翻译进度、复制结果或失败原因，完成后自动消失。
- 等待期间剪贴板内容发生变化时保留新内容并提示未复制。清理未使用的旧引擎、图片和依赖。

## [v1.3.0](https://github.com/LoimyZh/ClipLingo/tree/v1.3.0) · 翻译模式与离线帮助 · 2026-12-22

- 将开关组合整理为关闭翻译、弹窗并复制译文、只复制译文、弹窗并保留原文四种模式。
- 统一窗口样式，内置 F1 离线帮助，重写使用说明。

## [v1.2.0](https://github.com/LoimyZh/ClipLingo/tree/v1.2.0) · 文本替换与界面改版 · 2026-12-22

- 可添加、排序、启停和预览替换规则，支持用空值删除匹配内容。
- 当时精简为内网翻译，移除推广内容与二维码。译文弹窗支持对照原文、置顶、编辑和复制。

## [v1.1.0](https://github.com/LoimyZh/ClipLingo/tree/v1.1.0) · 可编辑提示词 · 2026-12-20

- 新增通用翻译、学术论文、技术文档、商务邮件、日常口语和自定义六种模板。
- 支持逐项编辑、保存和恢复，语言变量跟随主窗口选择。

## [v1.0.0](https://github.com/LoimyZh/ClipLingo/tree/v1.0.0) · 内网模型接入 · 2026-12-20

- 在原版 Copy++ 的划词和 Ctrl + C + C 入口接入 OpenAI 兼容服务。
- 支持配置地址、模型 ID 和密钥，提供连接测试、本机加密保存和 Windows 离线包。

## 旧编号说明

[旧标签 v5.0.0](https://github.com/LoimyZh/ClipLingo/releases/tag/v5.0.0) 沿用上游程序的文件版本号，对应独立编号启用前的多服务版本。为保留旧下载链接，原标签和附件保持不变。请通过 [最新发布](https://github.com/LoimyZh/ClipLingo/releases/latest) 获取当前版本。
