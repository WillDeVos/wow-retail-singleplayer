"""Original R231 keyboard and read-only server preflight contracts."""
import unittest
from pathlib import Path
R=Path(__file__).resolve().parents[1]
def read(p):return (R/p).read_text("utf-8")
class R231(unittest.TestCase):
    def test_controller_entry_is_local_and_cancelable(self):
        k=read("native-launcher/MainWindow.NativeEntry.cs")
        self.assertIn("LauncherPadAction.Back){CloseNativeEntry(false)",k)
        self.assertIn("SecureString",k)
        self.assertIn("Marshal.ZeroFreeBSTR",k)
        self.assertIn("_nativeEntrySecret?.Dispose()",k)
        self.assertIn(r"new string('\u25CF',secret.Length)",k)
        self.assertTrue(k.isascii())
        self.assertIn("PreviewKeyDown+=NativeEntryPreviewKeyDown",k)
        self.assertIn("PreviewKeyDown-=NativeEntryPreviewKeyDown",k)
        for forbidden in ("Process.Start","Clipboard.","SaveSettings(","RemoteServer.","Status("):
            self.assertNotIn(forbidden,k)
    def test_preflight_has_no_client_or_mutation_dependency(self):
        s=read("native-launcher/Services/ServerInventory.cs")
        cmd=s.split("private const string LinuxInspection",1)[1].split("public static string FixedLinuxCommand",1)[0]
        for tool in ("tar","git","cmake","c++","pkg-config"):
            self.assertIn("command -v "+tool,cmd)
        for forbidden in ("sudo ","apt install","CREATE DATABASE","clientVersion"):
            self.assertNotIn(forbidden,cmd)
        self.assertIn("Database authentication, schema, package dependencies and installation are not verified",s)
    def test_hosted_native_gate(self):
        self.assertIn("NativeEntryAndServerPreflight",read("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs"))
        self.assertIn("NativeEntryAndServerPreflight",read(".github/workflows/r209-native-standard-self-update-fullhd.yml"))
if __name__=="__main__":unittest.main()
