using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

internal static class Program
{
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct Startup
    {
        internal int cb;
        internal string reserved, desktop, title;
        internal int x,y,w,h,cx,cy,fill,flags;
        internal short show, len;
        internal IntPtr buffer, input, output, error;
    }
    [StructLayout(LayoutKind.Sequential)] struct Info { internal nint process, thread; internal int pid, tid; }
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)] static extern nint CreateDesktopW(string name, nint dev,nint mode,int flags,uint access,nint sa);
    [DllImport("user32",SetLastError=true)] static extern bool CloseDesktop(nint desktop);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcessW(string path, StringBuilder cmd,nint a,nint b,bool handles,uint flags,nint env,string dir,ref Startup startup,out Info info);
    [DllImport("kernel32")] static extern bool CloseHandle(nint handle);
    [DllImport("kernel32")] static extern uint WaitForSingleObject(nint handle,uint ms);
    [DllImport("kernel32")] static extern bool GetExitCodeProcess(nint handle,out uint code);
    static int Main(string[] args)
    {
        string root = Environment.CurrentDirectory;
        string path = Path.Combine(root, "dist", args.Contains("portable") ? "portable" : "standalone", "KeepCodexForCode.exe");
        string qa = Path.Combine(root, "test-results");
        string name = "WorkspaceSplitQA-" + Guid.NewGuid().ToString("N");
        var desk = CreateDesktopW(name, 0, 0, 0, 0x1ff, 0);
        if (desk == 0) throw new Win32Exception();
        try
        {
            var start = new Startup { cb = Marshal.SizeOf<Startup>(), desktop = name, flags = 1, show = 4 };
            var initial = GetForegroundWindow();
            if(!CreateProcessW(path, new StringBuilder($"\"{path}\" --window-checks \"{qa}\""),0,0,false,0,0,root,ref start,out var pi)) throw new Win32Exception();
            CloseHandle(pi.thread);
            try
            {
                Console.WriteLine("Created isolated test desktop. No input desktop switch.");
                if (WaitForSingleObject(pi.process, 90000) != 0 || !GetExitCodeProcess(pi.process, out var code)) return 3;
                Console.WriteLine("Foreground unchanged: " + (initial == GetForegroundWindow()));
                Console.WriteLine("Test exit code: " + code);
                return (int)code;
            }
            finally { CloseHandle(pi.process); }
        } finally { CloseDesktop(desk); }
    }
}
