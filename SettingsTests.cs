using System;
using System.IO;

namespace WorkspaceSplit;

// Always uses a fresh database, simulated accounts and a fake app-running signal.
internal static class SettingsTests
{
    internal static void Run()
    {
        static void Assert(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException("Settings test failed: " + reason);
        }
        static void Expect<T>(Action call, string reason) where T : Exception
        {
            try { call(); }
            catch (T) { return; }
            throw new InvalidOperationException("Expected rejection: " + reason);
        }

        var folder = Directory.CreateTempSubdirectory("CodexChatGPTWorkspaceSplit-");
        try
        {
            string file = Path.Combine(folder.FullName, "테스트 설정.sqlite");
            string backup = Path.Combine(folder.FullName, "backups");
            string owner = new string('a', 64), other = new string('b', 64);
            string scope = "electron-owner-atoms:" + owner, scope2 = "electron-owner-atoms:" + other;
            string history = Path.Combine(backup, owner + ".json");
            bool running = false;
            SidebarSettings Open() => new(file, backup, () => running);
            void Change(Action<PreferenceDb> action) { using var db = new PreferenceDb(file, true); action(db); }
            string? Read(string key) { using var db = new PreferenceDb(file, false); return db.Read(scope, key); }
            void SelectOwner(string id) => Change(db => db.Set("global", SidebarSettings.OwnerKey, "\"" + id + "\""));
            const string recents = SidebarSettings.RecentKey;
            const string projects = SidebarSettings.ProjectKey;
            const string localOnly = """{"chatgpt":false,"codex":true}""";
            const string both = """{"chatgpt":true,"codex":true}""";
            const string chat = "sidebar-recent-chat-source:chatgpt";
            const string pins = "sidebar-collapsed-sections-v1";

            Assert(SidebarSettings.IsDesktopPath(@"X:\Example\app\ChatGPT.exe"), "ChatGPT app");
            Assert(SidebarSettings.IsDesktopPath(@"X:\Example\app\Codex.exe"), "Codex app");
            Assert(!SidebarSettings.IsDesktopPath(@"X:\Example\app\resources\codex.exe"), "CLI excluded");
            Expect<InvalidOperationException>(() => Open().Apply(true, true), "missing database");
            Assert(!File.Exists(file), "never create an app database");
            using (var db = new PreferenceDb(file, true, true))
            {
                db.Execute("CREATE TABLE settings(scope TEXT NOT NULL,key TEXT NOT NULL,value TEXT NOT NULL,PRIMARY KEY(scope,key)) WITHOUT ROWID");
                db.Set(scope, chat, "\"all\"");
                db.Set(scope, pins, """{"pinned":true}""");
                db.Set(scope2, recents, "\"none\"");
            }
            Expect<InvalidOperationException>(() => Open().Inspect(), "signed out");
            SelectOwner("invalid");
            Expect<InvalidOperationException>(() => Open().Apply(true, true), "invalid owner");
            SelectOwner(new string('c', 64));
            Expect<InvalidOperationException>(() => Open().Apply(true, true), "uninitialized account");
            SelectOwner(owner);

            var settings = Open();
            Assert(settings.Inspect() == new Snapshot(false, false, false), "initial defaults");
            Assert(settings.Apply(false, false) == new Snapshot(false, false, false), "no-op");
            Assert(!File.Exists(history) && Read(recents) == null && Read(projects) == null, "no-op leaves missing keys absent");
            running = true;
            settings.Inspect();
            Expect<InvalidOperationException>(() => settings.Apply(true, true), "app running");
            running = false;
            Assert(settings.Apply(true, false) == new Snapshot(true, false, true), "recent only");
            Assert(Read(recents) == "\"codex\"" && Read(projects) == null, "precise recent write");
            Assert(Open().Inspect().CanRestore, "restore after relaunch");
            Assert(settings.Apply(true, true) == new Snapshot(true, true, true), "both on");
            Assert(Read(projects) == localOnly, "precise project write");
            Assert(settings.Apply(false, true) == new Snapshot(false, true, true), "project only");
            Assert(Read(recents) == "\"all\"", "explicitly re-enable both sources");
            Assert(!File.ReadAllText(history).Contains("pinned"), "backup excludes unrelated data");
            running = true;
            Expect<InvalidOperationException>(() => settings.Restore(), "running restore blocked");
            running = false;
            var restored = Open().Restore();
            Assert(restored == new Snapshot(false, false, false) && !File.Exists(history), "consume backup");
            Assert(Read(recents) == null && Read(projects) == null, "restore missing keys");

            Change(db => { db.Set(scope, recents, "\"codex\""); db.Set(scope, projects, localOnly); });
            settings = Open();
            Assert(settings.Inspect() == new Snapshot(true, true, false), "existing filters");
            settings.Apply(false, false);
            Assert(Read(recents) == "\"all\"" && Read(projects) == both, "explicitly turn off preexisting filters");
            Assert(settings.Restore() == new Snapshot(true, true, false), "restore original filters");
            Change(db => { db.Set(scope, recents, "\"chatgpt\""); db.Set(scope, projects, "null"); });
            settings = Open();
            settings.Apply(false, true);
            Assert(Read(recents) == "\"chatgpt\"", "untouched custom source");
            SelectOwner(other);
            Expect<InvalidOperationException>(() => settings.Restore(), "different account");
            Assert(!Open().Inspect().CanRestore, "account-specific backups");
            SelectOwner(owner);
            Change(db => db.Set(scope, recents, "\"none\""));
            Expect<InvalidOperationException>(() => settings.Apply(true, true), "stale view");
            Open().Restore();
            Assert(Read(recents) == "\"none\"" && Read(projects) == "null", "unrelated edit retained and JSON null restored");

            var repeat = Open();
            repeat.Apply(true, true);
            repeat.Apply(false, true);
            Change(db => db.Set(scope, recents, "\"codex\""));
            Assert(Open().Restore() == new Snapshot(true, false, false), "manual change to a previously applied state retained");
            Assert(Read(recents) == "\"codex\"" && Read(projects) == "null", "only still-managed key restored");

            Change(db => db.Set(scope, recents, "\"none\""));
            Change(db => db.Execute("CREATE TRIGGER unexpected AFTER UPDATE ON settings BEGIN SELECT 1; END"));
            Expect<InvalidDataException>(() => Open().Apply(true, true), "unsupported settings trigger");
            Change(db => db.Execute("DROP TRIGGER unexpected"));
            Change(db => db.Set(scope, projects, """{"unknown":true}"""));
            Expect<InvalidDataException>(() => Open().Apply(true, true), "unknown format");
            Change(db => db.Set(scope, projects, null));
            int probes = 0;
            var racing = new SidebarSettings(file, backup, () => ++probes > 1);
            Expect<InvalidOperationException>(() => racing.Apply(true, true), "app launched during write");
            Assert(Read(recents) == "\"none\"" && Read(projects) == null, "transaction rollback");
            Assert(!Open().Inspect().CanRestore, "rolled back write ignored");
            File.WriteAllText(history, "{invalid");
            Expect<InvalidOperationException>(() => Open().Apply(true, true), "damaged backup");
            File.WriteAllText(history, "{\"Version\":1,\"Owner\":\"" + owner + "\",\"Original\":{},\"Previous\":{},\"Applied\":{}}");
            Expect<InvalidOperationException>(() => Open().Apply(true, true), "incomplete backup");
            File.Delete(history);
            var blockedPath = Path.Combine(folder.FullName, "not-a-folder");
            File.WriteAllText(blockedPath, "occupied");
            var blocked = new SidebarSettings(file, blockedPath, () => false);
            Expect<IOException>(() => blocked.Apply(true, true), "unwritable backup");
            Assert(Read(recents) == "\"none\"" && Read(projects) == null, "failed backup rolls back both writes");

            // Simulate a 1.0 backup in a separate directory and a first run of the renamed app.
            string legacy = Path.Combine(folder.FullName, "legacy");
            string previous = Path.Combine(legacy, owner + ".json");
            SidebarSettings Upgrade() => new(file, backup, () => false, legacy);
            new SidebarSettings(file, legacy, () => false).Apply(true, true);
            string originalFile = File.ReadAllText(previous);
            Assert(Upgrade().Inspect() == new Snapshot(true, true, true), "old backup recognized");
            Assert(!File.Exists(history), "inspection does not migrate backups");
            SelectOwner(other);
            Assert(!Upgrade().Inspect().CanRestore, "old backup is account-specific");
            SelectOwner(owner);
            Assert(Upgrade().Restore() == new Snapshot(false, false, false), "restore from old backup");
            Assert(Read(recents) == "\"none\"" && Read(projects) == null, "original 1.0 values restored");
            Assert(File.ReadAllText(previous) == originalFile, "original 1.0 backup preserved");
            Change(db => db.Set(scope, recents, "\"codex\""));
            Assert(!Upgrade().Inspect().CanRestore, "an old restore cannot be repeated after a manual change");
            Assert(Upgrade().Apply(true, true).CanRestore, "save after upgrade");
            Assert(Upgrade().Restore() == new Snapshot(true, false, false), "current backup takes priority");
            Assert(Read(recents) == "\"codex\"" && Read(projects) == null, "manual changes retained");
            Assert(File.ReadAllText(previous) == originalFile, "new saves leave the original backup untouched");
            File.WriteAllText(previous, "{invalid");
            Assert(!Upgrade().Inspect().CanRestore, "a superseded legacy backup is ignored");
            var fresh = new SidebarSettings(file, Path.Combine(folder.FullName, "fresh"), () => false, legacy);
            Expect<InvalidOperationException>(() => fresh.Apply(false, true), "corrupt fallback rejected");
            Assert(Read(recents) == "\"codex\"" && Read(projects) == null, "invalid fallback leaves settings intact");

            Assert(Read(chat) == "\"all\"" && Read(pins) == """{"pinned":true}""", "ChatGPT and pins untouched");
            using var check = new PreferenceDb(file, false);
            Assert(check.Read(scope2, recents) == "\"none\"", "other account untouched");
            Assert(check.Scalar("PRAGMA quick_check") == "ok", "SQLite integrity");
        }
        finally { folder.Delete(true); }
    }
}
