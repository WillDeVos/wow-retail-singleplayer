using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using Renci.SshNet;
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

/// <summary>
/// In-app, line-oriented interactive SSH shell. No external terminal, no persistent
/// history, no password prompts, no host trust on first use in this view.
/// Credentials and exact host-key pin come from the completed setup wizard.
/// </summary>
public partial class SshConsolePanel : UserControl
{
    private RemoteProfile? _profile;
    private CancellationTokenSource _stop = new();
    private readonly StringBuilder _buffer = new();
    private static readonly Regex Ansi = new(
        @"\x1B(?:\[[0-?]*[ -/]*[@-~]|\][^\a]*(?:\a|\x1B\\))",
        RegexOptions.Compiled);
    private SshClient? _client;
    private ShellStream? _stream;
    private int _pageFromEnd;
    private bool _closed;

    public SshConsolePanel()
    {
        InitializeComponent();
        ConsoleHost.Text="Remote server console";
        ConsoleStatus.Text="Connect your private server in the Servers workspace first.";
        Unloaded+=(_,_)=>ShutDown();
    }

    /// <summary>Start only after the parent launcher authenticated a pinned host key.</summary>
    public async Task ConnectToAsync(RemoteProfile profile)
    {
        RemoteServer.Validate(profile);
        if(!_closed) ShutDown();
        _stop=new CancellationTokenSource();
        _closed=false;
        _profile=profile;
        _pageFromEnd=0;
        _buffer.Clear();
        ConsoleOutput.Clear();
        ConsoleHost.Text="SSH console · "+profile.User+"@"+profile.Host;
        ConsoleStatus.Text="Connecting to the pinned SSH server with your private key...";
        ConsoleInput.IsEnabled=false;
        ConsoleSendButton.IsEnabled=false;
        await ConnectAsync();
    }

    private async Task ConnectAsync()
    {
        try
        {
            var connection = await Task.Run(() =>
            {
                _stop.Token.ThrowIfCancellationRequested();
                var client = new SshClient(RemoteServer.Info(_profile!));
                try
                {
                    RemoteServer.Pin(client, _profile!);
                    client.Connect();
                    _stop.Token.ThrowIfCancellationRequested();
                    // "dumb" avoids pretending this WPF textbox is an ANSI/VT terminal.
                    var stream = client.CreateShellStream("dumb", 100, 28, 0, 0, 4096);
                    return (client, stream);
                }
                catch { client.Dispose(); throw; }
            }, _stop.Token);

            if (_closed) { connection.stream.Dispose(); connection.client.Dispose(); return; }
            _client = connection.client;
            _stream = connection.stream;
            ConsoleStatus.Text = "Connected · pinned SHA-256 host key · SSH private key";
            ConsoleInput.IsEnabled = true;
            ConsoleSendButton.IsEnabled = true;
            ConsoleInput.Focus();
            _ = Task.Run(ReadLoop);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (_closed) return;
            var failure=SshFailureSummary.Describe(ex);
            ConsoleStatus.Text="SSH connection failed ("+failure.Code+"). "+failure.Guidance;
            Append("Connection failed. No shell commands were sent.\n");
        }
    }

    private void ReadLoop()
    {
        try
        {
            while (!_stop.IsCancellationRequested && _stream is { } shell
                   && _client?.IsConnected == true)
            {
                if (shell.DataAvailable)
                {
                    var value = shell.Read();
                    if (value.Length != 0 && !_closed)
                        Dispatcher.BeginInvoke(() => Append(value));
                }
                else Thread.Sleep(75);
            }
        }
        catch (Exception ex)
        {
            if (!_closed)
            {
                var failure=SshFailureSummary.Describe(ex);
                Dispatcher.BeginInvoke(() => ConsoleStatus.Text =
                    "SSH session ended ("+failure.Code+"). "+failure.Guidance);
            }
        }
        if (!_closed)
            Dispatcher.BeginInvoke(() =>
            {
                ConsoleInput.IsEnabled = false;
                ConsoleSendButton.IsEnabled = false;
                ConsoleStatus.Text = "Disconnected";
            });
    }

    private void Append(string data)
    {
        if (_closed) return;
        var clean = Ansi.Replace(data, "").Replace("\r", "");
        // Remove non-printing control characters except TAB/newline.
        clean = new string(clean.Where(c => c is '\n' or '\t' || !char.IsControl(c)).ToArray());
        _buffer.Append(clean);
        if (_buffer.Length > 65536)
            _buffer.Remove(0, _buffer.Length - 65536);
        if (_pageFromEnd == 0) RenderOutput();
    }

    private void RenderOutput()
    {
        var lines = _buffer.ToString().Split('\n');
        // Explicit page controls instead of a visible page scrollbar.
        var end = Math.Max(0, lines.Length - 1 - _pageFromEnd * 22);
        var begin = Math.Max(0, end - 23);
        ConsoleOutput.Text = string.Join("\n", lines.Skip(begin).Take(end - begin + 1));
        ConsoleOutput.CaretIndex = ConsoleOutput.Text.Length;
    }

    private async void ConsoleSend(object sender, RoutedEventArgs e)
    {
        var command = ConsoleInput.Text;
        if (string.IsNullOrWhiteSpace(command)) return;
        if (command.Length > 4096 || command.Any(c => c is '\r' or '\n' or '\0'))
        {
            ConsoleStatus.Text = "Command must be one line of at most 4096 characters.";
            return;
        }
        var shell = _stream;
        if (shell is null || _client?.IsConnected != true) return;
        ConsoleInput.Clear();
        _pageFromEnd = 0;
        try { await Task.Run(() => shell.WriteLine(command)); }
        catch (Exception ex)
        {
            var failure=SshFailureSummary.Describe(ex);
            ConsoleStatus.Text="Command could not be sent ("+failure.Code+"). "+failure.Guidance;
        }
        // Never save or locally echo command history, which could contain secrets.
    }

    private void ConsoleInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        ConsoleSend(sender, new RoutedEventArgs());
    }
    private void ConsoleOlder(object sender, RoutedEventArgs e)
    {
        _pageFromEnd = Math.Min(100, _pageFromEnd + 1);
        RenderOutput();
    }
    private void ConsoleLatest(object sender, RoutedEventArgs e)
    {
        _pageFromEnd = 0;
        RenderOutput();
    }
    private void ConsoleCopy(object sender, RoutedEventArgs e) => Clipboard.SetText(ConsoleOutput.Text);
    private async void ConsoleInterrupt(object sender, RoutedEventArgs e)
    {
        if (_stream is not { } shell || _client?.IsConnected != true) return;
        try { await Task.Run(() => shell.Write("\u0003")); }
        catch (Exception ex)
        {
            var failure=SshFailureSummary.Describe(ex);
            ConsoleStatus.Text="Interrupt failed ("+failure.Code+"). "+failure.Guidance;
        }
    }
    private void DisconnectConsole(object sender, RoutedEventArgs e)
    {
        ShutDown();
        ConsoleInput.IsEnabled=false;
        ConsoleSendButton.IsEnabled=false;
        ConsoleStatus.Text="Disconnected. Return to Servers and test SSH before reconnecting.";
    }

    private void ShutDown()
    {
        if (_closed) return;
        _closed = true;
        _stop.Cancel();
        try { _stream?.Dispose(); } catch { }
        try { _client?.Disconnect(); } catch { }
        try { _client?.Dispose(); } catch { }
        _buffer.Clear();
        _stop.Dispose();
    }
}
