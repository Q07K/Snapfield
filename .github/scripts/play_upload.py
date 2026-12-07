"""Upload a release aab to a Google Play track.

Called by release.yml's publish-play job on v* tag builds. Uses only Google's
own client libraries (google-api-python-client, google-auth), so the service
account key is read by nothing but Google code.

Skips the upload when android/ has not changed since the version Play already
has on the track: exe- or linux-only releases do not bump the Play app. The
comparison is against Play's current release, not the previous git tag, so a
failed or skipped upload is picked up by the next tag.

Safe to re-run: a bundle whose versionCode Play already holds is not uploaded
again; the track is just pointed at it.

Environment:
  PLAY_SERVICE_ACCOUNT_JSON  service account key (JSON text). Required.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import subprocess
import sys

NOTES_LIMIT = 500  # Play's per-language limit for "what's new"
SCOPE = "https://www.googleapis.com/auth/androidpublisher"


def log(msg: str) -> None:
    print(msg, flush=True)


def read_notes(path: str | None) -> str | None:
    """Release notes for Play, cut at a line boundary to fit the limit."""
    if not path or not os.path.isfile(path):
        return None
    with open(path, encoding="utf-8") as f:
        lines = [ln.rstrip() for ln in f if ln.strip()]
    text = ""
    for ln in lines:
        candidate = f"{text}\n{ln}" if text else ln
        if len(candidate) > NOTES_LIMIT:
            break
        text = candidate
    return text or None


def version_of_release(release: dict) -> str | None:
    """X.Y.Z from a track release's name ("v0.17.5", "74 (0.17.4)", ...)."""
    m = re.search(r"(\d+\.\d+\.\d+)", release.get("name", ""))
    return m.group(1) if m else None


def android_changed_since(tag: str, head: str = "HEAD") -> bool:
    """True when android/ differs between tag and head, or tag is unknown."""
    known = subprocess.run(
        ["git", "rev-parse", "--verify", "--quiet", f"refs/tags/{tag}"],
        capture_output=True,
    )
    if known.returncode != 0:
        log(f"Tag {tag} not found locally - uploading to be safe.")
        return True
    diff = subprocess.run(["git", "diff", "--quiet", tag, head, "--", "android/"])
    return diff.returncode != 0


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--aab", required=True)
    ap.add_argument("--package", required=True)
    ap.add_argument("--track", default="alpha")
    ap.add_argument("--version-code", type=int, required=True)
    ap.add_argument("--tag", required=True, help="release tag, e.g. v0.17.5")
    ap.add_argument("--notes", help="release notes file (ko-KR)")
    ap.add_argument("--check-only", action="store_true",
                    help="decide and print, change nothing on Play")
    args = ap.parse_args()

    key = os.environ.get("PLAY_SERVICE_ACCOUNT_JSON", "").strip()
    if not key:
        log("::error::PLAY_SERVICE_ACCOUNT_JSON is empty")
        return 1

    # Imported here so --help works without the libraries installed.
    from google.oauth2 import service_account
    from googleapiclient.discovery import build
    from googleapiclient.http import MediaFileUpload

    creds = service_account.Credentials.from_service_account_info(
        json.loads(key), scopes=[SCOPE])
    api = build("androidpublisher", "v3", credentials=creds, cache_discovery=False)
    edits = api.edits()
    pkg = args.package

    edit_id = edits.insert(packageName=pkg, body={}).execute()["id"]
    committed = False
    try:
        track = edits.tracks().get(
            packageName=pkg, editId=edit_id, track=args.track).execute()
        releases = track.get("releases", [])
        codes = [int(c) for r in releases for c in r.get("versionCodes", [])]
        on_play = max(codes) if codes else None
        if on_play is not None and on_play >= args.version_code:
            log(f"Play {args.track} already has versionCode {on_play} >= "
                f"{args.version_code} - nothing to do.")
            return 0

        current = next((r for r in releases
                        if str(on_play) in r.get("versionCodes", [])), None)
        play_version = version_of_release(current) if current else None
        if play_version:
            prev_tag = f"v{play_version}"
            if not android_changed_since(prev_tag):
                log(f"android/ unchanged since {prev_tag} (on Play {args.track}) "
                    "- not uploading.")
                return 0
            log(f"android/ changed since {prev_tag} (on Play {args.track}).")
        else:
            log(f"Could not tell which version Play {args.track} has - uploading.")

        notes = read_notes(args.notes)
        if args.check_only:
            log(f"[check-only] would upload {args.aab} as versionCode "
                f"{args.version_code} to {args.track}; notes: "
                f"{len(notes) if notes else 0} chars")
            return 0

        bundles = edits.bundles().list(packageName=pkg, editId=edit_id).execute()
        held = {b["versionCode"] for b in bundles.get("bundles", [])}
        if args.version_code in held:
            log(f"versionCode {args.version_code} already uploaded - reusing it.")
        else:
            media = MediaFileUpload(args.aab, mimetype="application/octet-stream",
                                    resumable=True)
            up = edits.bundles().upload(
                packageName=pkg, editId=edit_id, media_body=media).execute()
            if up["versionCode"] != args.version_code:
                log(f"::error::uploaded bundle has versionCode {up['versionCode']}, "
                    f"expected {args.version_code}")
                return 1
            log(f"Uploaded versionCode {up['versionCode']}.")

        release = {
            "name": args.tag,
            "versionCodes": [str(args.version_code)],
            "status": "completed",
        }
        if notes:
            release["releaseNotes"] = [{"language": "ko-KR", "text": notes}]
        edits.tracks().update(
            packageName=pkg, editId=edit_id, track=args.track,
            body={"track": args.track, "releases": [release]}).execute()
        edits.commit(packageName=pkg, editId=edit_id).execute()
        committed = True
        log(f"Committed: {args.tag} (versionCode {args.version_code}) -> {args.track}. "
            "Play reviews it before testers get it.")
        return 0
    finally:
        if not committed:
            try:
                edits.delete(packageName=pkg, editId=edit_id).execute()
            except Exception as e:  # the edit expires on its own anyway
                log(f"(could not delete edit {edit_id}: {e})")


if __name__ == "__main__":
    sys.exit(main())
