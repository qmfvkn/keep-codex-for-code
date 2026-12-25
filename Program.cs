using System.IO;
using System.Windows;

namespace WorkspaceSplit;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--inspect"])
        {
            // Exit code only. Bits 0 and 1 identify the two active filters.
            try
            {
                var state = new SidebarSettings().Inspect();
                return (state.Recents ? 1 : 0) | (state.Projects ? 2 : 0);
            }
            catch { return 4; }
        }
        if (args is ["--self-test", var report])
        {
            try
            {
                L.TestPreferences();
                SettingsTests.Run();
                File.WriteAllText(report, "PASS language preferences and synthetic settings tests");
                return 0;
            }
            catch (Exception e) { File.WriteAllText(report, e.ToString()); return 1; }
        }
        var app = new Application();
        if (args is ["--render-previews", var output])
            return WindowChecks.RenderPreviews(output);
        if (args is ["--window-checks", var folder])
            return WindowChecks.Run(folder);
        if (args.Length != 0) return 2;
        return app.Run(new MainWindow(false));
    }
}
