"""Static safety contract for historical CDN executable proof; no network or user hosts."""
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SCRIPT = (ROOT / 'tools' / 'Probe-PinnedRetailCdnExecutable.ps1').read_text(encoding='utf-8')
WORKFLOW = (ROOT / '.github' / 'workflows' / 'r241-pinned-cdn-executable.yml').read_text(encoding='utf-8')

class PinnedCdnExecutable(unittest.TestCase):
    def test_exact_pins_and_disposable_isolation(self):
        for value in ('505802ef9c3ac9cfbaea9006ce9e464c',
                      '4831465d4b6a7db3302338ab0f1ac231',
                      '12.1.5.70961',
                      'GITHUB_ACTIONS', 'RUNNER_TEMP', 'AllowCdnDownload'):
            self.assertIn(value, SCRIPT)
        self.assertIn('if ($env:GITHUB_ACTIONS -ne', SCRIPT)
        self.assertIn('Destination must be a NEW disposable directory', SCRIPT)
        self.assertNotIn('Copy-Item -Recurse', SCRIPT)
        self.assertNotIn('Remove-Item', SCRIPT)

    def test_exe_is_real_and_receipt_is_not_playability(self):
        for value in ('Wow.exe', 'ReadUInt16()', 'ReadUInt32()', 'Get-FileHash',
                      'Get-AuthenticodeSignature', 'FullClientAcquired = $false',
                      'PlayabilityVerified = $false', 'OwnerSystemContacted = $false'):
            self.assertIn(value, SCRIPT)
        self.assertIn('source fetch', WORKFLOW)
        self.assertIn('25fcdefa9e189543b9ff62bee51cca6f4335f47d', WORKFLOW)
        self.assertNotIn('upload-artifact', WORKFLOW)
        self.assertNotIn('release', WORKFLOW.lower().replace('no distribution', ''))

if __name__ == '__main__':
    unittest.main()
