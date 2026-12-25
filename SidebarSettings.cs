using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace WorkspaceSplit;

internal sealed record Snapshot(bool Recents, bool Projects, bool CanRestore);

internal sealed class SidebarSettings
{
    internal const string OwnerKey = "electron-renderer-content-owner";
    internal const string RecentKey = "sidebar-recent-chat-source:codex";
    internal const string ProjectKey = "sidebar-project-filters:codex";
    private const string LocalOnly = """{"chatgpt":false,"codex":true}""";
    private const string BothProjects = """{"chatgpt":true,"codex":true}""";

    readonly string dbPath;
    readonly string backupFolder;
    readonly string? legacyBackupFolder;
    readonly Func<bool> running;
    string? lastOwner;
    FilterValues? lastValues;

    public SidebarSettings() : this(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex", ".codex-global-state.sqlite"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexChatGPTWorkspaceSplit"),
        DesktopRunning,
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexFocus")) { }

    internal SidebarSettings(string database, string backupDirectory, Func<bool> isRunning, string? legacyDirectory = null)
        => (dbPath, backupFolder, running, legacyBackupFolder) = (database, backupDirectory, isRunning, legacyDirectory);

    public static bool DesktopRunning()
    {
        foreach (string name in new[] { "ChatGPT", "Codex" })
        {
            var processes = Process.GetProcessesByName(name);
            try
            {
                foreach (var process in processes)
                {
                    try
                    {
                        var path = process.MainModule?.FileName;
                        if (path is null || IsDesktopPath(path)) return true;
                    }
                    catch (InvalidOperationException) { } // Process exited during enumeration.
                    catch (Win32Exception) { return true; } // Unknown process identity. Do not write.
                }
            }
            finally { foreach (var process in processes) process.Dispose(); }
        }
        return false;
    }

    internal static bool IsDesktopPath(string path) =>
        path.EndsWith(@"\ChatGPT.exe", StringComparison.OrdinalIgnoreCase) ||
        path.EndsWith(@"\app\Codex.exe", StringComparison.OrdinalIgnoreCase);

    public Snapshot Inspect() => Run(null, false);
    public Snapshot Apply(bool recents, bool projects) => Change((recents, projects));
    public Snapshot Restore() => Change(null);

    Snapshot Change((bool, bool)? switches)
    {
        // Retain the 1.0 mutex so both versions serialize changes through the final commit.
        using var gate = new Mutex(false, @"Local\CodexFocus.Settings");
        try
        {
            if (!gate.WaitOne(0)) throw new InvalidOperationException(L.Text(
                "다른 창에서 설정을 저장 중이에요. 잠시 후 다시 시도하세요.",
                "Another window is saving settings. Try again in a moment.",
                "另一个窗口正在保存设置。请稍后重试。",
                "別のウィンドウで設定を保存中です。しばらくしてからもう一度お試しください。"));
        }
        catch (AbandonedMutexException) { } // This thread now owns the mutex.
        try { return Run(switches, switches == null); }
        finally { gate.ReleaseMutex(); }
    }

    void CheckClosed()
    {
        if (running()) throw new InvalidOperationException(L.Text(
            "작업을 저장하고 시스템 트레이에서 ChatGPT와 Codex 앱을 완전히 종료한 뒤 다시 시도하세요.",
            "Save your work, then quit ChatGPT and Codex from the system tray and try again.",
            "请先保存工作，然后从系统托盘完全退出 ChatGPT 和 Codex，再重试。",
            "作業を保存し、システムトレイから ChatGPT と Codex を完全に終了してからもう一度お試しください。"));
    }

    Snapshot Run((bool recents, bool projects)? switches, bool restore)
    {
        bool write = switches.HasValue || restore;
        if (write) CheckClosed();
        if (!File.Exists(dbPath))
            throw new InvalidOperationException(L.Text(
                "설정 파일을 찾지 못했어요. Windows용 ChatGPT에서 Codex를 한 번 열어 주세요.",
                "Settings file not found. Open Codex once in ChatGPT for Windows.",
                "找不到设置文件。请先在 Windows 版 ChatGPT 中打开一次 Codex。",
                "設定ファイルが見つかりません。Windows 版 ChatGPT で Codex を一度開いてください。"));

        using var db = new PreferenceDb(dbPath, write);
        db.Execute(write ? "BEGIN IMMEDIATE" : "BEGIN");
        // Closing the connection rolls back any uncommitted changes on failure.
        if (db.Scalar("SELECT 'ok' FROM sqlite_master WHERE type='table' AND name='settings'") != "ok" ||
            db.Scalar("SELECT 'trigger' FROM sqlite_master WHERE type='trigger' AND tbl_name='settings' LIMIT 1") != null)
            throw new InvalidDataException(L.Text(
                "지원하지 않는 설정 저장소입니다. 변경하지 않았어요.",
                "This settings database is unsupported. No changes were made.",
                "不支持此设置数据库。未做任何更改。",
                "この設定データベースには対応していません。設定は変更されていません。"));
        var owner = FilterValues.DecodeOwner(db.Read("global", OwnerKey));
        string scope = "electron-owner-atoms:" + owner;
        if (db.Scalar("SELECT 'ok' FROM settings WHERE scope=? LIMIT 1", scope) != "ok")
            throw new InvalidOperationException(L.Text(
                "현재 계정에 저장된 데스크톱 설정이 없어요. Codex를 한 번 열어 주세요.",
                "This account has no desktop settings yet. Open Codex once.",
                "当前账号还没有桌面应用设置。请先打开一次 Codex。",
                "このアカウントにはデスクトップアプリの設定がありません。Codex を一度開いてください。"));
        var current = new FilterValues(db.Read(scope, RecentKey), db.Read(scope, ProjectKey));
        var flags = current.Decode();
        if (write && lastOwner != null && (lastOwner != owner || lastValues != current))
            throw new InvalidOperationException(L.Text(
                "계정 또는 설정이 바뀌었어요. 설정을 다시 읽은 뒤 확인해 주세요.",
                "The account or settings changed. Reload the settings and review them before continuing.",
                "账号或设置已更改。请重新读取设置并确认后再继续。",
                "アカウントまたは設定が変更されました。設定を再読み込みして確認してください。"));

        string backupPath = Path.Combine(backupFolder, owner + ".json");
        string? legacyPath = legacyBackupFolder is null ? null : Path.Combine(legacyBackupFolder, owner + ".json");
        bool hasLegacy = File.Exists(legacyPath);
        var baseline = LoadBaseline(hasLegacy && !File.Exists(backupPath) ? legacyPath! : backupPath, owner, current);
        var next = current;
        if (restore)
        {
            if (baseline == current) throw new InvalidOperationException(L.Text(
                "이 계정에 복원할 변경 사항이 없어요.",
                "There are no changes to restore for this account.",
                "当前账号没有可还原的更改。",
                "このアカウントには元に戻せる変更がありません。"));
            next = baseline;
        }
        else if (switches is { } choice)
        {
            next = new FilterValues(
                choice.recents == flags.recents ? current.Recents : choice.recents ? "\"codex\"" : "\"all\"",
                choice.projects == flags.projects ? current.Projects : choice.projects ? LocalOnly : BothProjects);
        }

        if (next != current)
        {
            if (next.Recents != current.Recents) db.Set(scope, RecentKey, next.Recents);
            if (next.Projects != current.Projects) db.Set(scope, ProjectKey, next.Projects);
            if (db.Read(scope, RecentKey) != next.Recents || db.Read(scope, ProjectKey) != next.Projects)
                throw new InvalidOperationException(L.Text(
                    "저장 결과가 달라 변경을 취소했어요.",
                    "The saved values did not match. Changes were rolled back.",
                    "保存的值与预期不符。已撤销更改。",
                    "保存された値が一致しなかったため、変更を取り消しました。"));
            // Journal both sides of the commit so an interrupted save cannot lose the original.
            SaveBackup(backupPath, new FilterBackup(1, owner, baseline, current, next));
            CheckClosed();
        }
        db.Execute("COMMIT");
        if (next != current)
        {
            // An interrupted cleanup still leaves a valid two-sided journal.
            try
            {
                // Legacy files stay read-only. A completed journal with all three values
                // equal prevents an old backup from becoming active again after Restore.
                if (next == baseline && !hasLegacy) File.Delete(backupPath);
                else if (current != baseline) SaveBackup(backupPath, new FilterBackup(1, owner, baseline, next, next));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        lastOwner = owner;
        lastValues = next;
        flags = next.Decode();
        return new Snapshot(flags.recents, flags.projects, next != baseline);
    }

    static FilterValues LoadBaseline(string path, string owner, FilterValues current)
    {
        if (!File.Exists(path)) return current;
        try
        {
            using var file = File.OpenRead(path);
            if (file.Length is < 1 or > 16384) throw new JsonException();
            var backup = JsonSerializer.Deserialize(file, BackupFormat.Default.FilterBackup);
            if (backup is not { Version: 1, Original: not null, Previous: not null, Applied: not null } ||
                owner != backup.Owner) throw new JsonException();
            backup.Original.Decode();
            backup.Previous.Decode();
            backup.Applied.Decode();
            // A subsequent change made in the desktop app belongs to the user.
            static string? Keep(string? actual, string? original, string? previous, string? applied) =>
                actual == previous || actual == applied ? original : actual;
            return new FilterValues(
                Keep(current.Recents, backup.Original.Recents, backup.Previous.Recents, backup.Applied.Recents),
                Keep(current.Projects, backup.Original.Projects, backup.Previous.Projects, backup.Applied.Projects));
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        {
            throw new InvalidOperationException(L.Text(
                "백업의 형식이나 계정이 맞지 않아 변경하지 않았어요. 백업 폴더를 확인해 주세요.",
                "The backup format or account does not match. Check the backup folder. No changes were made.",
                "备份格式或账号不匹配。请检查备份文件夹。未做任何更改。",
                "バックアップの形式またはアカウントが一致しません。バックアップフォルダーを確認してください。設定は変更されていません。"), ex);
        }
    }

    static void SaveBackup(string path, FilterBackup backup)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, backup, BackupFormat.Default.FilterBackup);
                if (file.Length > 16384) throw new InvalidDataException(L.Text(
                    "백업 파일이 너무 커서 변경을 취소했어요.",
                    "The backup file is too large. Changes were rolled back.",
                    "备份文件过大。已撤销更改。",
                    "バックアップファイルが大きすぎるため、変更を取り消しました。"));
                file.Flush(true);
            }
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}

internal sealed record FilterBackup(int Version, string Owner, FilterValues Original, FilterValues Previous, FilterValues Applied);

[JsonSerializable(typeof(FilterBackup))]
[JsonSourceGenerationOptions(RespectRequiredConstructorParameters = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
internal partial class BackupFormat : JsonSerializerContext { }

// A missing key is different from a key with the JSON value null.
internal sealed record FilterValues(string? Recents, string? Projects)
{
    static InvalidDataException Unknown() => new(L.Text(
        "지원하지 않는 설정 형식입니다. 설정을 변경하지 않았어요.",
        "This settings format is unsupported. No changes were made.",
        "不支持此设置格式。未做任何更改。",
        "この設定形式には対応していません。設定は変更されていません。"));

    internal static string DecodeOwner(string? raw)
    {
        if (raw != null)
        {
            try
            {
                using var json = JsonDocument.Parse(raw);
                if (json.RootElement.ValueKind == JsonValueKind.String && json.RootElement.GetString() is { Length: 64 } owner &&
                    owner.AsSpan().IndexOfAnyExcept("0123456789abcdef".AsSpan()) < 0) return owner;
            }
            catch (JsonException) { }
        }
        throw new InvalidOperationException(L.Text(
            "로그인한 계정을 찾지 못했어요. ChatGPT에 로그인한 뒤 다시 시도하세요.",
            "No signed-in account found. Sign in to ChatGPT and try again.",
            "找不到已登录的账号。请登录 ChatGPT 后重试。",
            "ログイン中のアカウントが見つかりません。ChatGPT にログインしてからもう一度お試しください。"));
    }

    internal (bool recents, bool projects) Decode()
    {
        if (Recents?.Length > 512 || Projects?.Length > 512) throw Unknown();
        try
        {
            using var r = JsonDocument.Parse(Recents ?? "null");
            if (r.RootElement.ValueKind is not (JsonValueKind.Null or JsonValueKind.String)) throw Unknown();
            var source = r.RootElement.GetString();
            if (source is not (null or "all" or "chatgpt" or "codex" or "none")) throw Unknown();
            using var p = JsonDocument.Parse(Projects ?? "null");
            if (p.RootElement.ValueKind == JsonValueKind.Null) return (source == "codex", false);
            if (p.RootElement.ValueKind != JsonValueKind.Object) throw Unknown();
            bool? chat = null, codex = null;
            foreach (var item in p.RootElement.EnumerateObject())
            {
                if (item.Value.ValueKind is not (JsonValueKind.False or JsonValueKind.True)) throw Unknown();
                if (item.NameEquals("chatgpt") && chat == null) chat = item.Value.GetBoolean();
                else if (item.NameEquals("codex") && codex == null) codex = item.Value.GetBoolean();
                else throw Unknown();
            }
            if (chat == null || codex == null) throw Unknown();
            return (source == "codex", !chat.Value && codex.Value);
        }
        catch (JsonException) { throw Unknown(); }
    }
}

// Windows ships SQLite. Open an existing database without CREATE in normal operation.
internal sealed class PreferenceDb : IDisposable
{
    const int Row = 100, Done = 101;
    const string Lib = "winsqlite3.dll";
    readonly IntPtr db;

    internal PreferenceDb(string path, bool write, bool createForTests = false)
    {
        int flags = (write ? 2 : 1) | (createForTests ? 4 : 0);
        int code = sqlite3_open_v2(path, out db, flags, IntPtr.Zero);
        if (code != 0)
        {
            if (db != IntPtr.Zero) sqlite3_close_v2(db);
            throw new InvalidOperationException(L.Text(
                "설정 파일을 열 수 없어요. 파일 위치와 접근 권한을 확인해 주세요.",
                "Cannot open the settings file. Check its location and access permissions.",
                "无法打开设置文件。请检查文件位置和访问权限。",
                "設定ファイルを開けません。ファイルの場所とアクセス権限を確認してください。"));
        }
        sqlite3_busy_timeout(db, 1000);
    }

    internal string? Read(string scope, string key) =>
        Scalar("SELECT value FROM settings WHERE scope=? AND key=?", scope, key);

    internal void Set(string scope, string key, string? value)
    {
        if (value is null) Execute("DELETE FROM settings WHERE scope=? AND key=?", scope, key);
        else Execute("INSERT INTO settings(scope,key,value) VALUES(?,?,?) ON CONFLICT(scope,key) DO UPDATE SET value=excluded.value",
            scope, key, value);
    }

    internal void Execute(string sql, params string[] values) => Scalar(sql, values);
    internal string? Scalar(string sql, params string[] values)
    {
        Check(sqlite3_prepare_v2(db, sql, -1, out var statement, IntPtr.Zero));
        try
        {
            for (int i = 0; i < values.Length; i++)
                Check(sqlite3_bind_text(statement, i + 1, values[i], -1, new IntPtr(-1)));
            var step = sqlite3_step(statement);
            if (step == Done) return null;
            if (step != Row) Check(step);
            if (sqlite3_column_type(statement, 0) != 3 || sqlite3_column_bytes(statement, 0) > 1024)
                throw new InvalidDataException(L.Text(
                    "지원하지 않는 설정 값입니다.",
                    "This setting has an unsupported value.",
                    "此设置的值不受支持。",
                    "この設定値には対応していません。"));
            string? text = Marshal.PtrToStringUTF8(sqlite3_column_text(statement, 0), sqlite3_column_bytes(statement, 0));
            if (text == null || sqlite3_step(statement) != Done) throw new InvalidDataException(L.Text(
                "설정 값을 확인할 수 없어요.",
                "Could not verify the setting value.",
                "无法确认设置值。",
                "設定値を確認できません。"));
            return text;
        }
        finally { sqlite3_finalize(statement); }
    }

    static void Check(int code)
    {
        if (code is 5 or 6) throw new InvalidOperationException(L.Text(
            "다른 앱이 설정 파일을 사용하고 있어요. 잠시 후 다시 시도하세요.",
            "Another app is using the settings file. Try again in a moment.",
            "其他应用正在使用设置文件。请稍后重试。",
            "別のアプリが設定ファイルを使用中です。しばらくしてからもう一度お試しください。"));
        if (code != 0) throw new InvalidOperationException(L.Text(
            "설정 파일의 형식과 권한을 확인해 주세요.",
            "Check the settings file format and permissions.",
            "请检查设置文件的格式和访问权限。",
            "設定ファイルの形式とアクセス権限を確認してください。") + $" (SQLite {code})");
    }
    public void Dispose() => sqlite3_close_v2(db);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr db, int flags, IntPtr vfs);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close_v2(IntPtr db);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_busy_timeout(IntPtr db, int ms);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int length, out IntPtr stmt, IntPtr tail);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_bind_text(IntPtr stmt, int i, [MarshalAs(UnmanagedType.LPUTF8Str)] string text, int length, IntPtr destructor);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_type(IntPtr stmt, int col);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_bytes(IntPtr stmt, int col);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr stmt);
}
