using System.Globalization;
using System.IO;
using System.Windows;

namespace WorkspaceSplit;

// The app has one window. Static labels and backend errors use the same selection.
internal static class L
{
    static string Code { get; set; } = SystemLanguage(CultureInfo.CurrentUICulture);
    static string PreferencePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CodexChatGPTWorkspaceSplit", "language.txt");

    static string SystemLanguage(CultureInfo culture) => culture.TwoLetterISOLanguageName switch
    {
        "ko" => "ko", "zh" => "zh-CN", "ja" => "ja", _ => "en"
    };

    static bool Supported(string? code) => code is "ko" or "zh-CN" or "en" or "ja";

    public static string Preferred() => Read(PreferencePath, CultureInfo.CurrentUICulture);

    static string Read(string path, CultureInfo system)
    {
        try
        {
            using var file = File.OpenRead(path);
            if (file.Length <= 32)
            {
                using var reader = new StreamReader(file);
                string value = reader.ReadToEnd().Trim();
                if (Supported(value)) return value;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return SystemLanguage(system);
    }

    public static bool Remember(string code) => Save(PreferencePath, code);

    static bool Save(string path, string code)
    {
        if (!Supported(code)) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, code);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    internal static void TestPreferences()
    {
        using var scratch = new TemporaryPreference();
        string file = scratch.PathName;
        foreach (var (culture, expected) in new[] {
            ("ko-KR", "ko"), ("zh-Hans", "zh-CN"), ("en-US", "en"), ("ja-JP", "ja"), ("fr-FR", "en") })
        {
            File.WriteAllText(file, "invalid");
            var system = CultureInfo.GetCultureInfo(culture);
            if (Read(file, system) != expected || !Save(file, expected) ||
                Read(file, CultureInfo.InvariantCulture) != expected || Save(file, "invalid"))
                throw new InvalidDataException("Language preference failed for " + culture);
        }
    }

    sealed class TemporaryPreference : IDisposable
    {
        internal string PathName { get; } = Path.GetTempFileName();
        public void Dispose() => File.Delete(PathName);
    }

    internal static string Text(string ko, string en, string zh, string ja) => Code switch
    {
        "ko" => ko, "zh-CN" => zh, "ja" => ja, _ => en
    };

    internal static void Load(ResourceDictionary r, string code)
    {
        if (!Supported(code)) throw new ArgumentOutOfRangeException(nameof(code));
        Code = code;
        r["WindowTitle"] = "Keep Codex for Code";
        r["ChooseLanguage"] = Text("표시 언어", "Display language", "显示语言", "表示言語");
        r["Heading"] = Text("Codex 사이드바 설정", "Codex sidebar settings", "Codex 侧边栏设置", "Codex のサイドバー設定");
        r["Intro"] = Text("ChatGPT에서 만든 대화와 프로젝트를 Codex 작업 화면에서만 숨겨요.",
            "Hide ChatGPT chats and projects from your Codex sidebar. Keep them in ChatGPT.",
            "只在 Codex 侧边栏中隐藏 ChatGPT 对话和项目，ChatGPT 中的显示保持不变。",
            "ChatGPT のチャットやプロジェクトを、Codex のサイドバーでのみ非表示にします。");
        r["ChooseItems"] = Text("숨길 항목", "What to hide", "隐藏哪些内容", "非表示にする項目");
        r["EnableBoth"] = Text("모두 켜기", "Enable both", "全部开启", "両方オン");
        r["Chats"] = Text("ChatGPT 대화", "ChatGPT chats", "ChatGPT 对话", "ChatGPT のチャット");
        r["HideChats"] = Text("ChatGPT 대화 숨기기", "Hide ChatGPT chats", "隐藏 ChatGPT 对话", "ChatGPT のチャットを非表示にする");
        r["ChatsHint"] = Text("최근 항목에 Codex 대화만 표시해요.", "Show only Codex chats in Recents.",
            "“最近”中只显示 Codex 对话。", "「最近」には Codex のチャットだけを表示します。");
        r["ChatProjects"] = Text("ChatGPT 프로젝트", "ChatGPT projects", "ChatGPT 项目", "ChatGPT のプロジェクト");
        r["HideProjects"] = Text("ChatGPT 프로젝트 숨기기", "Hide ChatGPT projects", "隐藏 ChatGPT 项目", "ChatGPT のプロジェクトを非表示にする");
        r["ProjectsHint"] = Text("프로젝트 목록에 로컬 프로젝트만 표시해요.", "Show only local projects in Projects.",
            "“项目”中只显示本地项目。", "「プロジェクト」にはローカルのものだけを表示します。");
        r["NoteTitle"] = Text("대화 기록과 고정 상태는 그대로", "Your history and pins stay intact",
            "保留历史记录和置顶状态", "履歴とピン留めはそのまま");
        r["Note"] = Text("ChatGPT 화면은 바뀌지 않아요.\n고정한 항목은 Codex에서도 보일 수 있어요.",
            "Nothing is deleted or unpinned. Pinned items may still appear in Codex.",
            "不会删除对话或取消置顶。置顶内容仍可能出现在 Codex 中。",
            "履歴の削除やピン留めの解除は行いません。ピン留めした項目は Codex にも表示されることがあります。");
        r["Sample"] = Text("예시 데이터", "Sample data", "示例数据", "サンプル");
        r["PreviewTitle"] = Text("사이드바 미리보기", "Sidebar preview", "侧边栏预览", "サイドバーのプレビュー");
        r["Projects"] = Text("프로젝트", "Projects", "项目", "プロジェクト");
        r["Recents"] = Text("최근 항목", "Recents", "最近", "最近");
        r["Site"] = Text("포트폴리오 웹사이트", "Portfolio website", "个人作品集网站", "ポートフォリオサイト");
        r["NotesApp"] = Text("메모 앱", "Notes app", "笔记应用", "メモアプリ");
        r["Trip"] = Text("제주 여행 계획", "Trip to Jeju", "济州岛旅行计划", "済州島の旅行計画");
        r["Search"] = Text("검색 결과 정렬 수정", "Fix search result sorting", "修复搜索结果排序", "検索結果の並び順を修正");
        r["DarkMode"] = Text("다크 모드 색상 조정", "Adjust dark mode colors", "调整深色模式配色", "ダークモードの配色を調整");
        r["Recipes"] = Text("주말 요리 추천", "Weekend recipes", "周末食谱推荐", "週末のレシピ");
        r["ReloadLabel"] = Text("다시 읽기", "Reload", "重新读取", "再読み込み");
        r["ReloadHint"] = Text("저장된 설정을 다시 읽습니다.", "Reload the saved settings.", "重新读取已保存的设置。", "保存済みの設定を読み込み直します。");
        r["ApplyLabel"] = Text("적용", "Apply", "应用", "適用");
        r["RestoreHint"] = Text("이 도구로 변경하기 전의 설정을 복원합니다.", "Restore the settings from before your first change.",
            "还原首次使用此工具更改之前的设置。", "このツールで最初に変更する前の設定に戻します。");
    }
}
