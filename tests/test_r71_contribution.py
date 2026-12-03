import json
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
DOC = (ROOT / 'docs/R71-HISTORY-AND-UPSTREAM-CONTRIBUTION.md').read_text(encoding='utf-8')

class ContributionEvidence(unittest.TestCase):
    def test_exact_history_links(self):
        for repo, sha in [
            ('TrinityCore', 'c4192c00729bfb1edf9d68dcb88e0a33b4c53e33'),
            ('TrinityCore', 'ac851cc19eb9e9031105a115671e6070525e6100'),
            ('TrinityCore', '34fd0ebd83247ef0f5f72ffe537789c9e4c78928'),
            ('TrinityCore', 'e6dd6d8b96a9398d5f647e55883d260eef07213f'),
            ('TrinityCore', 'e091a7ae6acd4d8055f544071312ef7e4d6bf2e0'),
            ('TrinityCore', '3548f9e6d40a82df10bb78ec7c41ee1559454a65'),
            ('WowPacketParser', '62422dd148baffa340725acc952f136c3a8078a8'),
        ]:
            self.assertIn(f'https://github.com/TrinityCore/{repo}/commit/{sha}', DOC)
        for claim in ('Two SQL files', '54 files', '8,257 changed lines', 'DB2Metadata', 'hotfix', 'Nine files'):
            self.assertIn(claim, DOC)

    def test_draft_and_scope(self):
        status = json.loads((ROOT / 'docs/PROJECT-STATUS.json').read_text(encoding='utf-8'))['r71_upstream_contribution']
        self.assertIn('https://github.com/TrinityCore/TrinityCore/pull/32183', DOC)
        self.assertIn('https://github.com/WillDeVos/TrinityCore/commit/bc9ba748bb7179562b8515fce7ffa4f465b5a28f', DOC)
        self.assertTrue(status['pr_draft_at_evidence_date'])
        self.assertIn('PR status is time-sensitive', DOC)
        self.assertIn('synthetic MSVC extracted-block test is not a full TrinityCore server build', DOC)
        for key in ('full_server_build_of_change_verified', 'retail_71240_supported', 'retail_71240_login_verified', 'retail_71240_gameplay_verified'):
            self.assertIs(status[key], False)
        self.assertIn('12.1.7.71240 is not supported or verified', DOC)

    def test_safety_and_workflows(self):
        for phrase in ('SQL-only supported-build registration', 'Full protocol/data-store port', 'Never copy older keys', 'spoof the build', 'disposable databases', 'actual 71240 login', 'CONTRIBUTING.md'):
            self.assertIn(phrase, DOC)
        for filename in ('TRINITYCORE-FORK.md', 'ROADMAP.md', 'RELEASE-NOTES.md'):
            text = (ROOT / 'docs' / filename).read_text(encoding='utf-8')
            self.assertIn('R71-HISTORY-AND-UPSTREAM-CONTRIBUTION.md', text)
            self.assertIn('71240 is not supported', text)

if __name__ == '__main__':
    unittest.main()
