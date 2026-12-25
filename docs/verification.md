# Keep Codex for Code · 1.1.1

[한국어](#한국어) · [简体中文](#简体中文) · [English](#english) · [日本語](#日本語)

```powershell
./build.ps1
dotnet run --project tools/Check.csproj -c Release
dotnet run --project tools/Check.csproj -c Release -- portable
```

## 한국어

Windows x64에 .NET 10 SDK와 PowerShell 7을 설치하고 저장소 최상위 폴더에서 위 명령을 순서대로 실행하세요.

1. 빌드 스크립트는 두 배포판의 실행 파일을 각각 `--self-test`로 실행합니다. 임시 SQLite 파일과 가상 계정으로 필터 조합, 원래 없던 값의 복원, 계정 전환, 외부 변경, 손상된 백업, 앱 실행 중 저장 방지와 트랜잭션 취소를 검사합니다. ChatGPT 쪽 설정과 고정 목록의 접힘 상태도 비교합니다.
2. 두 번째 명령은 런타임 포함판을, 세 번째 명령은 경량판을 별도 Windows 데스크톱에서 실행합니다. 입력 화면을 전환하거나 마우스를 움직이지 않습니다. 격리된 환경을 확인할 수 없으면 화면 검사를 중단합니다.
3. 실제 창의 네 변과 네 모서리에서 크기 조절 영역과 크기 변화를 확인하고 최대화와 복원을 검사합니다. 네 언어에서 필터 선택 유지, 좁은 창의 세로 배치, 최소 크기 스크롤과 복원 확인 버튼을 점검합니다.
4. 각 필터에 따라 Codex 미리보기가 바뀌고 네 가지 조합에서 ChatGPT 미리보기가 그대로인지 렌더링된 픽셀로 비교합니다.

결과와 캡처는 `test-results`에 저장됩니다. 다음 화면 검사에서 같은 이름의 파일을 덮어씁니다. 이 검사는 설정 도구와 예시 데이터를 대상으로 합니다. 실제 ChatGPT 앱 화면과 향후 버전의 호환성은 별도 확인이 필요합니다.

빌드 후 창을 열지 않고 제목과 배치만 검사하려면 아래 명령을 실행하세요. 네 언어의 미리보기 8장을 메모리에서 렌더링합니다. 실제 창의 크기 조절과 최대화는 별도 검사입니다.

`./dist/portable/KeepCodexForCode.exe --render-previews test-results/previews`

[README로 돌아가기](../README.md)

## 简体中文

在 Windows x64 上安装 .NET 10 SDK 和 PowerShell 7，然后在仓库根目录按顺序运行上方命令。

1. 构建脚本使用 `--self-test` 分别运行两个版本的可执行文件。测试使用临时 SQLite 文件和模拟账号，覆盖筛选组合、恢复原本不存在的设置、切换账号、外部修改、备份损坏、应用运行时禁止写入及事务回滚。测试还会核对 ChatGPT 视图的设置和置顶列表的折叠状态。
2. 第二条命令测试标准版，第三条命令测试精简版。测试在独立的 Windows 桌面中运行，不切换当前输入桌面，也不移动鼠标。若无法确认桌面已隔离，界面测试将停止。
3. 测试检查窗口四边和四角的缩放区域及实际尺寸变化，以及最大化和还原功能。每种语言都会检查筛选选择是否保留、窄窗口中的纵向布局、最小尺寸下的滚动和还原确认按钮。
4. 测试比较渲染后的像素，确认每项筛选都能改变 Codex 预览，而 ChatGPT 预览在四种组合下保持一致。

报告和截图保存在 `test-results` 中。下一次界面测试将覆盖同名文件。测试范围限于设置工具和示例数据。实际 ChatGPT 界面及未来版本的兼容性需要另行确认。

构建后，运行以下命令即可在不打开窗口的情况下检查标题和布局，并在内存中渲染四种语言的八张预览图。实际窗口的缩放和最大化需另行检查。

`./dist/portable/KeepCodexForCode.exe --render-previews test-results/previews`

[返回自述文件](../README.zh-CN.md)

## English

On Windows x64, install the .NET 10 SDK and PowerShell 7. Run the commands above in order from the repository root.

1. The build script runs both executables with `--self-test`. Temporary SQLite files and simulated accounts cover filter combinations, restoring originally absent keys, account switches, external changes, corrupt backups, blocking writes while the app runs and transaction rollback. Tests also check that the ChatGPT view settings and the collapsed state of the pinned section stay the same.
2. The second command tests the bundled build and the third tests the lite build. The runner creates a separate Windows desktop. It never switches your input desktop or moves your pointer. The window checks stop if isolation can’t be confirmed.
3. The runner checks resize targets and actual size changes on all four edges and corners, then tests maximize and restore. It checks that the filter choices survive language changes and checks the stacked layout, minimum-size scrolling and restore confirmation in all four languages.
4. Pixel comparisons verify that each filter changes the Codex preview and that the ChatGPT preview stays the same across all four filter combinations.

Reports and screenshots go to `test-results`. Each window check overwrites matching files from the previous run. These tests cover the tool and sample data. The live ChatGPT interface and compatibility with future versions require separate verification.

After building, run this command to check the title and layout without opening a window. It renders eight previews in four languages in memory. Native resizing and maximizing require a separate test.

`./dist/portable/KeepCodexForCode.exe --render-previews test-results/previews`

[Back to the README](../README.en.md)

## 日本語

Windows x64 に .NET 10 SDK と PowerShell 7 をインストールし、リポジトリのルートで上記のコマンドを順に実行してください。

1. ビルドスクリプトは両方の配布版を `--self-test` 付きで実行します。一時 SQLite ファイルとテスト用アカウントを使い、フィルターの組み合わせ、元々なかった設定の復元、アカウントの切り替え、外部からの変更、破損したバックアップ、アプリ実行中の書き込み防止、トランザクションのロールバックを検査します。ChatGPT 側の設定とピン留め欄の折りたたみ状態も確認します。
2. 2 番目のコマンドはランタイム同梱版、3 番目は軽量版を別の Windows デスクトップでテストします。入力中のデスクトップの切り替えやマウスの移動は行いません。隔離を確認できない場合は画面テストを中止します。
3. 実際のウィンドウの四辺と四隅でサイズ変更領域と寸法の変化を確認し、最大化と元のサイズへの復元を検査します。言語を切り替えてもフィルターの選択が維持されることを確認し、4 言語で狭いウィンドウでの縦配置、最小サイズでのスクロール、復元の確認ボタンを検査します。
4. 描画後のピクセルを比較し、各フィルターで Codex のプレビューが変化し、4 通りの組み合わせで ChatGPT のプレビューが変わらないことを確認します。

結果とスクリーンショットは `test-results` に保存されます。次回の画面テストで同名のファイルは上書きされます。対象は設定ツールとサンプルデータです。実際の ChatGPT の画面や将来のバージョンとの互換性は別途確認が必要です。

ビルド後、次のコマンドでウィンドウを開かずにタイトルとレイアウトを確認できます。4 言語のプレビューを計 8 枚、メモリ上で描画します。実際のウィンドウのサイズ変更と最大化は別途確認してください。

`./dist/portable/KeepCodexForCode.exe --render-previews test-results/previews`

[README に戻る](../README.ja.md)
