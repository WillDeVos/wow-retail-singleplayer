"""Synthetic 7z listing safety tests: no archive downloads or extracted content."""
import unittest
from tools.inspect_tdb_7z_listing import inspect_text, ListingError

HEADER = "7-Zip (x64) 26.00\nPath = /tmp/archive.7z\nType = 7z\nPhysical Size = 30\n----------\n"
def entry(path, size=500, folder="-"):
    return f"\nPath = {path}\nSize = {size}\nFolder = {folder}\n"

class TDBListingSafetyTests(unittest.TestCase):
    def test_hosted_owner_only_archive_workflow_forbids_extraction_and_publishing(self):
        from pathlib import Path
        root=Path(__file__).resolve().parents[1]
        w=(root/".github/workflows/official-master-tdb-archive-qa.yml").read_text()
        self.assertIn("github.actor == 'WillDeVos'",w)
        self.assertIn("github.ref == 'refs/heads/main'",w)
        self.assertIn("runs-on: ubuntu-26.04",w)
        self.assertIn("python3 tools/verify_tdb_archive.py --release-json",w)
        self.assertIn("python3 tools/inspect_tdb_7z_listing.py --listing",w)
        self.assertIn("7z l -slt",w)
        self.assertIn("7z t -bd",w)
        self.assertNotIn("7z x",w)
        self.assertNotIn("7z e",w)
        self.assertNotIn("upload-artifact",w)
        self.assertNotIn("mysql ",w)
        self.assertNotIn("worldserver --",w)

    def test_reads_world_and_hotfix_names_without_content(self):
        result=inspect_text(HEADER+entry("TDB_full_world_1210.sql")+entry("hotfixes.sql"))
        self.assertEqual(result["archive_entry_count"],2)
        self.assertEqual(result["sql_entry_count"],2)
        self.assertTrue(result["has_world_named_sql"])
        self.assertTrue(result["has_hotfix_named_sql"])
        self.assertFalse(result["archive_extracted"])
        self.assertFalse(result["sql_executed"])

    def test_unknown_database_sql_filename_is_not_guessed(self):
        result=inspect_text(HEADER+entry("TDB_full_1210.sql"))
        self.assertFalse(result["has_world_named_sql"])
        self.assertFalse(result["has_hotfix_named_sql"])
        self.assertEqual(result["sql_entry_count"],1)

    def test_rejects_traversal_and_unsafe_names(self):
        for path in ("../escape.sql","root/../escape.sql","/tmp/leak.sql","C:/temp/file.sql",
                     "root\\escape.sql","root//file.sql"):
            with self.subTest(path=path),self.assertRaises(ListingError):
                inspect_text(HEADER+entry(path))

    def test_rejects_duplicate_case_insensitive_filenames(self):
        with self.assertRaisesRegex(ListingError,"DUPLICATE_ARCHIVE_ENTRY"):
            inspect_text(HEADER+entry("world.sql")+entry("WORLD.SQL"))

    def test_rejects_non_7z_or_missing_sql(self):
        with self.assertRaises(ListingError):
            inspect_text("random stuff")
        with self.assertRaisesRegex(ListingError,"MISSING_OR_EXCESSIVE_SQL"):
            inspect_text(HEADER+entry("readme.txt"))

    def test_rejects_excessive_expansion(self):
        with self.assertRaisesRegex(ListingError,"UNREASONABLE_ARCHIVE_EXPANSION"):
            inspect_text(HEADER+entry("world.sql",16_000_000_001))

    def test_rejects_duplicate_fields(self):
        with self.assertRaisesRegex(ListingError,"DUPLICATE_7Z_ENTRY_FIELD"):
            inspect_text(HEADER+"\nPath = world.sql\nPath = other.sql\nSize = 3\n")

if __name__ == "__main__":
    unittest.main()
