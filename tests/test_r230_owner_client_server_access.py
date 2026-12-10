"""R230 owner-reported client pagination and independent server management."""
from pathlib import Path
import unittest
ROOT=Path(__file__).resolve().parents[1]
def src(p):return (ROOT/p).read_text(encoding="utf-8")
class OwnerClientServerAccess(unittest.TestCase):
    def test_three_rows_and_selected_copy(self):
        x=src("native-launcher/MainWindow.xaml")
        c=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn('Name="SavedCopiesList" MaxHeight="144"',x)
        self.assertIn('Property="Height" Value="44"',x)
        self.assertIn("SavedCopyPageSize = 3",c)
        self.assertIn("selectedIndex/SavedCopyPageSize",c)
        self.assertIn("SavedCopiesList.SelectedItem=_savedCopyChoices",c)
    def test_independent_server_navigation(self):
        c=src("native-launcher/MainWindow.xaml.cs")
        x=src("native-launcher/MainWindow.xaml")
        self.assertIn('Click="OpenReadyServerTools"',x)
        self.assertIn('Name="WizardToolsReturnButton"',x)
        nav=c.split("private void OpenReadyServerTools",1)[1].split("private void ToggleServerAdvanced",1)[0]
        self.assertIn("CurrentServerMatchesVerifiedSession()",nav)
        self.assertNotIn("PinnedServerClientBuild",nav)
        self.assertNotIn("UploadServerPackage(",nav)
        self.assertIn("ServerStagePolicy.Review",c)
    def test_native_gate(self):
        probe=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        self.assertIn("OwnerClientRowsAndServerTools",probe)
        self.assertIn("list.Items.Count==3&&list.SelectedIndex==2",probe)
        self.assertIn("bottom<=list.ActualHeight+1",probe)
        self.assertIn("workspaceBottom<=win.ClientWorkspace.ActualHeight+1",probe)
        self.assertIn("OwnerClientRowsAndServerTools",src(".github/workflows/r209-native-standard-self-update-fullhd.yml"))
if __name__=="__main__":unittest.main()
