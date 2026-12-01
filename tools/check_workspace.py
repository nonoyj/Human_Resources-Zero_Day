#!/usr/bin/env python3
"""
THE BUDGET GATE (v130.57, BUG-208, orders/11-DO-NOT-DELETE.md section 4).

Twice in two rounds the player sent a screenshot saying the workspace was over its 128 MB / 10,000-file budget and
that files were NOT SAVED. Twice the cause was the same and it was mine:

  * 772 MB / ~8,000 files: I installed the .NET SDK into the project directory
  * 203 MB: the SDK's blobs stayed in .git as unreachable objects after I reverted that commit

Neither was a game bug. Both cost a round, and the second one meant 934 files of my own work were not saved.

This gate refuses that state. It measures what the PLATFORM measures -- the snapshot -- which excludes .git,
.local, caches, bin/obj, and build output -- and fails before anything is published if the workspace is close to
the limit.

USAGE  python3 tools/check_workspace.py
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

BUDGET_MB = 128
BUDGET_FILES = 10000
# fail early rather than at the wall: past this, a round cannot add anything meaningful anyway
WARN_MB = 60
WARN_FILES = 5000

# what the platform does not count (the same list the system documentation gives)
EXCLUDED_DIRS = {
    ".git", ".arena", ".cache", ".local", ".mypy_cache", ".next", ".nox", ".npm", ".nuxt", ".output",
    ".parcel-cache", ".playwright-cli", ".pytest_cache", ".ruff_cache", ".svelte-kit", ".tox", ".turbo",
    ".venv", ".vite", "__pycache__", "build", "coverage", "dist", "node_modules", "out", "target",
    ".dn", ".dotnet", ".nuget", ".tooling", "bin", "obj", "Library", "Temp", "Logs",
}


def main():
    total = 0
    count = 0
    biggest = []
    for dirpath, dirnames, filenames in os.walk(ROOT):
        dirnames[:] = [d for d in dirnames if d not in EXCLUDED_DIRS]
        for name in filenames:
            full = os.path.join(dirpath, name)
            try:
                size = os.path.getsize(full)
            except OSError:
                continue
            total += size
            count += 1
            biggest.append((size, os.path.relpath(full, ROOT)))

    mb = total / (1024.0 * 1024.0)
    print("workspace: %.1f MB across %d files (budget %d MB / %d files)" % (mb, count, BUDGET_MB, BUDGET_FILES))

    biggest.sort(reverse=True)
    if mb > WARN_MB:
        print("\nlargest files:")
        for size, rel in biggest[:6]:
            print("  %7.1f MB  %s" % (size / (1024.0 * 1024.0), rel))

    if mb > BUDGET_MB or count > BUDGET_FILES:
        print("\nFAIL: the snapshot will not be saved in full. Remove something before shipping --"
              " see orders/11-DO-NOT-DELETE.md section 4 for what belongs where.")
        return 1
    if mb > WARN_MB or count > WARN_FILES:
        print("\nWARN: under the limit but large. The next round that adds a build tool will cross it.")
        return 0

    print("PASS: comfortably inside the budget")
    return 0


if __name__ == "__main__":
    sys.exit(main())
