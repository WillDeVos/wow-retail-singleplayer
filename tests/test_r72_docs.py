"""Preserve the complete pre-R72 documentation byte for byte."""
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# Actual immutable pre-R72 commit: the R72 source+docs commit is
# fc3d13743526e76277452639311ef91e13459fea. HEAD itself ALREADY
# contains R72; comparing it to R72+HEAD is self-contradictory.
PRE_R72 = "2369cdefbeb68c8f8f1a64cc02dc541bfbf38c5d"
R143_HEADER = "## R143 — source-locked documentation and Unix-socket Worldserver QA\n\n".encode("utf-8")
PREFIX = ("## R72 — read-only retail evidence\n\n"
          "The read-only report checks receipt consistency and the R70 preparation policy; it does not re-verify all client contents or establish gameplay compatibility. See [R72 evidence](R72-RETAIL-BUILD-EVIDENCE.md).\n\n").encode("utf-8")


def pinned_baseline(name):
    if name not in ("RELEASE-NOTES.md", "ROADMAP.md"):
        raise ValueError("unapproved baseline document")
    # No working-tree fallback, no CRLF normalisation, no network and no
    # dynamic reference to a potentially modified or synthetic merge HEAD.
    return subprocess.check_output(
        ["git", "show", PRE_R72 + ":docs/" + name], cwd=ROOT, timeout=15
    )


def assert_preserved_r72_and_baseline(current, baseline):
    protected = PREFIX + baseline
    if not current.startswith(R143_HEADER):
        raise AssertionError("the new engineering release section must be first")
    if not current.endswith(protected):
        raise AssertionError("R72 section or pre-R72 original history bytes changed")
    if len(current) <= len(R143_HEADER) + len(protected):
        raise AssertionError("the new source-only engineering update is missing")


class DocumentationPreservation(unittest.TestCase):
    def test_exact_pinned_pre_r72_sha_still_parent_of_r72_commit(self):
        parent = subprocess.check_output(
            ["git", "rev-parse", "fc3d13743526e76277452639311ef91e13459fea^"],
            cwd=ROOT, timeout=15
        ).decode("ascii").strip()
        self.assertEqual(parent, PRE_R72)

    def test_baseline_bytes_follow_r72_section(self):
        for name in ("RELEASE-NOTES.md", "ROADMAP.md"):
            with self.subTest(name=name):
                # Git's committed blobs are the immutable source of truth.
                # Windows may CRLF-normalize the working tree; compare the
                # canonical Git content, not host-specific raw checkout bytes.
                repo_path = "docs/" + name
                current = subprocess.check_output(
                    ["git", "show", "HEAD:" + repo_path], cwd=ROOT, timeout=15
                )
                baseline = pinned_baseline(name)
                assert_preserved_r72_and_baseline(current, baseline)
                # Validate checkout against its committed blob using the Git
                # clean/EOL filter, while rejecting any unauthorized edit.
                normalized_hash = subprocess.check_output(
                    ["git", "hash-object", "--path", repo_path, "--", repo_path],
                    cwd=ROOT, timeout=15
                ).decode("ascii").strip()
                committed_hash = subprocess.check_output(
                    ["git", "rev-parse", "HEAD:" + repo_path],
                    cwd=ROOT, timeout=15
                ).decode("ascii").strip()
                self.assertEqual(normalized_hash, committed_hash)

    def test_mutated_r72_header_refused(self):
        base = b"original\n"
        good = R143_HEADER + b"new truthful notes\n\n" + PREFIX + base
        assert_preserved_r72_and_baseline(good, base)
        broken = good.replace(b"## R72", b"## R73")
        with self.assertRaisesRegex(AssertionError, "history bytes changed"):
            assert_preserved_r72_and_baseline(broken, base)

    def test_one_historical_byte_changed_refused(self):
        base = b"old facts\n"
        current = R143_HEADER + b"new facts\n\n" + PREFIX + base
        with self.assertRaisesRegex(AssertionError, "history bytes changed"):
            assert_preserved_r72_and_baseline(current[:-1] + b"X", base)

    def test_new_section_wrong_order_refused(self):
        base = b"previous content\n"
        bad = PREFIX + base + R143_HEADER + b"wrong position\n"
        with self.assertRaisesRegex(AssertionError, "must be first"):
            assert_preserved_r72_and_baseline(bad, base)

    def test_no_unknown_document_baseline(self):
        with self.assertRaises(ValueError):
            pinned_baseline("../../private-token")

    def test_missing_pinned_git_revision_refused(self):
        with self.assertRaises(subprocess.CalledProcessError):
            subprocess.check_output(
                ["git", "show", "0000000000000000000000000000000000000000:docs/ROADMAP.md"],
                cwd=ROOT, timeout=15, stderr=subprocess.DEVNULL
            )


if __name__ == "__main__":
    unittest.main()
