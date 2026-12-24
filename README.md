# <img src="./images/ClipLingo.png" width="44" height="44" align="absmiddle" alt=""> ClipLingo

选中文字，按住 **Ctrl 连按两次 C**，即可清理 PDF 断行、批量替换字符，或把处理后的文字交给内网模型、外网模型或翻译 API。只做文本处理时，无需模型或网络。

[下载 Windows 压缩包](https://github.com/LoimyZh/ClipLingo/releases/latest/download/ClipLingo-Windows.zip) · [更新日志](./CHANGELOG.md) · [查看最新发布](https://github.com/LoimyZh/ClipLingo/releases/latest) · [查看完整使用说明](./内网翻译说明.txt) · [原项目 CopyPlusPlus](https://github.com/CopyPlusPlus/CopyPlusPlus)

![主窗口中的触发方式、文本处理和翻译服务设置](./images/main-window.png)

**从旧版升级**　先退出托盘中的 Copy++。新版运行 ClipLingo.exe，沿用同一 Windows 账户下的模型配置和替换规则。首次启动请检查翻译模式、开机启动与快捷键。

## 首次使用

1. 退出旧版，完整解压到独立文件夹。保留同目录的 DLL 和配置文件，运行 `ClipLingo.exe`。
2. 仅清理文字时，保持“关闭翻译”。打开所需的文本处理开关，或点击“自定义替换”添加规则。
3. 需要翻译时，点击“服务设置”，选择服务类型并填写对应字段，点击“测试连接”。确认收到译文后，点击“保存并启用翻译”。
4. 选中文字，按住 Ctrl 连按两次 C。也可以打开“划词图标”，用鼠标拖选文字后点击浮动的蓝色剪贴板图标。
5. 在主窗口按 **F1** 或点击“帮助”查看离线说明。点击“帮助”旁的 GitHub 图标可打开项目页。关闭主窗口后程序驻留托盘，右键托盘图标可退出。

面向 Windows 7 SP1，目标框架为 .NET Framework 4.6.1，建议安装 .NET Framework 4.8。压缩包不含运行库安装程序和模型服务。

## 论文与文本格式

在“文本处理”中点击“论文与文本格式”，用示例或自己的文字实时预览。保存后，设置应用于快捷键和划词。只需处理一次时，在“手动处理”中选择“论文与文本格式 · 本次转换”。

| 功能 | 示例 |
| --- | --- |
| 全角与半角双向转换 | ABC 123 ↔ ＡＢＣ　１２３，包含常用英文标点和空格 |
| 删除数字引用 | 勾选方括号后，研究[1, 3–5] → 研究。另可选【】、圆括号和花括号 |
| 英文大小写 | 全小写、全大写、单词首字母、句首、标题式、反转大小写 |
| 英文标题与术语 | 输入 THE ROLE OF DNA IN SCIENCE，选择标题式并保留 DNA，得到 The Role of DNA in Science |

数字引用按格式匹配，不会判断语义。年份、公式编号和数组下标也可能符合规则。建议先预览，按需启用。英文大小写采用规则转换，请核对专有名词。

## 翻译结果去哪了？

| 翻译模式 | 请求模型 | 打开弹窗 | 处理完成后粘贴的内容 |
| --- | --- | --- | --- |
| 关闭翻译 | 否 | 否 | 处理后的原文 |
| 弹窗并复制译文 | 是 | 是 | 译文 |
| 只复制译文，不弹窗 | 是 | 否 | 译文 |
| 弹窗并保留原文 | 是 | 是 | 处理后的原文 |

所有翻译模式都会在鼠标所在屏幕右下角提示进度。需要直接粘贴到文档里，可选“只复制译文，不弹窗”。屏幕右下角会显示“正在翻译…”。看到“译文已复制”后按 Ctrl + V 粘贴，提示将在 2 秒后消失。失败时显示原因，5 秒后消失。若等待期间复制了其他内容，程序会保留新内容，并提示“翻译完成，未复制”。

需要核对术语时，可在弹窗里勾选“原文”，编辑译文后点击“复制译文”。按 Esc 关闭弹窗。

## 添加和切换服务

第一次点击“服务设置”即可填写配置。已有服务时，点击“服务设置 → ＋ 新增配置”，为每套配置起一个不同的名称。主窗口选择服务后立即保存，下次启动沿用上次选择。旧版单个模型会自动作为第一套配置读入。

| 服务类型 | 需要填写 |
| --- | --- |
| 自定义兼容模型 | 服务地址、模型 ID 和可选密钥。支持内网 Qwen 等提供 OpenAI 兼容 Chat Completions 的服务。地址可填主机、以 /v1 结尾的基址或完整 /chat/completions 接口 |
| [OpenAI](https://platform.openai.com/docs/api-reference/chat/create) / [DeepSeek](https://api-docs.deepseek.com/) | 支持 Chat Completions 的模型 ID 和 API Key，服务地址已预填 |
| [DeepL Free / Pro](https://developers.deepl.com/api-reference/translate/request-translation) | 选择与 API 套餐对应的类型，填写 API Key |
| [微软翻译](https://learn.microsoft.com/en-us/azure/ai-services/translator/text-translation/reference/v3/translate) | 密钥和 Azure 资源区域，全球资源可留空。使用全球公共终结点 |

密钥只填原值，不用加前缀。切换服务后点“服务设置”可以编辑或删除当前项。删除后会关闭翻译。每个模型单独保存提示词；独立翻译 API 不使用提示词。各平台需自备 API 凭据，请确认有调用额度。

“测试连接”会将 **Hello, world!** 从英语译到中文。大模型还会使用当前提示词。内置通用翻译、学术论文、技术文档、商务邮件、日常口语和自定义六个模板。每个模板都可单独修改或恢复。保留 `{源语言}` 和 `{目标语言}` 可跟随主窗口的语言设置。

**数据去向**　主窗口会显示当前目标主机。选文只发给选中的服务，失败不切换。外网服务会收到选文，请勿发送涉密材料。程序不强制限制地址范围，请确认地址可信，优先使用 HTTPS。HTTP 会明文传输密钥、选文和提示词。模型配置与替换规则由当前 Windows 用户加密保存在 `%LOCALAPPDATA%\CopyPlusPlus`，请勿上传配置文件。

## 自定义替换

例如，想把“第★一章”变成“第一章”，在“查找”中输入 `★`，让“替换为”保持空白。在测试框预览后，点击“保存规则”。

规则区分大小写，按普通文字匹配。处理顺序为文本清理、按列表顺序替换、按需翻译。手动处理可直接对剪贴板执行单项操作。

喜欢 ClipLingo 的话，欢迎在 GitHub 项目页点亮 Star。

## 项目来源

ClipLingo 从 v1.0.0 起独立编号。后续升级请以 [最新发布](https://github.com/LoimyZh/ClipLingo/releases/latest) 为准。

本项目基于 [CopyPlusPlus/CopyPlusPlus](https://github.com/CopyPlusPlus/CopyPlusPlus) 独立修改，保留原作者版权声明和 [MIT 许可证](./LICENSE)。
