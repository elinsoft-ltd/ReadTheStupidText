"""Slice 644: fixture test for testflight-state.py (no network, no App Store Connect key).

    python -I tools/crashes/testflight-state.test.py
"""
import contextlib
import importlib.util
import io
import os
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("testflight_state", os.path.join(HERE, "testflight-state.py"))
tf = importlib.util.module_from_spec(spec)
spec.loader.exec_module(tf)

BUILDS = {
    "data": [
        {"id": "b2", "attributes": {"version": "20261214.123239", "uploadedDate": "2026-12-14T04:50:39-08:00", "processingState": "VALID", "expired": False},
         "relationships": {"preReleaseVersion": {"data": {"type": "preReleaseVersions", "id": "p2"}}, "buildBetaDetail": {"data": {"type": "buildBetaDetails", "id": "d2"}}}},
        {"id": "b1", "attributes": {"version": "20261213.155222", "uploadedDate": "2026-12-13T08:00:18-08:00", "processingState": "VALID", "expired": True},
         "relationships": {"preReleaseVersion": {"data": {"type": "preReleaseVersions", "id": "p1"}}, "buildBetaDetail": {"data": None}}},
    ],
    "included": [
        {"type": "preReleaseVersions", "id": "p2", "attributes": {"version": "1.139.8"}},
        {"type": "preReleaseVersions", "id": "p1", "attributes": {"version": "1.139.6"}},
        {"type": "buildBetaDetails", "id": "d2", "attributes": {"internalBuildState": "IN_BETA_TESTING", "externalBuildState": "READY_FOR_BETA_SUBMISSION"}},
    ],
}

GROUP_BUILDS = {"data": [{"attributes": {"version": "100", "uploadedDate": "2026-12-01T00:00:00Z"}}, {"attributes": {"version": "104", "uploadedDate": "2026-12-04T00:00:00Z"}},
                         {"attributes": {"version": "102", "uploadedDate": "2026-12-02T00:00:00Z"}}, {"attributes": {"version": "103", "uploadedDate": "2026-12-03T00:00:00Z"}}]}

VERSIONS = {
    "data": [
        {"id": "v1", "attributes": {"versionString": "1.137.3", "appStoreState": "READY_FOR_SALE", "createdDate": "2026-12-02T12:52:04-08:00"}, "relationships": {"build": {"data": {"type": "builds", "id": "b9"}}}},
        {"id": "v2", "attributes": {"versionString": "1.140.0", "appStoreState": "PREPARE_FOR_SUBMISSION", "createdDate": "2026-12-14T00:00:00Z"}, "relationships": {"build": {"data": None}}},
    ],
    "included": [{"type": "builds", "id": "b9", "attributes": {"version": "20261205.204816"}}],
}


class BuildRows(unittest.TestCase):
    def test_version_build_and_beta_state_are_joined(self):
        rows = tf.build_rows(BUILDS)
        self.assertEqual(rows[0]["version"], "1.139.8")
        self.assertEqual(rows[0]["build"], "20261214.123239")
        self.assertEqual((rows[0]["internal"], rows[0]["external"]), ("IN_BETA_TESTING", "READY_FOR_BETA_SUBMISSION"))

    def test_missing_beta_detail_and_expired_are_kept(self):
        row = tf.build_rows(BUILDS)[1]
        self.assertTrue(row["expired"])
        self.assertIsNone(row["internal"])
        self.assertIn("EXPIRED", tf.format_build(row))

    def test_line_names_every_field(self):
        line = tf.format_build(tf.build_rows(BUILDS)[0])
        for part in ("1.139.8", "20261214.123239", "2026-12-14T04:50:39-08:00", "VALID", "internal IN_BETA_TESTING", "external READY_FOR_BETA_SUBMISSION"):
            self.assertIn(part, line)


class Groups(unittest.TestCase):
    def test_newest_three_builds_by_upload_time(self):
        self.assertEqual(tf.newest_build_numbers(GROUP_BUILDS), ["104", "103", "102"])

    def test_tester_count_prefers_paging_total(self):
        self.assertEqual(tf.tester_count({"data": [{}], "meta": {"paging": {"total": 10, "limit": 1}}}), 10)
        self.assertEqual(tf.tester_count({"data": [{}, {}]}), 2)

    def test_group_line(self):
        self.assertEqual(tf.format_group("Group A", True, 2, ["3", "2"]), "Group A  internal  testers 2  newest builds 3, 2")
        self.assertIn("external", tf.format_group("Group B", False, 10, []))
        self.assertIn("none", tf.format_group("Group B", False, 10, []))


class Versions(unittest.TestCase):
    def test_state_and_build_with_and_without_a_build(self):
        rows = tf.version_rows(VERSIONS)
        self.assertEqual((rows[0]["version"], rows[0]["state"], rows[0]["build"]), ("1.137.3", "READY_FOR_SALE", "20261205.204816"))
        self.assertIsNone(rows[1]["build"])
        self.assertIn("build none", tf.format_version(rows[1]))


class FakeAsc:
    """Answers by path; records every call so the test can see what was saved."""
    def __init__(self, answers):
        self.answers, self.calls = answers, []

    def get(self, path, params=None, save_as=None):
        self.calls.append((path, params, save_as))
        return self.answers.get(path, (200, {"data": []}))


GROUPS = {"data": [{"id": "g1", "attributes": {"name": "Family", "isInternalGroup": False}}]}


def run_groups(asc):
    tf.FAILURES.clear()
    out, err = io.StringIO(), io.StringIO()
    with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
        tf.print_groups(asc, "app1")
    return out.getvalue()


class Failures(unittest.TestCase):
    def test_testers_call_is_not_saved_and_asks_for_no_names(self):
        asc = FakeAsc({"/v1/apps/app1/betaGroups": (200, GROUPS), "/v1/betaGroups/g1/betaTesters": (200, {"data": [], "meta": {"paging": {"total": 7}}})})
        out = run_groups(asc)
        call = [c for c in asc.calls if c[0].endswith("/betaTesters")][0]
        self.assertIsNone(call[2])
        self.assertEqual(call[1]["fields[betaTesters]"], "state")
        self.assertIn("testers 7", out)

    def test_a_failed_group_builds_call_is_not_run_not_none(self):
        asc = FakeAsc({"/v1/apps/app1/betaGroups": (200, GROUPS), "/v1/betaGroups/g1/builds": (429, {})})
        out = run_groups(asc)
        self.assertIn("NOT RUN: beta group Family", out)
        self.assertNotIn("newest builds none", out)
        self.assertEqual(tf.FAILURES, ["/v1/betaGroups/g1/builds"])

    def test_a_failed_groups_list_is_not_run(self):
        out = run_groups(FakeAsc({"/v1/apps/app1/betaGroups": (401, {})}))
        self.assertIn("NOT RUN: beta groups", out)

    def test_missing_internal_flag_is_not_called_external(self):
        groups = {"data": [{"id": "g1", "attributes": {"name": "Family"}}]}
        out = run_groups(FakeAsc({"/v1/apps/app1/betaGroups": (200, groups)}))
        self.assertIn("NOT RUN", out)
        self.assertNotIn("external", out)

    def test_default_out_is_under_the_worktree_tmp(self):
        self.assertTrue(tf.DEFAULT_OUT.endswith(os.path.join("tmp", "testflight-state")))
        self.assertTrue(tf.DEFAULT_OUT.startswith(os.path.dirname(os.path.dirname(HERE))))


class Defaults(unittest.TestCase):
    def test_dino_is_the_default_app(self):
        self.assertEqual(tf.DINO_APP_ID, "6825053435")
        self.assertEqual(tf.DEFAULT_BUILDS, 5)


if __name__ == "__main__":
    unittest.main(verbosity=1)
