using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WorkspaceSplit;

// Operates exclusively on the synthetic window created here. No global mouse or key events.
internal static class WindowChecks
{
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds
    {
        public int Left, Top, Right, Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd, out Bounds bounds);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern nint SendMessageW(nint hwnd, int message, nint wParam, nint lParam);
    [DllImport("user32.dll")] static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLongW(nint hwnd, int index, int value);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint hwnd);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern nint GetThreadDesktop(uint threadId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetUserObjectInformationW(nint desktop, int index, StringBuilder name, uint bytes, out uint needed);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetUserObjectInformationW(nint desktop, int index, out int active, uint bytes, out uint needed);

    // A native maximize can activate the window even when WS_EX_NOACTIVATE was set.
    // Refuse to start on the input desktop. The launcher never switches desktops.
    static bool OnIsolatedDesktop()
    {
        nint desktop = GetThreadDesktop(GetCurrentThreadId());
        var name = new StringBuilder(256);
        const int nameIndex = 2, receivingInput = 6;
        return desktop != 0 &&
            GetUserObjectInformationW(desktop, nameIndex, name, 512, out _) &&
            name.ToString().StartsWith("WorkspaceSplitQA-", StringComparison.Ordinal) &&
            GetUserObjectInformationW(desktop, receivingInput, out int active, sizeof(int), out _) && active == 0;
    }

    static nint NoActivate(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == 0x0046) // WM_WINDOWPOSCHANGING, including maximize/restore
        {
            int flags = IntPtr.Size * 2 + sizeof(int) * 4;
            Marshal.WriteInt32(lParam, flags, Marshal.ReadInt32(lParam, flags) | 0x10);
        }
        return 0;
    }

    static FrameworkElement? Find(DependencyObject parent, string name)
    {
        if (parent is FrameworkElement element && element.Name == name) return element;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            if (Find(VisualTreeHelper.GetChild(parent, i), name) is { } found) return found;
        return null;
    }

    // IsVisible is unreliable on a cloaked desktop. Skip any collapsed branch explicitly.
    static IEnumerable<TextBlock> VisibleText(DependencyObject parent)
    {
        if (parent is UIElement item && item.Visibility != Visibility.Visible) yield break;
        if (parent is TextBlock text && !string.IsNullOrWhiteSpace(text.Text)) yield return text;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); ++i)
            foreach (var block in VisibleText(VisualTreeHelper.GetChild(parent, i)))
                yield return block;
    }

    static RenderTargetBitmap Image(FrameworkElement element, Brush background)
    {
        var rect = new Rect(element.RenderSize);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(rect.Width * 2), (int)Math.Ceiling(rect.Height * 2),
            192, 192, PixelFormats.Pbgra32);
        var drawing = new DrawingVisual();
        using (var dc = drawing.RenderOpen())
        {
            dc.DrawRectangle(background, null, rect);
            // Preserve the measured size even when the visual is not attached to a native window.
            var brush = new VisualBrush { AutoLayoutContent = false, Visual = element,
                ViewboxUnits = BrushMappingMode.Absolute, Viewbox = rect };
            dc.DrawRectangle(brush, null, rect);
        }
        bitmap.Render(drawing);
        return bitmap;
    }

    static byte[] Pixels(BitmapSource bitmap)
    {
        int stride = bitmap.PixelWidth * 4;
        var bytes = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(bytes, stride, 0);
        return bytes;
    }

    // Build the README images in memory. No Show, native window, popup, or desktop input.
    internal static int RenderPreviews(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        using var report = new StreamWriter(Path.Combine(outputDirectory, "previews.txt")) { AutoFlush = true };
        try
        {
            MainWindow window;
            FrameworkElement root;
            void EnsureOffscreen()
            {
                if (new WindowInteropHelper(window).Handle != 0 || PresentationSource.FromVisual(root) != null)
                    throw new InvalidOperationException("The preview must remain offscreen.");
            }
            void Layout(int width, int height)
            {
                EnsureOffscreen();
                window.ArrangePanels(width);
                var client = new Size(width - 15, height - 37);
                root.InvalidateMeasure();
                root.Measure(client);
                root.Arrange(new Rect(client));
                root.UpdateLayout();
                var brand = window.Brand;
                var clip = LayoutInformation.GetLayoutClip(brand)?.Bounds;
                if (window.Title != "Keep Codex for Code" || brand.Text != window.Title ||
                    brand.ActualWidth <= 0 || brand.ActualHeight <= 0 ||
                    (clip is Rect c && (c.Width + 1 < brand.ActualWidth || c.Height + 1 < brand.ActualHeight)) ||
                    brand.TranslatePoint(new Point(brand.ActualWidth, 0), root).X > client.Width + 1 ||
                    (Grid.GetRow(window.Preview) == 1) != (width < 798))
                    throw new InvalidDataException($"Unexpected layout at {width} x {height}, title={window.Title}, brand={brand.Text}, size={brand.RenderSize}, at={brand.TranslatePoint(new Point(), root)}, clip={clip}, preview row={Grid.GetRow(window.Preview)}");
            }
            byte[] Capture(string name)
            {
                Layout(904, 740);
                var bitmap = Image(root, window.Background);
                EnsureOffscreen();
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var output = File.Create(Path.Combine(outputDirectory, name + ".png"));
                encoder.Save(output);
                return Pixels(bitmap);
            }
            foreach (string code in new[] { "ko", "en", "zh-CN", "ja" })
            {
                window = new MainWindow(true);
                root = (FrameworkElement)window.Content;
                EnsureOffscreen();
                window.LocalePicker.SelectedValue = code;
                window.RecentToggle.IsChecked = window.ProjectsToggle.IsChecked = true;
                window.CodexView.IsChecked = true;
                foreach (int width in new[] { 398, 520, 629, 630, 797, 798, 1440 })
                    Layout(width, 450);
                var codex = Capture($"workspace-split-{code}");
                window.ChatView.IsChecked = true;
                var chat = Capture($"workspace-split-{code}-chatgpt");
                if (codex.Length != chat.Length || codex.SequenceEqual(chat))
                    throw new InvalidDataException("The previews must differ at the same size.");
                if (window.LocalePicker.SelectedValue as string != code ||
                    !VisibleText(root).Any(t => t.Text == (string)window.Resources["Heading"]))
                    throw new InvalidDataException("Preview language mismatch for " + code);
                report.WriteLine($"PASS {code} title, layout, Codex and ChatGPT previews without an app window");
            }
            return 0;
        }
        catch (Exception error) { report.WriteLine(error); return 1; }
    }

    internal static int Run(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        using var report = new StreamWriter(Path.Combine(outputDirectory, "window-checks.txt")) { AutoFlush = true };
        MainWindow? window = null;
        try
        {
            void Require(bool condition, string label)
            {
                if (!condition) throw new InvalidOperationException(label);
                report.WriteLine("PASS " + label);
            }
            Require(OnIsolatedDesktop(), "Verified non-input WorkspaceSplitQA- desktop before creating the window");
            window = new MainWindow(true) {
                ShowActivated = false, ShowInTaskbar = false, Topmost = false, WindowState = WindowState.Normal,
                WindowStartupLocation = WindowStartupLocation.Manual, Left = 48, Top = 48
            };
            double fullWidth = window.Width, fullHeight = window.Height;
            bool activationOutsideTest = false;
            window.Activated += (_, _) => activationOutsideTest |= !OnIsolatedDesktop();
            var hwnd = new WindowInteropHelper(window).EnsureHandle();
            HwndSource.FromHwnd(hwnd)!.AddHook(NoActivate);
            const int extendedStyle = -20, noActivate = 0x08000000;
            SetWindowLongW(hwnd, extendedStyle, GetWindowLongW(hwnd, extendedStyle) | noActivate);
            int cloak = 1;
            // DWM might not be compositing on the non-interactive desktop.
            int cloakResult = DwmSetWindowAttribute(hwnd, 13, ref cloak, sizeof(int));
            Require((GetWindowLongW(hwnd, extendedStyle) & noActivate) != 0 && OnIsolatedDesktop(),
                $"Isolated HWND with WS_EX_NOACTIVATE (DWM cloak result 0x{cloakResult:X8})");
            window.Show();
            void Layout()
            {
                window.UpdateLayout();
                window.Dispatcher.Invoke(new Action(window.UpdateLayout), DispatcherPriority.ApplicationIdle);
            }
            Layout();
            var content = (FrameworkElement)window.Content;
            FrameworkElement Get(string name) => Find(content, name) ?? throw new InvalidOperationException("Missing " + name);
            var preview = Get("Preview");
            var filters = Get("Filters");
            var scroll = (ScrollViewer)Get("MainScroll");
            var recents = (ToggleButton)Get("RecentToggle");
            var projects = (ToggleButton)Get("ProjectsToggle");
            var picker = (ComboBox)Get("LocalePicker");
            var status = (TextBlock)Get("Status");
            var apply = (Button)Get("ApplyButton");
            var restore = (Button)Get("RestoreButton");
            var refresh = (Button)Get("RefreshButton");
            Bounds Read() => GetWindowRect(hwnd, out var value) ? value : throw new InvalidOperationException("GetWindowRect");
            void Capture(string fileName)
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(Image(content, window.Background ?? Brushes.White)));
                using var output = File.Create(Path.Combine(outputDirectory, fileName));
                encoder.Save(output);
            }
            byte[] PreviewPixels()
            {
                var origin = preview.TranslatePoint(new Point(), content);
                var rect = new Int32Rect((int)Math.Ceiling(2 * origin.X), (int)Math.Ceiling(2 * origin.Y),
                    (int)Math.Floor(2 * preview.ActualWidth), (int)Math.Floor(2 * preview.ActualHeight));
                return Pixels(new CroppedBitmap(Image(content, Brushes.White), rect));
            }
            void CheckLayout(bool stacked)
            {
                var p = preview.TranslatePoint(new Point(), content);
                var f = filters.TranslatePoint(new Point(), content);
                Require(preview.ActualWidth > 0 && preview.ActualHeight > 0 && (stacked
                        ? p.Y >= f.Y + filters.ActualHeight - 1 : p.X >= f.X + filters.ActualWidth - 1),
                    $"{content.ActualWidth:0}x{content.ActualHeight:0} preview {(stacked ? "below" : "beside")} options");
                foreach (var item in new FrameworkElement[] { filters, preview, picker, recents, projects,
                    status, refresh, apply, restore })
                {
                    var origin = item.TranslatePoint(new Point(), content);
                    bool inside = origin.X >= -1 && origin.X + item.ActualWidth <= content.ActualWidth + 1;
                    if (LayoutInformation.GetLayoutClip(item)?.Bounds is Rect slot)
                        inside &= slot.Width + 1 >= item.ActualWidth && slot.Height + 1 >= item.ActualHeight;
                    if (item is Button || item == status || item == picker)
                        inside &= origin.Y >= -1 && origin.Y + item.ActualHeight <= content.ActualHeight + 1;
                    Require(inside && item.ActualWidth > 0 && item.ActualHeight > 0, item.Name + " within layout");
                }
                Rect Box(FrameworkElement item) => new(item.TranslatePoint(new Point(), content), item.RenderSize);
                foreach (var (a, b) in new[] { (refresh, apply), (refresh, restore), (apply, restore) })
                {
                    var overlap = Rect.Intersect(Box(a), Box(b));
                    Require(overlap.Width <= 1 || overlap.Height <= 1, $"{a.Name} and {b.Name} do not overlap");
                }
                foreach (var block in VisibleText(content))
                {
                    // Vertical overflow is expected inside the scrollable body.
                    var bounds = Box(block);
                    var clip = LayoutInformation.GetLayoutClip(block)?.Bounds;
                    if (bounds.Left < -1 || bounds.Right > content.ActualWidth + 1 ||
                        bounds.Width <= 0 || bounds.Height <= 0 ||
                        (clip is Rect c && (c.Width + 1 < bounds.Width || c.Height + 1 < bounds.Height)))
                        throw new InvalidOperationException($"Clipped label '{block.Text}' at {bounds}, clip {clip}");
                }
                report.WriteLine("PASS Visible labels fit the available width and layout slots");
            }
            void SelectPreview(string name)
            {
                var radio = (RadioButton)Get(name);
                radio.IsChecked = true;
                radio.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Layout();
            }
            void TestResize()
            {
                var original = Read();
                const uint keepZOrderNoActivate = 0x0014;
                foreach (var (name, dx, dy, expected) in new[] {
                    ("left",-1,0,10), ("right",1,0,11), ("top",0,-1,12), ("top-left",-1,-1,13),
                    ("top-right",1,-1,14), ("bottom",0,1,15), ("bottom-left",-1,1,16), ("bottom-right",1,1,17) })
                {
                    int x = original.Left + (dx < 0 ? 2 : dx > 0 ? original.Width - 3 : original.Width / 2);
                    int y = original.Top + (dy < 0 ? 2 : dy > 0 ? original.Height - 3 : original.Height / 2);
                    var hit = SendMessageW(hwnd, 0x0084, 0, (y << 16) | (x & 0xffff));
                    Require(hit == expected, $"{name} WM_NCHITTEST={hit}, expected {expected}");
                    int left = original.Left + Math.Min(0, dx) * 12, top = original.Top + Math.Min(0, dy) * 12;
                    int width = original.Width + Math.Abs(dx) * 12, height = original.Height + Math.Abs(dy) * 12;
                    SetWindowPos(hwnd, 0, left, top, width, height, keepZOrderNoActivate);
                    Layout();
                    var resized = Read();
                    Require(resized.Left == left && resized.Top == top && resized.Width == width && resized.Height == height,
                        name + " native resize");
                    SetWindowPos(hwnd, 0, original.Left, original.Top, original.Width, original.Height, keepZOrderNoActivate);
                    Layout();
                }
                Require(OnIsolatedDesktop(), "Still isolated before native maximize");
                window.WindowState = WindowState.Maximized;
                Layout();
                Require(IsZoomed(hwnd), "Native maximize");
                window.WindowState = WindowState.Normal;
                Layout();
                var restored = Read();
                Require(!IsZoomed(hwnd) && Math.Abs(restored.Width - original.Width) <= 2 &&
                    Math.Abs(restored.Height - original.Height) <= 2, "Restore previous size");
            }

            var headings = new HashSet<string>();
            var states = new HashSet<string>();
            var toggleLabels = new HashSet<string>();
            var backendErrors = new HashSet<string>();
            foreach (string locale in new[] { "ko", "en", "zh-CN", "ja" })
            {
                report.WriteLine($"--- {locale} ---");
                window.Width = fullWidth;
                window.Height = fullHeight;
                scroll.ScrollToTop();
                Layout();
                var priorSelection = (recents.IsChecked, projects.IsChecked);
                var menuButton = picker.Template.FindName("LanguageMenu", picker) as ToggleButton
                    ?? throw new InvalidOperationException("Missing language menu");
                menuButton.IsChecked = true;
                Layout();
                Require(picker.IsDropDownOpen && picker.Items.Count == 4 &&
                    picker.Items.Cast<ComboBoxItem>().All(i => i.ActualWidth > 0 && i.ActualHeight > 0),
                    "Language menu opens with four rendered choices");
                picker.SelectedValue = locale;
                menuButton.IsChecked = false;
                Layout();
                Require(!picker.IsDropDownOpen, "Language menu closes");
                Require((string?)picker.SelectedValue == locale, "Language picker selects " + locale);
                Require((recents.IsChecked, projects.IsChecked) == priorSelection, "Language change preserves selections");
                Require(window.Title == "Keep Codex for Code" && window.Brand.Text == window.Title,
                    "Product title consistent across languages");
                Require(headings.Add((string)window.Resources["Heading"]), "Localized sidebar heading");
                try { FilterValues.DecodeOwner(null); throw new InvalidDataException("Missing account accepted"); }
                catch (InvalidOperationException ex)
                {
                    Require(!string.IsNullOrWhiteSpace(ex.Message) && backendErrors.Add(ex.Message), "Localized account error");
                }
                string label = AutomationProperties.GetName(recents);
                Require(!string.IsNullOrWhiteSpace(label) && toggleLabels.Add(label), "Localized accessible toggle label");
                recents.IsChecked = projects.IsChecked = true;
                Layout();
                CheckLayout(false);
                Capture($"workspace-split-{locale}.png");
                var baseline = PreviewPixels();
                foreach (var toggle in new[] { recents, projects })
                {
                    toggle.IsChecked = false;
                    Layout();
                    Require(!baseline.SequenceEqual(PreviewPixels()), toggle.Name + " updates preview");
                    toggle.IsChecked = true;
                    Layout();
                }
                SelectPreview("ChatView");
                var chatBaseline = PreviewPixels();
                Capture($"workspace-split-{locale}-chatgpt.png");
                bool Drawn(string name) => Get(name).Visibility == Visibility.Visible &&
                    Get(name).RenderSize.Height > 0 && Get(name).RenderSize.Width > 0;
                Require(!baseline.SequenceEqual(chatBaseline) && Drawn("GptProject") && Drawn("GptThread") &&
                    Get("LocalThread1").Visibility == Visibility.Collapsed, "ChatGPT sample shows both its project and its conversation");
                foreach (var (recent, project) in new[] { (false, true), (false, false), (true, false), (true, true) })
                {
                    recents.IsChecked = recent;
                    projects.IsChecked = project;
                    Layout();
                    Require(chatBaseline.SequenceEqual(PreviewPixels()),
                        $"ChatGPT preview unchanged for recents={recent}, projects={project}");
                }
                SelectPreview("CodexView");
                Require(Get("GptProject").Visibility == Visibility.Collapsed &&
                    Get("GptThread").Visibility == Visibility.Collapsed && Drawn("LocalThread1"),
                    "Returning to Codex restores the filtered sample");

                Require(!string.IsNullOrWhiteSpace(status.Text) && states.Add(status.Text), "Localized status");
                TestResize();
                window.Width = Math.Max(520, window.MinWidth);
                window.Height = Math.Max(680, window.MinHeight);
                Layout();
                CheckLayout(true);
                Capture($"workspace-split-{locale}-compact.png");

                window.Width = window.MinWidth;
                window.Height = window.MinHeight;
                Layout();
                CheckLayout(true);
                SelectPreview("ChatView");
                var before = restore.Content;
                restore.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Layout();
                Require(!Equals(restore.Content, before) && !apply.IsEnabled, "Restore requires confirmation");
                CheckLayout(true);
                Capture($"workspace-split-{locale}-minimum.png");
                scroll.ScrollToBottom();
                Layout();
                Require(scroll.ScrollableHeight > 0 && Math.Abs(scroll.VerticalOffset - scroll.ScrollableHeight) <= 1,
                    $"Minimum size scroll reaches bottom ({scroll.VerticalOffset:0} DIP)");
                SelectPreview("CodexView");
            }
            Require(!activationOutsideTest && OnIsolatedDesktop(), "No activation on the input desktop");
            return 0;
        }
        catch (Exception ex)
        {
            report.WriteLine("FAIL " + ex);
            return 1;
        }
        finally { window?.Close(); }
    }
}
