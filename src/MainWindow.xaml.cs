using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace AlphaCodeGlassInstaller;

public partial class MainWindow : Window
{
    private int _step;
    private string? _packagePath;
    private string _installPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AlphaCode");
    private bool _makeShortcut = true;
    private bool _addPath;
    private readonly string[] _titles = ["Welcome", "Choose package", "Install location", "Review", "Install", "Complete"];

    public MainWindow()
    {
        InitializeComponent();
        ApplyWindowsGlass();
        Render();
    }

    private void ApplyWindowsGlass()
    {
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
            int backdrop = 3; // DWMSBT_TRANSIENTWINDOW: native Windows 11 blurred backdrop
            DwmSetWindowAttribute(hwnd, 38, ref backdrop, sizeof(int));
            int dark = 1;
            DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        }
        catch { /* Older Windows versions keep the designed translucent fallback. */ }
    }

    private void Render()
    {
        StepList.ItemsSource = _titles.Select((t, i) => new StepItem
        {
            Number = i < 5 ? (i + 1).ToString("00") : "✓",
            Title = t,
            Background = i == _step ? new SolidColorBrush(Color.FromArgb(52, 110, 205, 239)) : Brushes.Transparent,
            Foreground = i == _step ? new SolidColorBrush(Color.FromRgb(157, 231, 255)) : new SolidColorBrush(Color.FromRgb(174, 190, 207))
        }).ToList();

        PageHost.Children.Clear();
        BackButton.Visibility = _step is 0 or 4 or 5 ? Visibility.Collapsed : Visibility.Visible;
        NextButton.Visibility = _step == 4 ? Visibility.Collapsed : Visibility.Visible;
        NextButton.Content = _step switch { 3 => "Install AlphaCode", 5 => "Finish", _ => "Continue" };
        FooterStatus.Text = _step switch
        {
            0 => "A guided setup, one step at a time.",
            1 => "Choose a trusted AlphaCode package.",
            2 => "Select where AlphaCode should live.",
            3 => "Review your installation settings.",
            4 => "Installing files locally…",
            _ => "Setup completed."
        };

        switch (_step)
        {
            case 0:
                Header("Welcome to AlphaCode Setup", "A polished, guided way to install AlphaCode on your Windows PC.");
                InfoCard("Before you begin", "You will need a trusted AlphaCode Windows ZIP package. This setup does not bundle AlphaCode or fetch binaries from an unverified website.");
                InfoCard("Designed for Windows", "The installer uses the native Windows 11 desktop backdrop when available and remains usable on earlier supported Windows versions.");
                break;
            case 1:
                Header("Choose your package", "Select the AlphaCode ZIP archive you already downloaded from a source you trust.");
                var browse = MakeButton("Browse for ZIP package…", Browse_Click);
                PageHost.Children.Add(browse);
                PageHost.Children.Add(MakeText(_packagePath ?? "No package selected yet.", "#AFC2D4", 12));
                InfoCard("Package verification", "Before copying, the installer checks that the archive contains alphacode.exe. Only ZIP archives are accepted in this version.");
                break;
            case 2:
                Header("Choose install location", "AlphaCode will be installed into a folder you can access without administrator rights.");
                PageHost.Children.Add(MakeText("Destination folder", "#C6D5E4", 12));
                var pathBox = new TextBox { Text = _installPath, Margin = new Thickness(0, 9, 0, 10), Padding = new Thickness(12), FontSize = 13, Background = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromArgb(70, 180, 220, 245)) };
                pathBox.TextChanged += (_, _) => _installPath = pathBox.Text.Trim();
                PageHost.Children.Add(pathBox);
                PageHost.Children.Add(MakeButton("Choose folder…", ChooseFolder_Click, true));
                PageHost.Children.Add(MakeCheck("Create a desktop shortcut", _makeShortcut, v => _makeShortcut = v));
                PageHost.Children.Add(MakeCheck("Add AlphaCode to my user PATH", _addPath, v => _addPath = v));
                InfoCard("No system-wide changes", "The installer writes to your selected folder and, if enabled, updates only your Windows user PATH.");
                break;
            case 3:
                Header("Ready to install", "Please confirm the details before files are copied.");
                InfoCard("Package", _packagePath ?? "Not selected");
                InfoCard("Install folder", _installPath);
                InfoCard("Options", $"Desktop shortcut: {(_makeShortcut ? "Yes" : "No")}\nAdd to user PATH: {(_addPath ? "Yes" : "No")}");
                InfoCard("Safety", "The package is not modified. Existing files in the destination may be replaced if they have the same names.");
                break;
            case 4:
                Header("Installing AlphaCode", "Extracting and validating the selected package.");
                var bar = new ProgressBar { IsIndeterminate = true, Height = 8, Margin = new Thickness(0, 22, 0, 18) };
                PageHost.Children.Add(bar);
                PageHost.Children.Add(MakeText("Please keep this window open until setup finishes.", "#B8C9D8", 12));
                break;
            case 5:
                Header("You're all set", "AlphaCode installation has completed.");
                InfoCard("Installed to", _installPath);
                PageHost.Children.Add(MakeButton("Open install folder", () => Process.Start("explorer.exe", _installPath)));
                PageHost.Children.Add(MakeButton("Launch AlphaCode", Launch_Click, true));
                break;
        }

        NextButton.IsEnabled = _step switch
        {
            1 => !string.IsNullOrWhiteSpace(_packagePath) && File.Exists(_packagePath),
            2 => !string.IsNullOrWhiteSpace(_installPath),
            _ => true
        };
    }

    private void Header(string title, string subtitle)
    {
        PageHost.Children.Add(new TextBlock { Text = title, FontSize = 28, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap });
        PageHost.Children.Add(new TextBlock { Text = subtitle, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(166, 188, 208)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 24), LineHeight = 21 });
    }

    private void InfoCard(string title, string body)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(133, 216, 245)) });
        panel.Children.Add(new TextBlock { Text = body, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(215, 226, 238)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 0), LineHeight = 19 });
        PageHost.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(45, 205, 231, 255)), BorderBrush = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(17), Margin = new Thickness(0, 0, 0, 12), Child = panel });
    }

    private TextBlock MakeText(string text, string color, double size) => new() { Text = text, Foreground = (Brush)new BrushConverter().ConvertFromString(color)!, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 12) };

    private Button MakeButton(string text, Action action, bool secondary = false)
    {
        var button = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 10), MinWidth = 180 };
        if (secondary) { button.Background = new SolidColorBrush(Color.FromRgb(39, 59, 78)); button.Foreground = Brushes.White; }
        button.Click += (_, _) => action();
        return button;
    }

    private UIElement MakeCheck(string label, bool initial, Action<bool> changed)
    {
        var check = new CheckBox { Content = label, IsChecked = initial, Foreground = new SolidColorBrush(Color.FromRgb(219, 232, 243)), Margin = new Thickness(0, 10, 0, 0), FontSize = 12 };
        check.Checked += (_, _) => changed(true);
        check.Unchecked += (_, _) => changed(false);
        return check;
    }

    private void Browse_Click()
    {
        var dialog = new OpenFileDialog { Filter = "ZIP packages (*.zip)|*.zip", Title = "Select AlphaCode ZIP package" };
        if (dialog.ShowDialog() == true) { _packagePath = dialog.FileName; Render(); }
    }

    private void ChooseFolder_Click()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = _installPath, Description = "Choose the AlphaCode installation folder" };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) { _installPath = dialog.SelectedPath; Render(); }
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 3)
        {
            _step = 4; Render();
            try { await Task.Run(InstallPackage); _step = 5; Render(); }
            catch (Exception ex) { _step = 3; Render(); MessageBox.Show(this, ex.Message, "Installation could not continue", MessageBoxButton.OK, MessageBoxImage.Error); }
            return;
        }
        if (_step == 5) { Close(); return; }
        _step = Math.Min(5, _step + 1); Render();
    }

    private void Back_Click(object sender, RoutedEventArgs e) { _step = Math.Max(0, _step - 1); Render(); }

    private void InstallPackage()
    {
        if (string.IsNullOrWhiteSpace(_packagePath) || !File.Exists(_packagePath)) throw new FileNotFoundException("Select a valid ZIP package first.");
        if (string.IsNullOrWhiteSpace(_installPath)) throw new InvalidOperationException("Choose a destination folder.");
        var staging = Path.Combine(Path.GetTempPath(), "AlphaCodeSetup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            ZipFile.ExtractToDirectory(_packagePath, staging, true);
            var exe = Directory.GetFiles(staging, "alphacode.exe", SearchOption.AllDirectories).FirstOrDefault();
            if (exe is null) throw new InvalidDataException("This ZIP does not contain alphacode.exe. No files were installed.");
            var sourceRoot = Path.GetDirectoryName(exe)!;
            Directory.CreateDirectory(_installPath);
            CopyDirectory(sourceRoot, _installPath);
            var installedExe = Path.Combine(_installPath, "alphacode.exe");
            if (!File.Exists(installedExe)) throw new IOException("The installer could not verify alphacode.exe in the destination folder.");
            if (_addPath) AddUserPath(_installPath);
            if (_makeShortcut) CreateShortcut(installedExe);
        }
        finally { try { Directory.Delete(staging, true); } catch { } }
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (var dir in Directory.GetDirectories(source))
            CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
    }

    private static void AddUserPath(string folder)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Environment", true) ?? Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Environment");
        var current = (key.GetValue("Path") as string) ?? "";
        var entries = current.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!entries.Any(x => string.Equals(x, folder, StringComparison.OrdinalIgnoreCase)))
            key.SetValue("Path", string.Join(';', entries.Append(folder)), RegistryValueKind.ExpandString);
    }

    private static void CreateShortcut(string target)
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var shortcut = Path.Combine(desktop, "AlphaCode.lnk");
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows shortcut service is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic link = shell.CreateShortcut(shortcut);
        link.TargetPath = target;
        link.WorkingDirectory = Path.GetDirectoryName(target);
        link.Description = "Launch AlphaCode";
        link.Save();
        Marshal.FinalReleaseComObject(link);
        Marshal.FinalReleaseComObject(shell);
    }

    private void Launch_Click()
    {
        var exe = Path.Combine(_installPath, "alphacode.exe");
        if (File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = _installPath, UseShellExecute = true });
    }

    private sealed class StepItem
    {
        public string Number { get; set; } = "";
        public string Title { get; set; } = "";
        public Brush Background { get; set; } = Brushes.Transparent;
        public Brush Foreground { get; set; } = Brushes.White;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
