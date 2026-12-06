using System.ComponentModel;
using System.Diagnostics;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

/// <summary>
/// Purpose-specific UAC helper opened ONLY after explicit approval.
/// No Program Files edits. Sunshine uses the official local HTTPS apps API;
/// Apollo uses its vendor Web UI, because its auth uses cookie sessions.
/// All passwords and accepted certificate pins are session-only in memory.
/// </summary>
internal sealed class StreamingHostAdminWindow : Window
{
    private readonly string _provider;
    private readonly StreamingEntryPlan _plan;
    private readonly TextBox _user=new(){MinHeight=44};
    private readonly PasswordBox _password=new(){MinHeight=44};
    private readonly TextBlock _status=new(){TextWrapping=TextWrapping.Wrap,FontSize=13};
    private readonly TextBlock _fingerprint=new(){TextWrapping=TextWrapping.Wrap,FontSize=12};
    private readonly CheckBox _trust=new()
    {
        Content="I verified this certificate belongs to my local streaming host.",
        MinHeight=44
    };
    private readonly Button _read=new(){Content="1. Read local host certificate",MinHeight=44};
    private readonly Button _inspect=new(){Content="2. Check existing entry",MinHeight=44,IsEnabled=false};
    private readonly Button _apply=new(){Content="3. Add / update my launcher entry",MinHeight=44,IsEnabled=false};
    private readonly Button _open=new(){Content="Open Apollo Web UI",MinHeight=44};
    private string? _approvedCertificate;
    private int? _reviewedIndex;
    private bool _busy;
    private GamepadButtonNavigator? _controller;

    internal StreamingHostAdminWindow(string provider)
    {
        _provider=provider;
        _plan=StreamingEntryPolicy.Review(provider,Environment.ProcessPath);
        Title="Manage streaming host entry — Windows UAC approved";
        Width=760;Height=690;MinWidth=650;MinHeight=570;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        if(!StreamingHostElevation.IsAdministrator() || !_plan.Ready)
            throw new UnauthorizedAccessException("UAC-approved installed launcher required.");
        var main=new Grid{Margin=new Thickness(24)};
        Content=main;
        var panel=new StackPanel{VerticalAlignment=VerticalAlignment.Top};
        main.Children.Add(panel);
        panel.Children.Add(Label("Streaming host: "+provider,22,true));
        panel.Children.Add(Label(
            "Your Moonlight/Artemis entry opens the independent launcher, "+
            "not the original WoW game. No live server, game files or streaming "+
            "clients will be changed by reading this page.",13));
        panel.Children.Add(Label("Application: "+StreamingEntryPolicy.Name,14,true));
        panel.Children.Add(Label("Launch command: "+_plan.Command,12));
        if(provider=="Apollo")
        {
            panel.Children.Add(Label(
                "Apollo uses a cookie-authenticated Web UI (not Sunshine's Basic API). "+
                "Open its official local interface and enter the above command "+
                "under Applications. The launcher does not guess an unsupported Apollo login.",13));
            panel.Children.Add(_open);
            _open.Click+=(_,_)=>OpenVendorUi();
            _read.Visibility=Visibility.Collapsed;
            _inspect.Visibility=Visibility.Collapsed;
            _apply.Visibility=Visibility.Collapsed;
            _trust.Visibility=Visibility.Collapsed;
        }
        else
        {
            panel.Children.Add(Label(
                "Sunshine uses https://localhost:47990. First inspect the local TLS "+
                "fingerprint without sending credentials, then explicitly approve "+
                "it before querying or saving the application.",13));
            panel.Children.Add(_read);
            panel.Children.Add(_fingerprint);
            panel.Children.Add(_trust);
            _trust.IsEnabled=false;
            panel.Children.Add(Label("Sunshine Web UI username",12));
            panel.Children.Add(_user);
            panel.Children.Add(Label("Sunshine Web UI password (never stored)",12));
            panel.Children.Add(_password);
            var actions=new WrapPanel();
            actions.Children.Add(_inspect);actions.Children.Add(_apply);
            panel.Children.Add(actions);
            _read.Click+=async (_,_)=>await ObserveAsync();
            _trust.Checked+=(_,_)=>UpdateControls();
            _trust.Unchecked+=(_,_)=>UpdateControls();
            _inspect.Click+=async (_,_)=>await InspectAsync();
            _apply.Click+=async (_,_)=>await ApplyAsync();
            _user.TextChanged+=(_,_)=>InvalidateReview();
            _password.PasswordChanged+=(_,_)=>InvalidateReview();
        }
        panel.Children.Add(_status);
        _status.Text=provider=="Apollo"
            ?"UAC approved. Open Apollo's official application editor; no direct API changes are attempted."
            :"UAC approved. No streaming-host request has been sent yet.";
        _controller=new GamepadButtonNavigator(this,
            ()=>GamepadButtonNavigator.DescendantButtons(main),
            ()=>Close());
        Loaded+=(_,_)=>_controller.Start();
        Closed+=(_,_)=>_controller.Dispose();
    }

    private static TextBlock Label(string text,int size,bool title=false) =>
        new()
        {
            Text=text,FontSize=size,FontWeight=title?FontWeights.Bold:FontWeights.Normal,
            TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,9),
            Foreground=Application.Current.Resources["Foreground"] as Brush
        };

    private void OpenVendorUi()
    {
        if(MessageBox.Show(this,
           "Open the Apollo local application editor? The official Apollo Web UI "+
           "requires its own login, and you must review/save changes there.",
           "Open Apollo editor",MessageBoxButton.YesNo,MessageBoxImage.Question)
            !=MessageBoxResult.Yes) return;
        Process.Start(new ProcessStartInfo(StreamingEntryPolicy.LocalWebUi)
        {
            UseShellExecute=true
        });
        _status.Text="Apollo Web UI opened. The launcher did not change host configuration.";
    }

    private void InvalidateReview()
    {
        _reviewedIndex=null;
        UpdateControls();
    }

    private void UpdateControls()
    {
        var trusted=_approvedCertificate is not null && _trust.IsChecked==true;
        _read.IsEnabled=!_busy;
        _inspect.IsEnabled=!_busy && trusted;
        _apply.IsEnabled=!_busy && trusted && _reviewedIndex.HasValue;
    }

    private async Task ObserveAsync()
    {
        _busy=true;_trust.IsChecked=false;_trust.IsEnabled=false;
        _approvedCertificate=null;_reviewedIndex=null;UpdateControls();
        try
        {
            var fp=await StreamingHostApi.ObserveCertificateAsync(CancellationToken.None);
            _approvedCertificate=fp;
            _fingerprint.Text="Local TLS certificate SHA-256: "+fp;
            _trust.IsEnabled=true;
            _status.Text="Confirm this local streaming host's TLS identity, then read the existing entry.";
        }
        catch(Exception ex) when(ex is IOException or SocketException
            or System.Security.Authentication.AuthenticationException
            or OperationCanceledException or InvalidOperationException)
        {
            _status.Text="Could not inspect local HTTPS on port 47990. "+
                "Start your host and try again. No credentials were sent.";
        }
        finally { _busy=false;UpdateControls(); }
    }

    private async Task InspectAsync()
    {
        if(_trust.IsChecked!=true || _approvedCertificate is null)return;
        _busy=true;_reviewedIndex=null;UpdateControls();
        try
        {
            using var api=new StreamingHostApi(_approvedCertificate);
            var data=await api.GetAppsAsync(_user.Text,_password.Password,
                CancellationToken.None);
            var (index,conflict)=StreamingEntryPolicy.ExistingIndex(data);
            if(conflict)
            {
                _status.Text="Multiple entries share the launcher name. "+
                    "Remove duplicates manually in Sunshine before making any change.";
                return;
            }
            _reviewedIndex=index;
            _status.Text=index==-1
                ?"No entry has this name. Review Add, then approve to create exactly one."
                :"Existing launcher entry found at index "+index+
                 ". Review Update; this saves only our named application.";
        }
        catch(Exception ex) when(ex is HttpRequestException or InvalidDataException
            or InvalidOperationException or TaskCanceledException)
        {
            _status.Text="Unable to verify your local Sunshine application list. "+
                "Check login, pinned TLS and host version; no configuration changed.";
        }
        finally { _busy=false;UpdateControls(); }
    }

    private async Task ApplyAsync()
    {
        if(!_reviewedIndex.HasValue || _trust.IsChecked!=true
            || _approvedCertificate is null || _busy)return;
        var index=_reviewedIndex.Value;
        if(MessageBox.Show(this,
            "Windows UAC is approved. Save "+StreamingEntryPolicy.Name+
            " in your local Sunshine host application list?\n"+
            "Command: "+_plan.Command+"\n"+
            "This updates the streaming-host entry only, not the WoW client, "+
            "TrinityCore server, other streaming entries or games.",
            "Confirm Sunshine entry update",MessageBoxButton.YesNo,
            MessageBoxImage.Warning)!=MessageBoxResult.Yes)
            return;
        _busy=true;_reviewedIndex=null;UpdateControls();
        try
        {
            using var api=new StreamingHostApi(_approvedCertificate);
            await api.SaveVerifiedAsync(_plan,index,_user.Text,
                _password.Password,CancellationToken.None);
            _status.Text="Sunshine returned and confirmed the launcher entry. "+
                "Reconnect or refresh Moonlight to see it.";
        }
        catch(Exception ex) when(ex is HttpRequestException or InvalidDataException
            or InvalidOperationException or UnauthorizedAccessException or TaskCanceledException)
        {
            _status.Text="Entry update was not verified. Check Sunshine's "+
                "local Applications page and refresh the list before retrying.";
        }
        finally
        {
            _password.Clear();
            _busy=false;
            _trust.IsChecked=false;_approvedCertificate=null;
            UpdateControls();
        }
    }
}
