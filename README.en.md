[한국어](README.md) · [简体中文](README.zh-CN.md) · **English** · [日本語](README.ja.md)

# Keep Codex for Code

**Hide ChatGPT chats and projects from your Codex sidebar. Keep them in ChatGPT.**

For example, if you plan a trip to Jeju in ChatGPT and build a notes app in Codex, turn on both filters to keep the two lists focused on your development chats and local projects. Your trip plans stay in ChatGPT.

| What to hide in Codex | What you’ll see with the filter on |
| --- | --- |
| ChatGPT chats | Only Codex chats in Recents |
| ChatGPT projects | Only local projects in Projects |

**Pinned items may still appear in Codex.** The filters affect only these two lists. Your account, data, search results, pins and access permissions stay the same.

![Preview of the Codex sidebar with both filters enabled](docs/workspace-split-en.png)

[See the ChatGPT preview with the same settings](docs/workspace-split-en-chatgpt.png)

## Get started on Windows

Designed for the ChatGPT desktop app on Windows 11 x64. Choose a ZIP from [GitHub Releases](https://github.com/qmfvkn/keep-codex-for-code/releases).

| File | When to choose it |
| --- | --- |
| `KeepCodexForCode-1.1.1-win-x64.zip` | Recommended for most people. Includes the .NET runtime. |
| `KeepCodexForCode-1.1.1-win-x64-lite.zip` | Choose this if you already have .NET 10 Desktop Runtime x64. |

1. Sign in to ChatGPT for Windows and open Codex once.
2. Extract the ZIP and run **KeepCodexForCode.exe**. The tool uses your Windows language on first launch. It supports Korean, Simplified Chinese, English and Japanese, with English as the fallback. Your manual selection is saved on this PC.
3. Turn on one filter or select **Enable both**. Switch between the **Codex** and **ChatGPT** previews to compare them. The previews use fictional names.
4. Save your work and fully quit the ChatGPT and Codex desktop apps, including any system tray instances. You can’t apply or restore settings while either app is running.
5. Select **Apply**, reopen ChatGPT and switch to Codex. You can close the tool.

## Show items again or restore your settings

- To bring back just one category, turn off its filter, quit the desktop apps and select **Apply**.
- To restore your settings from before the first change, quit the desktop apps, select **Restore** and confirm. The tool removes any settings that were originally absent.
- If you switch accounts or change a filter elsewhere, select **Reload**. This discards any choices you haven’t applied yet.

## What changes on this PC

This independent tool is unaffiliated with OpenAI. The ChatGPT for Windows package checked during development was `26.1218.6710.0`. App updates may change the internal settings format.

- It changes only `sidebar-recent-chat-source:codex` and `sidebar-project-filters:codex` for the current account in `%USERPROFILE%\.codex\.codex-global-state.sqlite`.
- It backs up the internal account identifier and the before-and-after values of both filters in `%LOCALAPPDATA%\CodexChatGPTWorkspaceSplit`. If there’s no current backup, it looks for one from version 1.0.
- It doesn’t read chat messages or login tokens. It needs no network connection, debugging port or background service.
- It won’t save changes if it can’t identify a compatible settings store and account. When reporting problems, share only the app version and the error message. Settings files and backups contain account information.

## Build from source

On Windows x64, install the .NET 10 SDK and PowerShell 7, then run the following command from the repository root.

```powershell
./build.ps1
```

The script tests both builds against temporary databases and writes the ZIPs and `SHA256SUMS.txt` to `dist`.

[Verification](docs/verification.md#english) · [Release notes](RELEASE_NOTES.md#english) · [Quick guide](USAGE.en.txt)
