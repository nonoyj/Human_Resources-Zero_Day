#!/usr/bin/env python3
"""Regression for BUG-262: a fresh install inside a parent Git repo must not clean itself away.

Builds a tiny valid bundle and a disposable parent repository, runs the real Apply-Bundle.ps1 with
-Reinstall against a new child folder, and checks that the target survives, adopts bundle history,
and matches the bundle manifest. All files are confined to a TemporaryDirectory.
"""
import hashlib
import glob
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
APPLY = os.path.join(ROOT, "scripts", "Apply-Bundle.ps1")


def find_powershell():
    for name in (os.environ.get("PWSH"), "pwsh", "powershell", "powershell.exe"):
        if name:
            found = shutil.which(name) or (name if os.path.isfile(name) else None)
            if found:
                return found
    return None


def run(args, cwd=None, check=True):
    proc = subprocess.run(args, cwd=cwd, text=True, capture_output=True, timeout=180)
    if check and proc.returncode:
        raise RuntimeError("command failed (%d): %r\n%s%s" %
                           (proc.returncode, args, proc.stdout, proc.stderr))
    return proc


def git(*args, cwd=None):
    return run(["git", *args], cwd=cwd).stdout.strip()


def main():
    ps = find_powershell()
    if not ps:
        print("FAIL: PowerShell is not available; fresh-install regression did not run")
        return 1
    if not shutil.which("git"):
        print("FAIL: git is not available; fresh-install regression did not run")
        return 1

    with tempfile.TemporaryDirectory(prefix="hr0d-bug262-") as temp:
        parent = os.path.join(temp, "parent-repo")
        downloads = os.path.join(parent, "Downloads")
        target = os.path.join(downloads, "Fresh-Test-Copy")
        source = os.path.join(temp, "bundle-history")
        os.makedirs(downloads)
        os.makedirs(source)

        # Parent HEAD makes Git's upward repository discovery realistic; a committed sentinel proves
        # the apply does not reset or clean the ancestor repository while working in the fresh child.
        run(["git", "init", "-b", "main", parent])
        sentinel = os.path.join(parent, "sentinel.txt")
        with open(sentinel, "w", encoding="utf-8") as fh:
            fh.write("parent must remain unchanged\n")
        run(["git", "-C", parent, "add", "sentinel.txt"])
        run(["git", "-C", parent, "-c", "user.name=BUG-262 test", "-c",
             "user.email=bug262@example.invalid", "commit", "-m", "parent sentinel"])
        parent_head = git("-C", parent, "rev-parse", "HEAD")

        # The bundle's own history is a real Git bundle with one branch and one committed file.
        with open(os.path.join(source, "README.md"), "w", encoding="utf-8") as fh:
            fh.write("BUG-262 tiny bundle fixture\n")
        run(["git", "init", "-b", "main", source])
        run(["git", "-C", source, "add", "README.md"])
        run(["git", "-C", source, "-c", "user.name=BUG-262 test", "-c",
             "user.email=bug262@example.invalid", "commit", "-m", "fixture"])
        history = os.path.join(temp, "history.bundle")
        run(["git", "-C", source, "bundle", "create", history, "main"])

        project_readme = b"BUG-262 tiny bundle fixture\n"
        apply_bytes = open(APPLY, "rb").read()
        entries = {
            "README.md": project_readme,
            "Apply-Bundle.ps1": apply_bytes,
        }
        manifest = "".join("%s  %s\n" % (hashlib.sha256(data).hexdigest(), name)
                           for name, data in entries.items()).encode("ascii")
        archive = os.path.join(temp, "fixture.zip")
        with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED) as zf:
            zf.write(history, "history.bundle")
            zf.writestr("history.branch", "main")
            zf.writestr("HR-ZeroDay/bundle-manifest.sha256", manifest)
            for name, data in entries.items():
                zf.writestr("HR-ZeroDay/" + name, data)

        proc = run([ps, "-NoLogo", "-NoProfile", "-NonInteractive", "-File", APPLY,
                    "-BundlePath", archive, "-WorkingCopy", target, "-Reinstall"],
                   cwd=temp, check=False)
        output = proc.stdout + proc.stderr
        if proc.returncode:
            print("FAIL: real Apply-Bundle returned %d\n%s" % (proc.returncode, output))
            return 1
        expected_lines = (
            "skipped reset/clean",
            "history adopted: main at",
            "file(s) match the bundle's manifest exactly",
        )
        missing = [line for line in expected_lines if line not in output]
        if missing:
            print("FAIL: apply returned 0 but omitted required evidence %r\n%s" % (missing, output))
            return 1
        if not os.path.isdir(target):
            print("FAIL: apply removed the fresh target\n%s" % output)
            return 1
        if not os.path.isfile(os.path.join(target, "README.md")):
            print("FAIL: project README did not land in the fresh target\n%s" % output)
            return 1
        if not os.path.isfile(sentinel) or git("-C", parent, "rev-parse", "HEAD") != parent_head:
            print("FAIL: ancestor repository changed during the fresh install\n%s" % output)
            return 1


        # The guard must still reset a real working copy that owns its own .git.
        existing = os.path.join(parent, "Existing-Test-Copy")
        os.makedirs(existing)
        run(["git", "init", "-b", "main", existing])
        with open(os.path.join(existing, "old.txt"), "w", encoding="utf-8") as fh:
            fh.write("old checkout\n")
        run(["git", "-C", existing, "add", "old.txt"])
        run(["git", "-C", existing, "-c", "user.name=BUG-262 test", "-c",
             "user.email=bug262@example.invalid", "commit", "-m", "existing checkout"])
        # The same guard that would run on the player's original project must preserve BOTH a tracked edit
        # and untracked Unity/user files before the installer resets/cleans or adopts another history.
        tracked_edit = os.path.join(existing, "old.txt")
        with open(tracked_edit, "w", encoding="utf-8") as fh:
            fh.write("local tracked edit\n")
        junk = os.path.join(existing, "discard-me.txt")
        with open(junk, "w", encoding="utf-8") as fh:
            fh.write("untracked local asset/meta\n")
        proc = run([ps, "-NoLogo", "-NoProfile", "-NonInteractive", "-File", APPLY,
                    "-BundlePath", archive, "-WorkingCopy", existing, "-Reinstall"],
                   cwd=temp, check=False)
        existing_output = proc.stdout + proc.stderr
        if proc.returncode:
            print("FAIL: existing-repository Apply-Bundle returned %d\n%s" %
                  (proc.returncode, existing_output))
            return 1
        expected_existing = ("verified pre-apply snapshot:", "working copy reset to HEAD (",
                             "history adopted: main at", "file(s) match the bundle's manifest exactly")
        missing = [line for line in expected_existing if line not in existing_output]
        snapshots = glob.glob(existing + ".preapply-*")
        saved_junk = os.path.join(snapshots[0], "snapshot", "discard-me.txt") if len(snapshots) == 1 else ""
        saved_edit = os.path.join(snapshots[0], "snapshot", "old.txt") if len(snapshots) == 1 else ""
        saved_git = os.path.join(snapshots[0], "snapshot", ".git") if len(snapshots) == 1 else ""
        backup_ok = (len(snapshots) == 1 and os.path.isfile(saved_junk) and
                     open(saved_junk, encoding="utf-8").read() == "untracked local asset/meta\n" and
                     os.path.isfile(saved_edit) and
                     open(saved_edit, encoding="utf-8").read() == "local tracked edit\n" and
                     os.path.exists(saved_git))
        if missing or os.path.exists(junk) or not backup_ok:
            print("FAIL: existing repo did not reset only after preserving a verified snapshot; missing=%r backup_ok=%s junk_remains=%s\n%s" %
                  (missing, backup_ok, os.path.exists(junk), existing_output))
            return 1

    print("PASS: fresh -Reinstall under an ancestor Git repo preserves the target and parent HEAD; existing-repo apply creates a SHA-256-verified sibling snapshot of .git, tracked edits, and untracked files before reset, then adopts bundle history and verifies the manifest")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as exc:
        print("FAIL: fresh-install regression error: %s" % exc)
        sys.exit(1)
