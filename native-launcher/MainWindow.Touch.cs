using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WoWRetailLauncher;
public partial class MainWindow
{
    private Control? _lastEditableField;
    private void InitializeTouchEntry()
    {
        // The focused control reference is not text and never captures a password.
        AddHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(TrackEditableFocus),true);
    }
    private void TrackEditableFocus(object sender,KeyboardFocusChangedEventArgs e)
    {
        if(e.NewFocus is TextBox {IsReadOnly:false} text)
            _lastEditableField=text;
        else if(e.NewFocus is PasswordBox password)
            _lastEditableField=password;
    }
    private void OpenTouchKeyboard(object sender,RoutedEventArgs e)
    {
        if(_lastEditableField is null || !_lastEditableField.IsVisible
            || !_lastEditableField.IsEnabled)
        {
            Status("Select an editable text or password field first.");
            return;
        }
        // Windows OSK is a first-party, touch-accessible keyboard. No shell,
        // arguments, copied passwords, arbitrary paths or launcher config writes.
        var osk=Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            "System32","osk.exe");
        if(!File.Exists(osk))
        {
            Status("Windows On-Screen Keyboard was not found on this PC.");
            return;
        }
        try
        {
            _lastEditableField.Focus();
            Keyboard.Focus(_lastEditableField);
            using var keyboard=Process.Start(new ProcessStartInfo
            {
                FileName=osk,UseShellExecute=false,CreateNoWindow=false
            });
            Status("Windows touch keyboard opened for the selected launcher field.");
        }
        catch(Exception ex) when (ex is System.ComponentModel.Win32Exception
            or InvalidOperationException or UnauthorizedAccessException)
        {
            Status("Windows touch keyboard could not open; no settings changed.");
        }
    }
}
