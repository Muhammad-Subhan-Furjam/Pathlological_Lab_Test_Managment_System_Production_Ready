using System;
using System.IO;
using System.Windows;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Views;

namespace PathoLabProCSharp
{
    public partial class App : Application
    {
        private static void Log(string msg)
        {
            try
            {
                string logFile = @"C:\Users\Hurmet Fatima\startup.log";
                File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {msg}{Environment.NewLine}");
            }
            catch { }
        }

        static App()
        {
            Log("App static constructor called.");
        }

        public App()
        {
            Log("App instance constructor called.");
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Log("App OnStartup started.");

            // 0. Runtime Security and Integrity Verification
            if (!PathoLabProCSharp.Services.SecurityGuard.VerifyRuntimeIntegrity())
            {
                Log("Security integrity verification failed.");
                MessageBox.Show("Security integrity verification failed. The application cannot run.", "Security Verification", MessageBoxButton.OK, MessageBoxImage.Stop);
                Shutdown();
                return;
            }
            Log("Security verification passed.");

            // 1. Global unhandled exception handlers
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                var ex = args.ExceptionObject as Exception;
                Log($"UnhandledException: {ex?.Message}\n{ex?.StackTrace}");
                MessageBox.Show($"Application Error:\n{ex?.Message}\n\n{ex?.StackTrace}", "Fatal Error", MessageBoxButton.OK, MessageBoxImage.Error);
            };

            DispatcherUnhandledException += (s, args) =>
            {
                Log($"DispatcherUnhandledException: {args.Exception.Message}\n{args.Exception.StackTrace}");
                MessageBox.Show($"Unexpected UI Error:\n{args.Exception.Message}\n\n{args.Exception.StackTrace}", "Runtime Error", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            // 2. Initialize EF Core Database Schema & Seed Data
            try
            {
                Log("Initializing Database...");
                using var db = new PathoLabDbContext();
                DbInitializer.Initialize(db);
                Log("Database initialized successfully.");
            }
            catch (Exception ex)
            {
                Log($"Database Initialization Error: {ex.Message}\n{ex.StackTrace}");
                MessageBox.Show($"Database Initialization Error:\n{ex.Message}\n\n{ex.InnerException?.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            // 3. Offline Workstation License Verification
            Log("Checking license...");
            bool licensed = PathoLabProCSharp.Services.LicenseService.IsLicensed();
            Log($"License check result: {licensed}");
            if (!licensed)
            {
                Log("Not licensed. Opening ActivationWindow...");
                var activationWin = new ActivationWindow();
                bool? activated = activationWin.ShowDialog();
                if (activated != true || !activationWin.IsSuccessfullyActivated)
                {
                    Log("Activation cancelled or failed. Shutting down.");
                    Shutdown();
                    return;
                }
                Log("Activation succeeded.");
            }

            // 4. Sync print defaults (A4, Actual size, 600 dpi, Black & White, no margins) with Edge print settings
            try
            {
                var prefs = PathoLabProCSharp.Services.PrintPreferencesService.Load();
                bool isColor = prefs.ColorMode.Equals("Color", StringComparison.OrdinalIgnoreCase);
                PathoLabProCSharp.Services.EdgePrintSettingsHelper.ApplyEdgePrintPreferences(
                    prefs.PaperSize,
                    prefs.ScaleMode,
                    prefs.QualityDpi,
                    isColor,
                    prefs.MarginsNone);
                Log($"Print defaults synced: PaperSize={prefs.PaperSize}, ScaleMode={prefs.ScaleMode}, QualityDpi={prefs.QualityDpi}, ColorMode={prefs.ColorMode}, MarginsNone={prefs.MarginsNone}");
            }
            catch (Exception ex)
            {
                Log($"Failed to sync print preferences on startup: {ex.Message}");
            }

            // 5. Show Login Window as startup window
            Log("Creating and showing LoginWindow...");
            var loginWin = new LoginWindow();
            MainWindow = loginWin;
            loginWin.Show();
            Log("LoginWindow shown successfully.");
        }
    }
}
