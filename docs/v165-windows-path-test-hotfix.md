# v165 hotfix: make the path regression OS-neutral

## What happened on the user's v164 HANDOVER

The user applied v164 to the original project. Their transcript confirms the official ZIP SHA-256, the exact 1,929-file manifest apply, clean HEAD `b7f6d87`, and BuildVersion 164. The .NET build succeeded. The C# suite then reported `3 TEST(S) FAILED`; the named failure was:

`built-player dump must use persistentDataPath, not the APK dataPath`

That assertion compared the path returned by `Path.Combine` against a hard-coded string using `/`. The expected-path assertion was therefore Unix-specific: .NET uses the target platform's directory separator, so Windows combines the same Android-style test components with native backslashes. The failure is in the cross-platform test expectation, not evidence that the runtime path resolver chose `Application.dataPath`.

The user HANDOVER reports a verified snapshot of the pre-v164 original-project tree at `C:\Users\User\HR-ZeroDay.preapply-20261208-101340-415`. Preserve it, as well as the earlier snapshots. User-side `check_menu_copy` remains **UNCHECKED**.

## v165 change

The runtime code remains unchanged from v164. BuildVersion is bumped to 165, and the regression now constructs its expected path with `System.IO.Path.Combine` too. This keeps the assertion valid on Windows and Unix while still requiring the built Player output to be under the supplied persistent-data root, not the APK path. No gameplay, camera, UI, safe-area policy, touch geometry, or output routing changes are made.

## Research

Microsoft documents that `Path.Combine` inserts the platform's `DirectorySeparatorChar`; Windows uses `\\` while Unix uses `/`. The test now uses the same path API as the production resolver instead of hard-coding a platform-specific separator:

- Microsoft .NET `Path.Combine`: https://learn.microsoft.com/en-us/dotnet/api/system.io.path.combine?view=net-10.0
- Microsoft .NET `Path.DirectorySeparatorChar`: https://learn.microsoft.com/en-us/dotnet/api/system.io.path.directoryseparatorchar?view=net-8.0

## Validation boundary

v165 must pass the full CoreTests/HANDOVER suite on the user's Windows machine. Agent-side runs can verify Unix behavior and build structure but cannot execute Windows .NET path semantics or Unity Android. No Android APK/device run or RMX2170 safe-area/touch acceptance is claimed.

After applying v165, the user still needs a built Android Player run on the RMX2170, the state dump from its printed `Application.persistentDataPath`, a system/gesture-area screenshot, and Android API level.
