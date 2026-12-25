using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using static WorkspaceSplit.L;
using System.Windows.Threading;

namespace WorkspaceSplit;

internal partial class MainWindow : Window
{
    readonly SidebarSettings? settings;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
    Snapshot? current;
    bool running;
    bool dirty;
    bool updating;
    bool confirmRestore;
    static readonly Brush Normal = new SolidColorBrush(Color.FromRgb(0, 125, 100));
    static readonly Brush Attention = new SolidColorBrush(Color.FromRgb(195, 114, 20));

    public MainWindow(bool sample)
    {
        InitializeComponent();
        LocalePicker.SelectedValue = sample ? "ko" : L.Preferred();
        Localize((string)LocalePicker.SelectedValue);
        LocalePicker.SelectionChanged += ChangeLanguage;
        SizeChanged += (_, _) => ArrangePanels(ActualWidth);
        RecentToggle.Checked += ChoiceChanged;
        RecentToggle.Unchecked += ChoiceChanged;
        ProjectsToggle.Checked += ChoiceChanged;
        ProjectsToggle.Unchecked += ChoiceChanged;
        CodexView.Checked += ChoiceChanged;
        ChatView.Checked += ChoiceChanged;
        if (sample)
        {
            Display(new Snapshot(false, false, true));
            return;
        }

        settings = new SidebarSettings();
        Reload(this, new RoutedEventArgs());
        timer.Tick += (_, _) => {
            var now = SidebarSettings.DesktopRunning();
            if (now == running) return;
            running = now;
            UpdateControls();
        };
        timer.Start();
        Closed += (_, _) => timer.Stop();
    }

    void Localize(string code)
    {
        L.Load(Resources, code);
        Language = XmlLanguage.GetLanguage(code);
        FontFamily = new FontFamily(code switch
        {
            "zh-CN" => "Segoe UI, Microsoft YaHei UI, Microsoft YaHei",
            "ja" => "Segoe UI, Yu Gothic UI, Meiryo UI",
            _ => "Segoe UI, Malgun Gothic"
        });
    }

    void ChangeLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (LocalePicker.SelectedValue is not string code) return;
        Localize(code);
        // Never discard pending edits while switching languages.
        confirmRestore = false;
        if (current == null && settings != null) Reload(sender, e);
        else UpdateControls();
        if (settings != null && !L.Remember(code))
            Notice(Text("선택한 언어를 저장하지 못해 이번에만 적용해요.",
                "Could not save the language. It will apply to this session only.",
                "无法保存语言选择，仅本次使用有效。",
                "言語を保存できないため、今回のみ適用します。"), true);
    }

    internal void ArrangePanels(double width)
    {
        bool stacked = width < 798;
        bool narrow = width < 630;
        double side = narrow ? 16 : 30;
        Grid.SetRow(Brand, narrow ? 1 : 0);
        Grid.SetColumn(Brand, narrow ? 0 : 1);
        Grid.SetColumnSpan(Brand, narrow ? 3 : 1);
        Brand.Margin = narrow ? new Thickness(0, 12, 0, 0) : new Thickness(0, 0, 10, 0);
        Brand.FontSize = narrow ? 16 : 19;
        RefreshButton.Padding = RestoreButton.Padding = new Thickness(narrow ? 10 : 16, 9, narrow ? 10 : 16, 9);
        ApplyButton.MinWidth = narrow ? 75 : 92;
        ApplyButton.Padding = new Thickness(narrow ? 12 : 23, 9, narrow ? 12 : 23, 9);
        Body.Margin = new Thickness(side, 25, side, 16);
        Footer.Margin = new Thickness(side, 13, side, 17);
        Grid.SetRow(Preview, stacked ? 1 : 0);
        Grid.SetColumn(Preview, stacked ? 0 : 1);
        Grid.SetColumnSpan(Filters, stacked ? 2 : 1);
        Grid.SetColumnSpan(Preview, stacked ? 2 : 1);
        Preview.Margin = stacked ? new Thickness(0, 15, 0, 0) : new Thickness(18, 0, 0, 0);
    }

    void Display(Snapshot? state)
    {
        updating = true;
        current = state;
        RecentToggle.IsChecked = state?.Recents ?? true;
        ProjectsToggle.IsChecked = state?.Projects ?? true;
        updating = false;
        ChoiceChanged(this, new RoutedEventArgs());
    }

    void ChoiceChanged(object sender, RoutedEventArgs e)
    {
        if (updating || !IsInitialized) return;
        confirmRestore = false;
        bool chat = ChatView.IsChecked == true;
        LocalProject1.Visibility = LocalProject2.Visibility = LocalThread1.Visibility = LocalThread2.Visibility =
            chat ? Visibility.Collapsed : Visibility.Visible;
        GptProject.Visibility = chat || ProjectsToggle.IsChecked != true ? Visibility.Visible : Visibility.Collapsed;
        GptThread.Visibility = chat || RecentToggle.IsChecked != true ? Visibility.Visible : Visibility.Collapsed;
        dirty = current != null && (current.Recents != RecentToggle.IsChecked || current.Projects != ProjectsToggle.IsChecked);
        UpdateControls();
    }

    void EnableAll(object sender, RoutedEventArgs e)
    {
        RecentToggle.IsChecked = ProjectsToggle.IsChecked = CodexView.IsChecked = true;
        ChoiceChanged(sender, e);
    }

    void Notice(string text, bool warning = false)
    {
        Status.Text = text;
        StatusDot.Fill = warning ? Attention : Normal;
    }

    void UpdateControls()
    {
        RestoreButton.Content = confirmRestore
            ? Text("복원 확인", "Confirm", "确认还原", "復元を確定")
            : Text("되돌리기", "Restore", "还原", "元に戻す");
        RestoreButton.IsEnabled = current?.CanRestore == true && !running;
        ApplyButton.IsEnabled = !running && dirty && !confirmRestore;
        if (current == null)
            Notice(Text("설정을 읽지 못해 예시만 표시해요. 앱에 로그인한 뒤 다시 읽어 주세요.",
                "Preview only. Sign in to the desktop app and reload the settings.",
                "无法读取设置，仅显示示例。请登录桌面应用后重新读取。",
                "設定を読み込めないため、サンプルのみ表示中です。アプリにログインして再読み込みしてください。"), true);
        else if (running)
            Notice(Text("적용하거나 되돌리려면 작업을 저장하고 트레이에서 ChatGPT와 Codex를 완전히 종료해 주세요.",
                "Save your work and quit ChatGPT and Codex from the system tray before applying or restoring.",
                "请先保存工作并从系统托盘完全退出 ChatGPT 和 Codex，再应用或还原设置。",
                "作業を保存し、タスクトレイから ChatGPT と Codex を完全に終了すると、設定を適用または復元できます。"), true);
        else if (confirmRestore)
            Notice(Text("처음 변경하기 전으로 되돌리려면 ‘복원 확인’을 누르세요.",
                "Select Confirm to restore the settings from before your first change.",
                "点击“确认还原”可恢复首次更改前的设置。",
                "最初の変更前に戻すには「復元を確定」を押してください。"), true);
        else if (dirty)
            Notice(Text("적용하면 다음에 Codex를 열 때부터 반영돼요.",
                "Select Apply to see these changes the next time you open Codex.",
                "点击“应用”后，下次打开 Codex 时生效。",
                "「適用」を押すと、次に Codex を開いたときに反映されます。"));
        else
            Notice(Text("저장된 설정을 표시하고 있어요.", "Showing saved settings.",
                "正在显示已保存的设置。", "保存済みの設定を表示しています。"));
    }

    void Reload(object sender, RoutedEventArgs e)
    {
        if (settings == null) return;
        try
        {
            running = SidebarSettings.DesktopRunning();
            Display(settings.Inspect());
        }
        catch (Exception ex) { Display(null); Error(ex); }
    }

    void Error(Exception ex) => Notice(ex switch
    {
        InvalidOperationException or InvalidDataException => ex.Message,
        UnauthorizedAccessException => Text("설정 파일이나 백업 폴더의 접근 권한을 확인해 주세요.",
            "Check access to the settings file and backup folder.",
            "请检查设置文件和备份文件夹的访问权限。", "設定ファイルとバックアップフォルダーのアクセス権を確認してください。"),
        IOException => Text("파일을 읽거나 쓸 수 없어요. 디스크 여유 공간과 사용 중인 앱을 확인해 주세요.",
            "Could not read or write the file. Check free space and close apps using the file.",
            "无法读写文件。请检查磁盘空间并关闭占用文件的应用。", "ファイルを読み書きできません。空き容量と使用中のアプリを確認してください。"),
        _ => Text("호환되는 설정을 찾지 못했어요. Windows용 ChatGPT 버전을 확인해 주세요.",
            "Compatible settings were not found. Check your version of ChatGPT for Windows.",
            "找不到兼容的设置。请检查 Windows 版 ChatGPT 的版本。", "対応する設定が見つかりません。Windows 版 ChatGPT のバージョンを確認してください。")
    }, true);

    void Apply(object sender, RoutedEventArgs e) => Save(false);

    void Restore(object sender, RoutedEventArgs e)
    {
        if (confirmRestore) Save(true);
        else
        {
            confirmRestore = true;
            UpdateControls();
        }
    }

    void Save(bool restore)
    {
        if (settings == null || current == null) return;
        try
        {
            var saved = restore ? settings.Restore() :
                settings.Apply(RecentToggle.IsChecked == true, ProjectsToggle.IsChecked == true);
            Display(saved);
            Notice(restore
                ? Text("이전 설정을 복원했어요. 이제 ChatGPT를 열어도 돼요.",
                    "Settings restored. You can reopen ChatGPT now.",
                    "已还原设置。现在可以重新打开 ChatGPT。", "設定を復元しました。ChatGPT を開いてください。")
                : Text("설정을 적용했어요. ChatGPT를 다시 열고 Codex를 확인하세요.",
                    "Settings applied. Reopen ChatGPT and check Codex.",
                    "已应用设置。请重新打开 ChatGPT 并查看 Codex。", "設定を適用しました。ChatGPT を開き直して Codex を確認してください。"));
        }
        catch (Exception ex)
        {
            confirmRestore = false;
            UpdateControls();
            Error(ex);
        }
    }
}
