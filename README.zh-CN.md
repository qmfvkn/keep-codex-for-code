[한국어](README.md) · **简体中文** · [English](README.en.md) · [日本語](README.ja.md)

# Keep Codex for Code

**在 Codex 侧边栏中隐藏 ChatGPT 对话和项目，在 ChatGPT 中仍可照常查看。**

例如，你在 ChatGPT 里规划济州岛之旅，在 Codex 里开发笔记应用。开启两项筛选后，Codex 的这两个列表里只显示开发对话和本地项目。旅行计划仍保留在 ChatGPT 里。

| 在 Codex 中隐藏的内容 | 开启筛选后的效果 |
| --- | --- |
| ChatGPT 对话 | “最近”列表中仅显示 Codex 对话 |
| ChatGPT 项目 | “项目”列表中仅显示本地项目 |

**置顶项仍可能出现在 Codex 中。** 筛选仅影响这两个列表的显示方式。账号、数据、搜索结果、置顶状态和访问权限均保持不变。

![开启两项筛选后的 Codex 侧边栏预览](docs/workspace-split-zh-CN.png)

[查看相同设置下的 ChatGPT 预览](docs/workspace-split-zh-CN-chatgpt.png)

## 在 Windows 上使用

本工具面向 Windows 11 x64 上的 ChatGPT 桌面应用。请前往 [GitHub 发布页](https://github.com/qmfvkn/keep-codex-for-code/releases)选择合适的 ZIP 文件。

| 文件 | 适用情况 |
| --- | --- |
| `KeepCodexForCode-1.1.1-win-x64.zip` | 推荐大多数用户选择。已包含 .NET 运行时。 |
| `KeepCodexForCode-1.1.1-win-x64-lite.zip` | 适用于已安装 .NET 10 Desktop Runtime x64 的电脑。 |

1. 登录 Windows 版 ChatGPT，至少打开一次 Codex。
2. 解压 ZIP 文件，运行 **KeepCodexForCode.exe**。首次启动时，工具会跟随 Windows 显示语言。支持韩语、简体中文、英语和日语，其他语言默认使用英语。手动选择的语言会保存在本机。
3. 选择一项筛选，或点击**全部开启**。在 **Codex** 和 **ChatGPT** 预览之间切换，对比效果。预览中使用的名称均为虚构。
4. 保存工作，完全退出 ChatGPT 和 Codex 桌面应用，包括系统托盘中的实例。只要有一个应用仍在运行，就无法应用或还原设置。
5. 点击**应用**，重新打开 ChatGPT 并切换到 Codex。此时可以关闭设置工具。

## 重新显示内容或还原设置

- 若只想重新显示一类内容，请关闭对应筛选，退出桌面应用后点击**应用**。
- 若要恢复首次修改前的设置，请退出桌面应用，点击**还原**并确认。原本不存在的设置项将被移除。
- 切换账号或在其他地方修改筛选后，请点击**重新读取**。尚未应用的选择会被重置。

## 本机上的更改

本工具由第三方独立开发，与 OpenAI 无关联。开发时核对的 Windows 版 ChatGPT 应用包版本为 `26.1218.6710.0`。应用更新后，内部设置格式可能发生变化。

- 工具仅修改 `%USERPROFILE%\.codex\.codex-global-state.sqlite` 中当前账号的两项设置，即 `sidebar-recent-chat-source:codex` 和 `sidebar-project-filters:codex`。
- 工具将账号的内部标识以及两项筛选修改前后的值备份至 `%LOCALAPPDATA%\CodexChatGPTWorkspaceSplit`。如果没有当前版本的备份，工具会查找 1.0 版的备份。
- 工具不会读取对话正文或登录令牌，无需联网、开启调试端口或在后台常驻。
- 如果无法确认设置格式与账号信息，工具将停止写入。反馈问题时，请仅提供应用版本和错误消息。设置文件与备份中含有账号信息，请勿公开。

## 从源码构建

在 Windows x64 上安装 .NET 10 SDK 和 PowerShell 7，在仓库根目录运行以下命令。

```powershell
./build.ps1
```

脚本会使用临时数据库测试两个版本，并将 ZIP 文件和 `SHA256SUMS.txt` 写入 `dist` 目录。

[验证方法](docs/verification.md#简体中文) · [发布说明](RELEASE_NOTES.md#简体中文) · [快速指南](USAGE.zh-CN.txt)
