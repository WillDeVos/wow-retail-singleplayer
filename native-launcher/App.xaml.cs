using System.Windows;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length>0 && e.Args[0]=="--streaming-host-admin")
        {
            // Elevated, purpose-specific path. No default main workspace or
            // network request is created before UAC identity validation.
            if(!StreamingHostElevation.ValidAdminArgs(e.Args)
                || !StreamingHostElevation.IsAdministrator())
            {
                Shutdown(4);
                return;
            }
            ShutdownMode=ShutdownMode.OnMainWindowClose;
            try
            {
                MainWindow=new StreamingHostAdminWindow(e.Args[1]);
                MainWindow.Show();
            }
            catch(Exception)
            {
                Shutdown(5);
            }
            return;
        }
        if (e.Args.Length>0 && e.Args[0]=="--apply-native-update")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            Shutdown(SelfUpdater.Apply(e.Args));
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--streaming-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path)
                    || System.IO.File.Exists(System.IO.Path.ChangeExtension(path,".png")))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report or screenshot.");
                var report=StreamingUiLayoutProbe.Run(path);
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--backup-integrity-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=BackupIntegrityLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--service-controls-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=ServerServiceControlsLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--server-stage-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=ServerStageLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--release-readiness-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=ReleaseReadinessLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--backup-guidance-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=ServerBackupGuidanceLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--task-hub-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherTaskHubLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--vault-recovery-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=VaultRecoveryLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--ux-density-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=UxDensityProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite UX QA.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }        if(e.Args.Length==2 && e.Args[0]=="--server-inventory-test-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=ServerInventorySelfTest.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite server inventory QA.");
                System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }        if(e.Args.Length==2 && e.Args[0]=="--workbench-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=WorkbenchLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite layout QA.");
                System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }        if (e.Args.Length==2 && e.Args[0]=="--server-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=ServerWizardLayoutProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite server layout report.");
                System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--ui-readability-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=UiReadabilityProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing UI QA report.");
                System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed ? 0 : 1);
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Contains("--self-test") || e.Args.Contains("--self-test-report"))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                var report = Task.Run(SelfTest.RunAsync).GetAwaiter().GetResult();
                var json = System.Text.Json.JsonSerializer.Serialize(report);
                var index = Array.IndexOf(e.Args, "--self-test-report");
                if (index >= 0)
                {
                    if (index+1>=e.Args.Length)
                        throw new ArgumentException("Missing native self-test report path.");
                    var path = System.IO.Path.GetFullPath(e.Args[index+1]);
                    if (System.IO.File.Exists(path))
                        throw new InvalidOperationException("Refusing to overwrite existing QA report.");
                    System.IO.File.WriteAllText(path,json);
                }
                else Console.WriteLine(json);
                Shutdown(report.Passed ? 0 : 1);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Shutdown(2);
            }
            return;
        }
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }
}
