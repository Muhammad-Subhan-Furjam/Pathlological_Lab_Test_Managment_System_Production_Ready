using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace PashaLabInstaller
{
    public partial class MainWindow : Window
    {
        private string _installedExePath = string.Empty;
        private string _installedDir = string.Empty;
        private string _editionKey = "PashaLabPro";
        private string _labTitle = "Pasha Lab";
        private string _editionDisplayName = "Pasha Lab Pro";
        private string _exeName = "PashaLabPro.exe";

        public MainWindow()
        {
            InitializeComponent();
            DetectEditionFromPayload();
        }

        private void DetectEditionFromPayload()
        {
            string brand = "pasha";
            string profile = "full";
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using var stream = assembly.GetManifestResourceStream("payload.zip");
                if (stream != null)
                {
                    using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                    var brandEntry = archive.GetEntry("brand.txt");
                    if (brandEntry != null)
                    {
                        using var r = new StreamReader(brandEntry.Open());
                        brand = r.ReadToEnd().Trim().ToLowerInvariant();
                    }
                    var profileEntry = archive.GetEntry("profile.txt");
                    if (profileEntry != null)
                    {
                        using var r = new StreamReader(profileEntry.Open());
                        profile = r.ReadToEnd().Trim().ToLowerInvariant();
                    }
                    foreach (var entry in archive.Entries)
                    {
                        if (entry.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        {
                            _exeName = entry.Name;
                            break;
                        }
                    }
                }
            }
            catch { }

            bool isFaseeh = brand == "faseeh";
            bool isHealth = profile == "health";

            _labTitle = isFaseeh ? "Faseeh Lab" : "Pasha Lab";
            string profileLabel = isHealth ? "Health" : "Pro";
            _editionKey = $"{(isFaseeh ? "FaseehLab" : "PashaLab")}{profileLabel}";
            _editionDisplayName = $"{_labTitle} {profileLabel}";
            if (!File.Exists(_exeName))
            {
                // Keep detected _exeName from payload.zip; fallback matches _editionKey
                if (string.IsNullOrWhiteSpace(_exeName))
                    _exeName = $"{_editionKey}.exe";
            }

            Title = $"{_editionDisplayName} - Setup Wizard";
            TxtHeaderTitle.Text = _editionDisplayName;
            TxtSetupTitle.Text = $"{_editionDisplayName} Installation";
            TxtSetupSubtitle.Text = $"Click 'Install' to set up {_editionDisplayName} and the clinical database on this computer.";
            TxtInstallPath.Text = $@"C:\{_editionKey}";
            BtnInstall.Content = $"🚀 Install {_editionDisplayName} Now";
            TxtCompleteSubtitle.Text = $"{_editionDisplayName} has been successfully installed on your computer.";
            TxtInstalledComponents.Text =
                $"• {_exeName} (Diagnostic & LIMS Management System)\n" +
                $"• patholab.db ({(isHealth ? "29 Health Tests" : "Complete Clinical Tests")} Database)\n" +
                $"• Reports & Receipts Engine (With & Without Letterhead)\n" +
                $"• QR Code Verification & Clinical Reference Charts";
            ChkLaunchNow.Content = $"Launch {_editionDisplayName} now";
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = $"Select {_labTitle} Installation Folder",
                InitialDirectory = @"C:\"
            };

            if (dialog.ShowDialog() == true)
            {
                TxtInstallPath.Text = Path.Combine(dialog.FolderName, _editionKey);
            }
        }

        private async void BtnInstall_Click(object sender, RoutedEventArgs e)
        {
            string destDir = TxtInstallPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(destDir))
            {
                MessageBox.Show("Please specify a valid installation folder.", "Invalid Folder", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BtnInstall.IsEnabled = false;
            BtnCancel.IsEnabled = false;
            ProgInstall.Visibility = Visibility.Visible;
            TxtStatus.Text = "Preparing installation and checking folder permissions...";

            bool desktopShortcut = ChkDesktopShortcut.IsChecked == true;
            bool startMenuShortcut = ChkStartMenuShortcut.IsChecked == true;

            try
            {
                await Task.Run(() =>
                {
                    // 1. Create target directory and ensure full permissions
                    Directory.CreateDirectory(destDir);
                    SetFolderPermissions(destDir);

                    // 2. Extract payload
                    Dispatcher.Invoke(() => TxtStatus.Text = "Deploying single database and application binaries...");

                    var assembly = Assembly.GetExecutingAssembly();
                    using var stream = assembly.GetManifestResourceStream("payload.zip");
                    if (stream == null)
                    {
                        throw new InvalidOperationException("Installation payload resource not found inside installer.");
                    }

                    using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                    foreach (var entry in archive.Entries)
                    {
                        string outPath = Path.Combine(destDir, entry.FullName);

                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            // Subdirectory
                            Directory.CreateDirectory(outPath);
                            continue;
                        }

                        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);

                        // If patholab.db already exists at destination, preserve it!
                        if (entry.Name.Equals("patholab.db", StringComparison.OrdinalIgnoreCase) && File.Exists(outPath))
                        {
                            // Keep existing database intact so patient records are never overwritten
                            continue;
                        }

                        entry.ExtractToFile(outPath, overwrite: true);
                    }

                    // 3. Shortcuts
                    string exePath = Path.Combine(destDir, _exeName);
                    if (!File.Exists(exePath))
                    {
                        exePath = Directory.GetFiles(destDir, "*.exe").FirstOrDefault()
                            ?? Path.Combine(destDir, "PashaLabsPro.exe");
                    }

                    if (desktopShortcut)
                    {
                        Dispatcher.Invoke(() => TxtStatus.Text = "Creating Desktop shortcut...");
                        string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                        string lnkPath = Path.Combine(desktopPath, $"{_editionDisplayName}.lnk");
                        CreateShortcut(lnkPath, exePath, destDir, $"{_editionDisplayName} - Clinical Laboratory Management System");
                    }

                    if (startMenuShortcut)
                    {
                        Dispatcher.Invoke(() => TxtStatus.Text = "Creating Start Menu shortcut...");
                        string startMenuPrograms = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                        string labStartDir = Path.Combine(startMenuPrograms, _labTitle);
                        Directory.CreateDirectory(labStartDir);
                        string lnkPath = Path.Combine(labStartDir, $"{_editionDisplayName}.lnk");
                        CreateShortcut(lnkPath, exePath, destDir, $"{_editionDisplayName} - Clinical Laboratory Management System");
                    }
                });

                _installedDir = destDir;
                _installedExePath = Path.Combine(destDir, _exeName);
                if (!File.Exists(_installedExePath))
                {
                    _installedExePath = Directory.GetFiles(destDir, "*.exe").FirstOrDefault()
                        ?? Path.Combine(destDir, "PashaLabsPro.exe");
                }

                PnlSetup.Visibility = Visibility.Collapsed;
                PnlComplete.Visibility = Visibility.Visible;
                TxtCompletedPath.Text = destDir;
            }
            catch (Exception ex)
            {
                ProgInstall.Visibility = Visibility.Hidden;
                BtnInstall.IsEnabled = true;
                BtnCancel.IsEnabled = true;
                TxtStatus.Text = "Installation failed.";
                MessageBox.Show($"Installation error:\n{ex.Message}", "Setup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void SetFolderPermissions(string folderPath)
        {
            try
            {
                var dirInfo = new DirectoryInfo(folderPath);
                var security = dirInfo.GetAccessControl();
                var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
                security.AddAccessRule(new FileSystemAccessRule(
                    users,
                    FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None,
                    AccessControlType.Allow));
                dirInfo.SetAccessControl(security);
            }
            catch { }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description)
        {
            try
            {
                Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType != null)
                {
                    dynamic shell = Activator.CreateInstance(shellType)!;
                    dynamic shortcut = shell.CreateShortcut(shortcutPath);
                    shortcut.TargetPath = targetPath;
                    shortcut.WorkingDirectory = workingDir;
                    shortcut.Description = description;
                    shortcut.IconLocation = $"{targetPath},0";
                    shortcut.Save();
                }
            }
            catch { }
        }

        private void BtnFinish_Click(object sender, RoutedEventArgs e)
        {
            if (ChkLaunchNow.IsChecked == true && File.Exists(_installedExePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(_installedExePath)
                    {
                        WorkingDirectory = _installedDir,
                        UseShellExecute = true
                    });
                }
                catch { }
            }

            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
