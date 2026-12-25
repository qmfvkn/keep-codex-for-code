**한국어** · [简体中文](README.zh-CN.md) · [English](README.en.md) · [日本語](README.ja.md)

# Keep Codex for Code

**Codex 사이드바에서 ChatGPT 대화와 프로젝트를 숨기세요. ChatGPT에서는 그대로 볼 수 있어요.**

예를 들어 ChatGPT에서 제주 여행을 계획하고 Codex에서 메모 앱을 만든다면, 두 필터를 켰을 때 Codex의 두 목록에는 개발 대화와 로컬 프로젝트만 남습니다. 여행 계획은 ChatGPT에 그대로 있습니다.

| Codex에서 숨길 항목 | 필터를 켠 뒤 |
| --- | --- |
| ChatGPT 대화 | 최근 항목에 Codex 대화만 표시됩니다. |
| ChatGPT 프로젝트 | 프로젝트 목록에 로컬 프로젝트만 표시됩니다. |

**고정 항목은 Codex에도 보일 수 있습니다.** 이 도구는 두 목록의 표시만 바꿉니다. 계정과 데이터는 그대로이며 검색 결과, 고정 상태, 접근 권한은 바뀌지 않습니다.

![두 필터를 켰을 때의 Codex 사이드바 예시](docs/workspace-split-ko.png)

[같은 설정에서 ChatGPT 화면 예시 보기](docs/workspace-split-ko-chatgpt.png)

## Windows에서 시작하기

Windows 11 x64의 ChatGPT 데스크톱 앱을 기준으로 만들었습니다. [GitHub 릴리스](https://github.com/qmfvkn/keep-codex-for-code/releases)에서 PC에 맞는 ZIP을 선택하세요.

| 파일 | 선택 기준 |
| --- | --- |
| `KeepCodexForCode-1.1.1-win-x64.zip` | 처음 쓰는 분께 권장합니다. .NET이 포함되어 있습니다. |
| `KeepCodexForCode-1.1.1-win-x64-lite.zip` | .NET 10 Desktop Runtime x64가 이미 설치되어 있을 때 선택하세요. |

1. Windows용 ChatGPT에 로그인하고 Codex를 한 번 엽니다.
2. ZIP을 풀고 **KeepCodexForCode.exe**를 실행합니다. 처음에는 Windows 표시 언어를 따릅니다. 한국어, 중국어 간체, 영어, 일본어를 지원하며 다른 언어에서는 영어로 열립니다. 직접 고른 언어는 이 PC에 저장됩니다.
3. **모두 켜기**를 누르거나 원하는 필터만 켭니다. **Codex**와 **ChatGPT** 미리보기를 번갈아 확인합니다. 예시에는 가상의 이름만 사용합니다.
4. 작업을 저장한 뒤 알림 영역에서도 ChatGPT와 Codex 데스크톱 앱을 완전히 종료합니다. 앱이 실행 중이면 적용과 복원이 잠깁니다.
5. **적용**을 누르고 ChatGPT를 다시 열어 Codex로 전환합니다. 설정 도구는 종료해도 됩니다.

## 다시 표시하거나 되돌리기

- 한 종류만 다시 보려면 해당 필터를 끄고 데스크톱 앱을 종료한 상태에서 **적용**을 누릅니다.
- 처음 변경하기 전의 값으로 복원하려면 데스크톱 앱을 종료하고 **되돌리기**를 누른 뒤 확인합니다. 원래 없던 설정은 다시 제거됩니다.
- 계정을 바꾸거나 다른 곳에서 필터를 변경했다면 **다시 읽기**를 누르세요. 아직 적용하지 않은 선택은 초기화됩니다.

## 이 PC에서 바뀌는 내용

OpenAI와 제휴하지 않은 비공식 도구입니다. 개발 시 확인한 Windows용 ChatGPT 패키지는 `26.1218.6710.0`입니다. 앱 업데이트로 내부 설정 형식이 달라질 수 있습니다.

- `%USERPROFILE%\.codex\.codex-global-state.sqlite`에서 현재 계정의 `sidebar-recent-chat-source:codex`와 `sidebar-project-filters:codex`만 변경합니다.
- `%LOCALAPPDATA%\CodexChatGPTWorkspaceSplit`에 계정별 내부 식별값과 두 필터의 변경 전후 값을 백업합니다. 현재 백업이 없으면 1.0 버전의 백업을 읽습니다.
- 대화 본문과 로그인 토큰을 읽지 않습니다. 네트워크 연결, 디버그 포트, 백그라운드 상주가 필요 없습니다.
- 호환되는 설정이나 계정을 확인할 수 없으면 저장하지 않습니다. 문제를 신고할 때는 앱 버전과 오류 메시지만 공유해 주세요. 설정 파일과 백업에는 계정 정보가 들어 있습니다.

## 소스에서 빌드하기

Windows x64에 .NET 10 SDK와 PowerShell 7을 설치한 뒤 저장소 최상위 폴더에서 실행합니다.

```powershell
./build.ps1
```

두 배포판을 임시 데이터베이스로 검사하고 ZIP과 `SHA256SUMS.txt`를 `dist` 폴더에 만듭니다.

[검증 방법](docs/verification.md#한국어) · [릴리스 안내](RELEASE_NOTES.md#한국어) · [간단 사용법](USAGE.ko.txt)
