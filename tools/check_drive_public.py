#!/usr/bin/env python3
"""
THE UNTESTED-URL GATE (v130.56, BUG-201).

Twice in two rounds the player's download was not the bundle. v130.55: "End of Central Directory record could not
be found". v130.56: "0.96 MB" and a hash that matched nothing. Both were diagnosed as truncation. Both were the
same thing: the Drive file was PRIVATE, so the download URL answered with an HTML sign-in page, which PowerShell
saved faithfully under a .zip name.

The lesson is not "download more carefully". It is that a URL I have not fetched MYSELF, anonymously, and hashed
against the artifact is not a delivery -- it is a hope. This script does exactly that check when asked, and
otherwise records the rule.

USAGE
    python3 tools/check_drive_public.py <drive_file_id> <expected_sha256> <expected_bytes>
    python3 tools/check_drive_public.py --rule

Exit 0 = the URL served the right bytes to an anonymous client.
Exit 1 = it did not, and the message says which of the three ways it failed.
"""
import subprocess
import sys

URL = "https://drive.usercontent.google.com/download?id={id}&export=download&confirm=t"


def main(argv):
    if not argv or argv[0] == "--rule":
        print("RULE: before a bundle is offered to the player, fetch its download URL from an ANONYMOUS client,")
        print("      confirm the first two bytes are 0x50 0x4B (a zip starts 'PK'), and confirm the sha256 matches")
        print("      the artifact. A private Drive file returns HTML and every later check describes the wrong")
        print("      object. Two rounds were lost to this.")
        return 0
    if len(argv) != 3:
        print(__doc__)
        return 1
    file_id, want_sha, want_bytes = argv
    url = URL.format(id=file_id)

    probe = subprocess.run(
        ["curl", "-sL", "--max-time", "180", "-o", "/tmp/_gate_probe.zip", "-w", "%{http_code} %{size_download}", url],
        capture_output=True, text=True
    )
    if probe.returncode != 0:
        print("FAIL: could not fetch the URL at all: %s" % probe.stderr.strip()[:200])
        return 1
    http, size = probe.stdout.split()
    size = int(size)

    with open("/tmp/_gate_probe.zip", "rb") as fh:
        head = fh.read(2)

    if http != "200":
        print("FAIL: HTTP %s -- the URL did not serve the file" % http)
        return 1
    if head != b"PK":
        print("FAIL: the URL served %d bytes starting 0x%02X 0x%02X -- that is NOT a zip. A private Drive file"
              % (size, head[0], head[1] if len(head) > 1 else 0))
        print("      answers with an HTML sign-in page, which downloads perfectly and is not the bundle.")
        print("      Fix: make_public the file, then re-run this gate. Do NOT tell the player to retry.")
        return 1
    if str(size) != str(want_bytes):
        print("FAIL: %d bytes, expected %s -- right kind of file, wrong size" % (size, want_bytes))
        return 1

    got = subprocess.run(["sha256sum", "/tmp/_gate_probe.zip"], capture_output=True, text=True)
    got_sha = got.stdout.split()[0] if got.stdout else "?"
    if got_sha != want_sha:
        print("FAIL: sha256 %s, expected %s" % (got_sha, want_sha))
        return 1

    print("PASS: an anonymous client received the bundle -- %d bytes, 'PK' header, sha256 %s" % (size, got_sha[:12]))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
