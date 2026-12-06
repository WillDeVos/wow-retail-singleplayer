"""R193: exact source, not a bypass, for legacy original-WPF desktop probes.

Hosted Windows clamps offscreen Window geometry to ~1044 DIP; the original
WorkbenchRoot needs the exact synthetic viewport for desktop no-scroll tests.
Retain all existing security controls and native tests.
"""
from pathlib import Path
import json
import unittest

ROOT=Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R193SyntheticDesktopReadiness(unittest.TestCase):
    def test_exact_width_on_original_win32_wpf_probes(self):
        for name in ("VaultRecoveryLayoutProbe", "ServerStageLayoutProbe",
                     "ServerServiceControlsLayoutProbe"):
            text=read("native-launcher/Services/"+name+".cs")
            self.assertRegex(text,r"new MainWindow\(skipStartup:\s*true\)")
            self.assertIn("window.Show();",text)
            self.assertIn("window.ArrangeOriginalLogicalSurfaceForQa(",text)
            self.assertLess(text.index("window.Show();"),
                            text.index("window.ArrangeOriginalLogicalSurfaceForQa("))
            self.assertIn("NoPageScrollbars",text)
            self.assertIn("Scenarios",text)
            self.assertIn("SyntheticOnly",text)

    def test_server_readiness_guards_remain_strict(self):
        stage=read("native-launcher/Services/ServerStageLayoutProbe.cs")
        for marker in ("UnverifiedDownloadBlocked","UnauthenticatedSshBlocked",
                       "WrongPlatformBlocked","ReadyEnabled","&& x.NoPageScrollbars"):
            self.assertIn(marker,stage)
        service=read("native-launcher/Services/ServerServiceControlsLayoutProbe.cs")
        for marker in ("IdentityEditBlocks","ServiceSelectionInvalidates",
                       "StatusFirst","RunningChoices","StoppedChoices",
                       "x.NoPageScrollbars"):
            self.assertIn(marker,service)
        recovery=read("native-launcher/Services/VaultRecoveryLayoutProbe.cs")
        for marker in ("RecoveryVisible","TextWrapped","ButtonsVisible",
                       "PanelFits","x.NoPageScrollbars"):
            self.assertIn(marker,recovery)

    def test_r192_handheld_touch_scroll_and_controller_preserved(self):
        compact=read("native-launcher/MainWindow.Compact.cs")
        self.assertIn("PanningMode=PanningMode.VerticalOnly",compact)
        self.assertIn("VerticalScrollBarVisibility=ScrollBarVisibility.Hidden",compact)
        self.assertIn("HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled",compact)
        self.assertIn("UpdateRp6ReadabilityViewport",compact)
        self.assertIn("RevealFocusedControlAfterResize",compact)
        rp6=read("native-launcher/MainWindow.Rp6Readability.cs")
        self.assertIn("Grid.SetRow(summary,_rp6ReadableMode?0:1)",rp6)
        self.assertIn("SetRp6ReadableForQa",rp6)
        self.assertIn("Rp6ReadabilityButton.Content",rp6)

    def test_release_docs_do_not_claim_device_approval(self):
        status=json.loads(read("docs/PROJECT-STATUS.json"))
        data=status["r193_rp6_independent_acceptance"]
        self.assertFalse(data["physical_rp6_touch_controller_acceptance_passed"])
        self.assertFalse(data["real_rp6_physically_available"])
        self.assertFalse(data["installed_lenovo_033_verified"])
        self.assertFalse(data["wow_clients_or_dell_modified"])
        self.assertIn("RP6-independent",read("docs/RELEASE-NOTES.md"))
        self.assertIn("Physical-device RP6 validation remains outstanding",
                      read("docs/ROADMAP.md"))

if __name__=="__main__":
    unittest.main()
