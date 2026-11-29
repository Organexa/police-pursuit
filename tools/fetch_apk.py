"""Download a commit's CI test APK (android-check's debug-apk artifact) and optionally run the device autotest on it.

    python tools/fetch_apk.py                 # the current commit
    python tools/fetch_apk.py ec14f3c --autotest
    python tools/fetch_apk.py <sha> --out D:/apks

Needs the GitHub CLI signed in (`gh auth login`). Saves to <out>/<short sha>/ (default C:/PolicePursuit-APKs):
debug-apk.zip, PolicePursuit.apk, and with --autotest the autotest results in autotest/. The zip's SHA-256 is
checked against the digest GitHub recorded for the artifact.
"""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import zipfile
from pathlib import Path

WORKFLOW = "android-check.yml"
ARTIFACT = "debug-apk"
GH = shutil.which("gh") or str(Path(os.environ.get("LOCALAPPDATA", "")) / "Programs" / "gh" / "bin" / "gh.exe")
ROOT = Path(__file__).resolve().parent.parent


def gh(*args, binary=False):
    r = subprocess.run([GH, *args], capture_output=True, cwd=ROOT)
    if r.returncode != 0:
        raise RuntimeError(f"gh {' '.join(args)}: {r.stderr.decode(errors='replace').strip()}")
    return r.stdout if binary else r.stdout.decode(errors="replace")


def main() -> int:
    p = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    p.add_argument("commit", nargs="?", default="HEAD")
    p.add_argument("--out", type=Path, default=Path("C:/PolicePursuit-APKs"))
    p.add_argument("--autotest", action="store_true", help="run tools/android_autotest.py on the APK afterwards")
    a = p.parse_args()

    sha = subprocess.run(["git", "rev-parse", a.commit], capture_output=True, text=True, cwd=ROOT).stdout.strip()
    if not sha:
        print(f"Unknown commit: {a.commit}", file=sys.stderr)
        return 2
    runs = json.loads(gh("run", "list", "--workflow", WORKFLOW, "--commit", sha, "--limit", "1",
                         "--json", "databaseId,status,conclusion"))
    if not runs:
        print(f"No {WORKFLOW} run for {sha[:7]} (pushed?)", file=sys.stderr)
        return 1
    run = runs[0]
    if run["status"] != "completed" or run["conclusion"] != "success":
        print(f"{WORKFLOW} for {sha[:7]}: {run['status']} {run['conclusion'] or ''}".rstrip(), file=sys.stderr)
        return 1
    arts = json.loads(gh("api", f"repos/{{owner}}/{{repo}}/actions/runs/{run['databaseId']}/artifacts"))["artifacts"]
    art = next((x for x in arts if x["name"] == ARTIFACT and not x["expired"]), None)
    if art is None:
        print(f"Run {run['databaseId']} has no {ARTIFACT} artifact (expired?)", file=sys.stderr)
        return 1

    dest = a.out / sha[:7]
    dest.mkdir(parents=True, exist_ok=True)
    zip_path = dest / "debug-apk.zip"
    data = gh("api", f"repos/{{owner}}/{{repo}}/actions/artifacts/{art['id']}/zip", binary=True)
    got = "sha256:" + hashlib.sha256(data).hexdigest()
    if art.get("digest") and art["digest"] != got:
        print(f"Checksum mismatch: GitHub says {art['digest']}, downloaded {got}", file=sys.stderr)
        return 1
    zip_path.write_bytes(data)
    with zipfile.ZipFile(zip_path) as z:
        apks = [n for n in z.namelist() if n.endswith(".apk") and "/" not in n and "\\" not in n]
        if len(apks) != 1:
            print(f"Expected one APK in the artifact, found {apks}", file=sys.stderr)
            return 1
        (dest / "PolicePursuit.apk").write_bytes(z.read(apks[0]))
    print(f"{sha[:7]}: {dest / 'PolicePursuit.apk'} ({got if art.get('digest') else 'no digest from GitHub'})")

    if a.autotest:
        return subprocess.run([sys.executable, str(ROOT / "tools" / "android_autotest.py"),
                               str(dest / "PolicePursuit.apk"), "--out", str(dest / "autotest")], cwd=ROOT).returncode
    return 0


if __name__ == "__main__":
    sys.exit(main())
