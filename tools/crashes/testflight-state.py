#!/usr/bin/env python
"""Slice 644: which build is where in TestFlight and the App Store, read-only.

    python -I tools/crashes/testflight-state.py [--app dino|rtst] [--builds 5] [--app-id ID] [--out DIR]

Prints, for one app:
  * the newest N builds: version, build number, upload time, processing state, expired, internal and external beta state;
  * each beta group: name, internal or external, tester count and its newest 3 build numbers;
  * the App Store versions: version, state, build.
Only GET calls, through pull-apple.py's AppStoreConnect client (same key lookup, no second auth path). The raw answers are saved as JSON under
--out (default <worktree>/tmp/testflight-state; the betaTesters answer is never saved, it holds names and emails). A failed call prints
`NOT RUN: <section>: ...` in place of rows and the script exits 1. Needs the same packages as pull-apple.py (pyjwt, cryptography, requests); the pure functions
below need none, which is how testflight-state.test.py runs without network.
"""
import argparse
import contextlib
import importlib.util
import os
import sys

DINO_APP_ID = "6825053435"
APP_BUNDLES = {"dino": "uk.sirous.dinoreader", "rtst": "uk.sirous.readthestupidtext"}
DEFAULT_BUILDS = 5
GROUP_BUILDS = 3
PAGE_LIMIT = 200
HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_OUT = os.path.join(os.path.dirname(os.path.dirname(HERE)), "tmp", "testflight-state")


def included_attributes(document):
    return {(item["type"], item["id"]): item.get("attributes", {}) for item in document.get("included", [])}


def related_id(resource, name):
    return ((resource.get("relationships", {}).get(name) or {}).get("data") or {}).get("id")


def build_rows(builds_document):
    """One dict per build, newest first as the API returned them."""
    included = included_attributes(builds_document)
    rows = []
    for build in builds_document.get("data", []):
        attrs = build["attributes"]
        pre = included.get(("preReleaseVersions", related_id(build, "preReleaseVersion")), {})
        detail = included.get(("buildBetaDetails", related_id(build, "buildBetaDetail")), {})
        rows.append({
            "version": pre.get("version"), "build": attrs.get("version"), "uploaded": attrs.get("uploadedDate"),
            "state": attrs.get("processingState"), "expired": bool(attrs.get("expired")),
            "internal": detail.get("internalBuildState"), "external": detail.get("externalBuildState"),
        })
    return rows


def format_build(row):
    return "%s (%s)  uploaded %s  %s%s  internal %s  external %s" % (
        row["version"], row["build"], row["uploaded"], row["state"], "  EXPIRED" if row["expired"] else "", row["internal"], row["external"])


def newest_build_numbers(builds_document, count=GROUP_BUILDS):
    data = sorted(builds_document.get("data", []), key=lambda b: b["attributes"].get("uploadedDate") or "", reverse=True)
    return [b["attributes"].get("version") for b in data[:count]]


def tester_count(testers_document):
    total = (testers_document.get("meta", {}).get("paging", {}) or {}).get("total")
    return total if total is not None else len(testers_document.get("data", []))


def format_group(name, internal, testers, builds):
    return "%s  %s  testers %s  newest builds %s" % (name, "internal" if internal else "external", testers, ", ".join(str(b) for b in builds) or "none")


def version_rows(versions_document):
    included = included_attributes(versions_document)
    rows = []
    for version in versions_document.get("data", []):
        attrs = version["attributes"]
        build = included.get(("builds", related_id(version, "build")), {})
        rows.append({"version": attrs.get("versionString"), "state": attrs.get("appStoreState"), "build": build.get("version"), "created": attrs.get("createdDate")})
    return rows


def format_version(row):
    return "%s  %s  build %s  created %s" % (row["version"], row["state"], row["build"] or "none", row["created"])


def load_client():
    """pull-apple.py has a hyphen in its name, so it is loaded by path."""
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "pull-apple.py")
    spec = importlib.util.spec_from_file_location("pull_apple", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


FAILURES = []


def get_json(asc, path, params, save_as):
    """A GET whose status line goes to stderr, so stdout is only the report. None when the call failed (the failure is remembered)."""
    with contextlib.redirect_stdout(sys.stderr):
        status, document = asc.get(path, params, save_as)
    if status != 200 or not isinstance(document, dict):
        FAILURES.append(path)
        return None
    return document


def not_run(section, path):
    print("  NOT RUN: %s: %s did not answer 200 (see the status line on stderr)" % (section, path))


def resolve_app_id(asc, args):
    if args.app_id:
        return args.app_id
    if args.app == "dino":
        return DINO_APP_ID
    document = get_json(asc, "/v1/apps", {"filter[bundleId]": APP_BUNDLES[args.app]}, "app.json")
    data = (document or {}).get("data", [])
    return data[0]["id"] if data else None


def print_builds(asc, app_id, count):
    params = {"filter[app]": app_id, "sort": "-uploadedDate", "limit": count, "include": "preReleaseVersion,buildBetaDetail",
              "fields[builds]": "version,uploadedDate,processingState,expired,preReleaseVersion,buildBetaDetail",
              "fields[preReleaseVersions]": "version", "fields[buildBetaDetails]": "internalBuildState,externalBuildState"}
    print("== newest %d builds" % count)
    document = get_json(asc, "/v1/builds", params, "builds.json")
    if document is None:
        return not_run("builds", "/v1/builds")
    for row in build_rows(document):
        print("  " + format_build(row))


def group_tester_count(asc, group_id):
    """The tester total only: state is the one field asked for, and the answer is never saved (the full answer holds names and emails)."""
    path = "/v1/betaGroups/%s/betaTesters" % group_id
    document = get_json(asc, path, {"limit": 1, "fields[betaTesters]": "state"}, None)
    return None if document is None else tester_count(document)


def print_group(asc, group):
    group_id = group["id"]
    path = "/v1/betaGroups/%s/builds" % group_id
    builds = get_json(asc, path, {"limit": PAGE_LIMIT, "fields[builds]": "version,uploadedDate"}, "group_builds_%s.json" % group_id)
    testers = group_tester_count(asc, group_id)
    name = group["attributes"].get("name")
    if builds is None or testers is None or "isInternalGroup" not in group["attributes"]:
        return not_run("beta group " + str(name), path)
    print("  " + format_group(name, group["attributes"]["isInternalGroup"], testers, newest_build_numbers(builds)))


def print_groups(asc, app_id):
    print("== beta groups")
    groups = get_json(asc, "/v1/apps/%s/betaGroups" % app_id, {"limit": PAGE_LIMIT}, "groups.json")
    if groups is None:
        return not_run("beta groups", "/v1/apps/%s/betaGroups" % app_id)
    for group in groups.get("data", []):
        print_group(asc, group)


def print_versions(asc, app_id):
    print("== App Store versions")
    params = {"limit": 5, "filter[platform]": "IOS", "include": "build", "fields[builds]": "version",
              "fields[appStoreVersions]": "versionString,appStoreState,createdDate,build"}   # no copyright field: it holds the owner's name
    document = get_json(asc, "/v1/apps/%s/appStoreVersions" % app_id, params, "versions.json")
    if document is None:
        return not_run("App Store versions", "/v1/apps/%s/appStoreVersions" % app_id)
    for row in version_rows(document):
        print("  " + format_version(row))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--app", choices=sorted(APP_BUNDLES), default="dino")
    parser.add_argument("--builds", type=int, default=DEFAULT_BUILDS)
    parser.add_argument("--app-id", help="override the app id")
    parser.add_argument("--out", default=DEFAULT_OUT)
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    asc = load_client().AppStoreConnect(args.out)
    app_id = resolve_app_id(asc, args)
    if not app_id:
        sys.exit("NOT RUN: app %s not found in App Store Connect" % args.app)
    print("app %s (id %s)" % (args.app, app_id))
    print_builds(asc, app_id, args.builds)
    print_groups(asc, app_id)
    print_versions(asc, app_id)
    print("raw answers saved in %s" % args.out)
    if FAILURES:
        print("NOT RUN: %d call(s) failed: %s" % (len(FAILURES), ", ".join(FAILURES)))
        sys.exit(1)


if __name__ == "__main__":
    main()
