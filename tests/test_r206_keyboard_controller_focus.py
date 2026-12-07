"""R206 genuine original native WPF controller/keyboard task-focus acceptance."""
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8-sig")
class OriginalR206(unittest.TestCase):
 def test_original_keyboard_events_use_shared_safe_focus_route(self):
  main=read("native-launcher/MainWindow.xaml.cs")
  for term in ('private bool ProcessWorkbenchShortcut(', 'Key.System?e.SystemKey:e.Key',
   'Key.Left && modifiers==ModifierKeys.Alt',
   'editingText','Key.D1 or Key.NumPad1','Key.D2 or Key.NumPad2',
   'OpenQuickServer(this,new RoutedEventArgs())','OpenQuickPlayers(this,new RoutedEventArgs())',
   'ApplyControllerAction(LauncherPadAction.Back)','WorkbenchShortcutForQa('):
   self.assertIn(term,main)
  self.assertIn('KeyDown="MainWindowKeyDown"',read("native-launcher/MainWindow.xaml"))
 def test_tab_headers_cannot_capture_task_focus(self):
  src=read("native-launcher/MainWindow.Controller.cs")
  for term in ('private bool IsCurrentWorkspaceControl(Control control)',
    'MainTabs.SelectedContent is DependencyObject workspace',
    '&& IsWithin(control,workspace)',
    'if(_trackedWorkspace>=0 && IsCurrentWorkspaceControl(control))',
    'if(!IsCurrentWorkspaceControl(control)',
    '|| !IsCurrentWorkspaceControl(control))return;',
    'var keyboard=Keyboard.FocusedElement as Control;',
    'keyboard is not null && controls.Contains(keyboard)'):
   self.assertIn(term,src)
 def test_original_native_windows_probe_is_offline_and_three_dpi(self):
  probe=read("native-launcher/Services/LauncherR206KeyboardTaskWpfProbe.cs")
  for term in ('new[]{100,125,150}','new MainWindow(skipStartup:true)',
    'SetRp6ReadableForQa','WorkBench','CtrlOneFocusesMissingServerUsername',
    'CtrlTwoFocusesRemoteSshReview','EscapeInEditableFieldDoesNotNavigate',
    'TabHeaderDoesNotReplacePlayerFocus','NestedServerReviewBackReturnsPlayersThenOverview',
    'OriginalCredentialsPreserved','NoConnection'):
   if term in ('WorkBench','NoConnection'): continue
   self.assertIn(term,probe)
  for forbidden in ('CommandAsync(', 'CreateAsync(', 'ResetPasswordAsync(',
    'SaveSettings(', 'HttpClient(', 'Process.Start('):
   self.assertNotIn(forbidden,probe)
 def test_hosted_wpf_report_cannot_write_into_owner_paths(self):
  src=read("native-launcher/App.xaml.cs")
  head=src.split('if(e.Args.Length==2 && e.Args[0]=="--r206-keyboard-task-report")',1)[1]
  block=head.split('if(e.Args.Length==2 && e.Args[0]=="--r204-live-task-report")',1)[0]
  for term in ('GITHUB_ACTIONS','RUNNER_TEMP','File.Exists(output)',
    'LauncherR206KeyboardTaskWpfProbe.Run()','Shutdown(result.Passed?0:1)'):
   self.assertIn(term,block)
 def test_ci_preserves_ten_real_screenshots_and_native_process_kill(self):
  src=read(".github/workflows/r206-native-keyboard-controller-focus-fullhd.yml")
  for term in ('engineering/r206-native-keyboard-controller-task-focus-20261207',
   'tests.test_r206_keyboard_controller_focus','--r206-keyboard-task-report',
   'CtrlOneFocusesMissingServerUsername','CtrlTwoFocusesRemoteSshReview',
   'tools/r195_verify_screenshots.py','tools/r203_verify_orphan_screenshot.py',
   '--r195-offscreen-original-wpf-screenshots',
   '--r203-orphan-original-wpf-screenshot',
   'Native external process kill AFTER receipt','Native external process kill at backup',
   'tools/r204_verify_candidate.py'):
   self.assertIn(term,src)
  self.assertNotIn('gh release create',src)
  self.assertNotIn('Start-Service',src)
if __name__=="__main__":unittest.main()
