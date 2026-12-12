using System.Windows;
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length>0 && e.Args[0]=="--restart-streaming-host")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            Shutdown(e.Args.Length==2
                ? StreamingHostRestart.RestartElevated(e.Args[1]) : 2);
            return;
        }
        if (e.Args.Length>0 && e.Args[0]=="--register-streaming-provider")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            Shutdown(e.Args.Length==2
                ? StreamingRegistration.ApplyForCurrentProcess(e.Args[1]) : 2);
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--recover-native-update")
        {
            // Explicit manual recovery from a preserved staged helper only.
            // There is no automatic owner EXE replacement or server action.
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var helper=Environment.ProcessPath
                    ??throw new IOException("No update helper executable.");
                var result=NativeUpdateRecovery.Recover(e.Args[1],helper);
                Shutdown(new[]{"restored-missing","restored-partial",
                    "complete","restored","prepared"}.Contains(result)?0:7);
            }
            catch(Exception){Shutdown(7);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r218-streaming-approval-recheck-wpf-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R218 original hosted standard WPF only.");
                var result=LauncherR218StreamingApprovalWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r217-rp6-recovery-recheck-wpf-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R217 hosted standard WPF only.");
                var result=LauncherR217RecoveryRecheckWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r216-updater-recovery-route-wpf-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R216 hosted standard WPF only.");
                var result=LauncherR216UpdaterRecoveryRouteWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r215-provider-switch-wpf-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R215 hosted standard WPF only.");
                var result=LauncherR215ProviderSwitchWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r214-native-recovery-preflight-wpf-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R214 requires hosted standard WPF only.");
                var result=LauncherR214NativeRecoveryPreflightWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r213-streaming-update-epoch-wpf-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R213 requires hosted standard WPF only.");
                var result=LauncherR213StreamingInterlockWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r212-apollo-alias-rp6-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R212 requires hosted standard WPF only.");
                var result=LauncherR212ApolloAliasWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r211-update-check-wpf-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.AllowInPlaceUpdate
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R211 only permits hosted standard WPF synthetic acceptance.");
                var result=LauncherR211NativeUpdateCheckWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r209-disposable-relaunch-ack")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var process=Environment.ProcessPath;
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||string.IsNullOrWhiteSpace(process)
                    ||LauncherRuntimeChannel.IsRp6PortableQa
                    ||LauncherConstants.AppVersion!="0.3.16-native-preview")
                    throw new InvalidOperationException("Not a hosted R209 source-built original native relaunch.");
                var sandbox=System.IO.Path.GetFullPath(System.IO.Path.Combine(
                    temp,"r209-disposable-updater"));
                var ack=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.Path.GetDirectoryName(ack)!.Equals(sandbox,
                        StringComparison.OrdinalIgnoreCase)
                    ||!System.IO.Path.GetFullPath(process).StartsWith(
                        sandbox+System.IO.Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(ack))
                    throw new InvalidOperationException("No relaunch outside R209 sandbox.");
                System.IO.File.WriteAllText(ack,
                    "R209_ORIGINAL_STANDARD_0.3.16_RELAUNCH_OK");
                Shutdown(0);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==3 && e.Args[0]=="--r209-standard-upgrade-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                var old=System.IO.Path.GetFullPath(e.Args[2]);
                var prefix=System.IO.Path.GetFullPath(temp??"").TrimEnd(
                    System.IO.Path.DirectorySeparatorChar)+System.IO.Path.DirectorySeparatorChar;
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)
                    ||!old.Equals(System.IO.Path.Combine(temp,"r209-prior-binary",
                        "WoW-Retail-Singleplayer.exe"),StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("Not hosted R209 original Windows updater QA.");
                var result=LauncherR209RealInPlaceUpgradeProbe.Run(old);
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r208-portable-owner-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output)
                    ||!LauncherRuntimeChannel.IsRp6PortableQa)
                    throw new InvalidOperationException("R208 only permits isolated hosted portable QA WPF acceptance.");
                var result=LauncherR208PortableOwnerWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r207-linux-server-wizard-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output))
                    throw new InvalidOperationException("R207 requires isolated hosted Windows WPF.");
                var result=LauncherR207LinuxWizardWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r206-keyboard-task-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted original R206 WPF report.");
                var result=LauncherR206KeyboardTaskWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r204-live-task-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted original WPF R204 task report.");
                var result=LauncherR204LiveTaskWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r203-controller-back-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp)
                    ||!output.StartsWith(System.IO.Path.GetFullPath(temp)
                        .TrimEnd(System.IO.Path.DirectorySeparatorChar)
                        +System.IO.Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)
                    ||System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted original WPF back report.");
                var result=LauncherR203ControllerBackProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r203-orphan-original-wpf-screenshot")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var result=LauncherR203OrphanOffscreenProbe.Run(e.Args[1]);
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==1 && e.Args[0]=="--r201-journal-write-worker")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try {Shutdown(LauncherR201UncommittedJournalProbe.RunWorker());}
            catch(Exception){Shutdown(9);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r201-journal-write-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    || string.IsNullOrWhiteSpace(temp)
                    || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted journal QA output.");
                var result=LauncherR201UncommittedJournalProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r201-first-run-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    || string.IsNullOrWhiteSpace(temp)
                    || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted first-run WPF QA output.");
                var result=LauncherR201FirstRunWpfProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r200-abrupt-update-worker")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try { Shutdown(LauncherR200BoundaryProbe.RunWorker(e.Args[1])); }
            catch(Exception){Shutdown(9);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r200-boundary-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                   || string.IsNullOrWhiteSpace(temp)
                   || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                   || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted original native WPF QA output.");
                var result=LauncherR200BoundaryProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }        if(e.Args.Length==2 && e.Args[0]=="--r199-abrupt-update-worker")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try { Shutdown(LauncherR199AbruptUpdateProbe.RunWorker(e.Args[1])); }
            catch(Exception){Shutdown(9);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r199-abrupt-recovery-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            string? validatedReport=null;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    || string.IsNullOrWhiteSpace(temp)
                    || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted abrupt-update test.");
                validatedReport=output;
                var result=LauncherR199AbruptUpdateProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception ex)
            {
                // A failed probe remains failed. Only nonsecret stage and
                // exception category are recorded, never a successful case.
                if(validatedReport is not null)
                {
                    try
                    {
                        using var stream=new System.IO.FileStream(validatedReport,
                            System.IO.FileMode.CreateNew,System.IO.FileAccess.Write);
                        System.Text.Json.JsonSerializer.Serialize(stream,new
                        {
                            Passed=false,SyntheticOnly=true,
                            FailureStage=LauncherR199AbruptUpdateProbe.DiagnosticStage,
                            ExceptionType=ex.GetType().Name,
                            ErrorCode=ex.HResult,
                            ChildExitCode=LauncherR199AbruptUpdateProbe.DiagnosticChildExitCode
                        });
                    }
                    catch(System.IO.IOException){}
                    catch(UnauthorizedAccessException){}
                }
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length>0 && e.Args[0]=="--apply-native-update")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            Shutdown(SelfUpdater.Apply(e.Args));
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--rp6-portable-channel-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(output))
                    throw new InvalidOperationException("QA channel report already exists.");
                var result=new {
                    rp6PortableQa=LauncherRuntimeChannel.IsRp6PortableQa,
                    settingsDirectory=LauncherRuntimeChannel.DataDirectoryName,
                    inPlaceSelfUpdateAllowed=LauncherRuntimeChannel.AllowInPlaceUpdate,
                    physicalRp6StreamPixels="1920x1080",
                    noOwnerSettingsOrClientFilesRead=true
                };
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(LauncherRuntimeChannel.IsRp6PortableQa
                    && !LauncherRuntimeChannel.AllowInPlaceUpdate ? 0 : 1);
            }
            catch(Exception)
            {
                Shutdown(2);
            }
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r197-first-viewport-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    || string.IsNullOrWhiteSpace(temp)
                    || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Refuse non-hosted WPF QA output.");
                var result=LauncherR197FirstViewportProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r198-player-task-flow-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    || string.IsNullOrWhiteSpace(temp)
                    || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted original WPF QA output.");
                var result=LauncherR198PlayerTaskFlowProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r198-disposable-relaunch-ack")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var process=Environment.ProcessPath;
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                   || string.IsNullOrWhiteSpace(temp)
                   || string.IsNullOrWhiteSpace(process))
                    throw new InvalidOperationException("Not a hosted disposable relaunch.");
                var sandbox=System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(temp,"r198-disposable-updater"));
                var ack=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.Path.GetDirectoryName(ack)!.Equals(sandbox,
                       StringComparison.OrdinalIgnoreCase)
                   || !System.IO.Path.GetFullPath(process).StartsWith(
                       sandbox+System.IO.Path.DirectorySeparatorChar,
                       StringComparison.OrdinalIgnoreCase)
                   || System.IO.File.Exists(ack))
                    throw new InvalidOperationException("Relaunch acknowledgement outside private sandbox.");
                System.IO.File.WriteAllText(ack,
                    "R198_DISPOSABLE_REAL_NATIVE_WPF_RELAUNCH_OK");
                Shutdown(0);
            }
            catch(Exception){Shutdown(2);}
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r198-disposable-recovery-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                   || string.IsNullOrWhiteSpace(temp)
                   || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)
                   || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Not a hosted recovery test.");
                var result=LauncherR198DisposableUpdateRecoveryProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception){Shutdown(2);}
            return;
        }        if(e.Args.Length==2 && e.Args[0]=="--r197-disposable-selfupdate-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                var output=System.IO.Path.GetFullPath(e.Args[1]);
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    || string.IsNullOrWhiteSpace(temp)
                    || !output.StartsWith(System.IO.Path.GetFullPath(temp)
                        +System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
                    || System.IO.File.Exists(output))
                    throw new InvalidOperationException("Refuse non-hosted or overwritten update QA output.");
                var result=LauncherR197DisposableSelfUpdateProbe.Run();
                System.IO.File.WriteAllText(output,
                    System.Text.Json.JsonSerializer.Serialize(result));
                Shutdown(result.Passed?0:1);
            }
            catch(Exception)
            {
                Shutdown(2);
            }
            return;
        }
        if(e.Args.Length==2 && e.Args[0]=="--r196-server-guided-focus-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR196ServerGuidedFocusProbe.Run();
                var file=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(file))
                    throw new IOException("Refuse to replace original WPF QA evidence.");
                System.IO.File.WriteAllText(file,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                var file=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.File.Exists(file))
                    System.IO.File.WriteAllText(file,
                        System.Text.Json.JsonSerializer.Serialize(new
                        {Passed=false,SyntheticOnly=true,ErrorType=ex.GetType().Name}));
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--r195-player-field-jump-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR195PlayerFieldJumpProbe.Run();
                var file=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(file))
                    throw new IOException("Refuse to overwrite existing QA report.");
                System.IO.File.WriteAllText(file,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                var file=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.File.Exists(file))
                    System.IO.File.WriteAllText(file,
                        System.Text.Json.JsonSerializer.Serialize(new
                        {Passed=false,SyntheticOnly=true,ErrorType=ex.GetType().Name}));
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--r195-offscreen-original-wpf-screenshots")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR195OffscreenWpfProbe.Run(e.Args[1]);
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true")
                {
                    try
                    {
                        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                        var path=System.IO.Path.GetFullPath(e.Args[1]);
                        if(!string.IsNullOrWhiteSpace(temp)
                            && path.StartsWith(System.IO.Path.GetFullPath(temp)
                                +System.IO.Path.DirectorySeparatorChar,
                                StringComparison.OrdinalIgnoreCase)
                            && System.IO.Directory.Exists(path))
                            System.IO.File.WriteAllText(
                                System.IO.Path.Combine(path,"R195-SYNTHETIC-FAILURE.txt"),
                                ex.GetType().Name+": "+ex.Message);
                    }
                    catch(System.IO.IOException){}
                }
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--r194-player-ux-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR194PlayerUxProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))throw new IOException("Report exists.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.File.Exists(path))
                    System.IO.File.WriteAllText(path,
                        System.Text.Json.JsonSerializer.Serialize(new
                        {Passed=false,SyntheticOnly=true,ErrorType=ex.GetType().Name}));
                Shutdown(2);
            }
            return;
        }        if (e.Args.Length==2 && e.Args[0]=="--r194-synthetic-screenshots")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR194SyntheticScreenshotProbe.Run(e.Args[1]);
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                // Hosted-only test data, never real account or owner state.
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true")
                {
                    try
                    {
                        var folder=System.IO.Path.GetFullPath(e.Args[1]);
                        if(System.IO.Directory.Exists(folder))
                            System.IO.File.WriteAllText(
                                System.IO.Path.Combine(folder,"R194-SYNTHETIC-FAILURE.txt"),
                                ex.GetType().Name+": "+ex.Message);
                    }
                    catch(System.IO.IOException){}
                }
                Shutdown(2);
            }
            return;
        }        if (e.Args.Length==2 && e.Args[0]=="--r192-rp6-legibility-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR192Rp6ReadabilityProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.File.Exists(path))
                    System.IO.File.WriteAllText(path,
                        System.Text.Json.JsonSerializer.Serialize(new
                        {
                            Passed=false,SyntheticOnly=true,ErrorType=ex.GetType().Name,
                            Error=ex.Message,Stack=ex.StackTrace
                        }));
                Shutdown(2);
            }
            return;
        }        if (e.Args.Length==2 && e.Args[0]=="--r188-wizard-transition-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR188WizardProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.File.Exists(path))
                    System.IO.File.WriteAllText(path,
                        System.Text.Json.JsonSerializer.Serialize(new {
                            Passed=false,SyntheticOnly=true,ErrorType=ex.GetType().Name,
                            Error=ex.Message,Stack=ex.StackTrace
                        }));
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--r187-dynamic-resize-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR187ResizeProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if(!System.IO.File.Exists(path))
                    System.IO.File.WriteAllText(path,
                        System.Text.Json.JsonSerializer.Serialize(new {
                            Passed=false,SyntheticOnly=true,ErrorType=ex.GetType().Name,
                            Error=ex.Message,Stack=ex.StackTrace
                        }));
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--r186-all-workspaces-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR186AllWorkspaceProbe.Run();
                var path=System.IO.Path.GetFullPath(e.Args[1]);
                if (System.IO.File.Exists(path))
                    throw new InvalidOperationException("Refusing to overwrite an existing QA report.");
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(report));
                Shutdown(report.Passed?0:1);
            }
            catch(Exception ex)
            {
                // Synthetic-only hosted CI diagnostic. Never overwrite an
                // existing report, and never dump app settings or form values.
                var receipt=System.IO.Path.GetFullPath(e.Args[1]);
                if (!System.IO.File.Exists(receipt))
                    System.IO.File.WriteAllText(receipt,
                        System.Text.Json.JsonSerializer.Serialize(new
                        {
                            Passed=false,SyntheticOnly=true,
                            Stage="R186 original WPF hosted QA",
                            ErrorType=ex.GetType().Name,
                            Error=ex.Message,
                            Stack=ex.StackTrace
                        }));
                Console.Error.WriteLine(ex.GetType().Name);
                Shutdown(2);
            }
            return;
        }
        if (e.Args.Length==2 && e.Args[0]=="--r185-fullhd-display-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR185DisplayProbe.Run();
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
        if (e.Args.Length==2 && e.Args[0]=="--r184-nested-scroll-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR184LayoutProbe.Run();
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
        if (e.Args.Length==2 && e.Args[0]=="--r183-workspace-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR183LayoutProbe.Run();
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
        if (e.Args.Length==2 && e.Args[0]=="--r182-notice-combo-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR182LayoutProbe.Run();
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
        if (e.Args.Length==2 && e.Args[0]=="--r181-approval-touch-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherR181LayoutProbe.Run();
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
        if (e.Args.Length==2 && e.Args[0]=="--controller-layout-report")
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var report=LauncherControllerLayoutProbe.Run();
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
