# Human Resources: Zero Day

**A mobile-first, offline-first cybersecurity-awareness game about making careful hiring decisions under pressure.** You work the desk at a fictional company: review applicant records, inspect visible clues, choose evidence-based reasons, and decide whom to approve or reject. Some applicants are synthetic; careless decisions affect the run.

> **Player promise:** learn to notice contradictions and suspicious signals without treating one clue--or appearance alone--as proof.

## Project background

*Human Resources: Zero Day* borrows the focused inspection loop of document-checking games and applies it to practical AI and phishing awareness for non-technical players. The main experience is a pixel-art desk, readable paperwork, an applicant across the desk, and a series of decisions that build into a multi-day shift.

The Unity game is designed to work offline. A separate FastAPI backend prototype exists for content-pack validation and anonymous run-event endpoints, but the Unity player is not currently wired to depend on that service. A backend outage must not block the game.

## Features in the current source

The repository contains source for:

- A five-day hiring campaign with applicant records, visible evidence, investigation reasons, approval/rejection decisions, and run outcomes.
- Desk interactions and openable pages for letters, inbox, alerts, staff, pause/settings, and the Field Manual.
- Night incidents and an after-hours building walk that surfaces existing records and traces.
- A read-only Security guide in the Field Manual covering the existing rating model and evidence-led practices.
- Save/resume, shift summaries, audio hooks, and a runtime state diagnostic.
- A pixel-art Unity presentation, plus offline tools and tests for content, layout, input paths, and game rules.

**Development status:** the tracked source baseline is v184. Android device installation/launch, physical safe-area and touch checks, and the complete three-profile QA matrix are still open. This repository is a development project, not a store-ready release. Do not treat headless tests or an APK file's presence as device QA.

## Architecture

```text
content/                         Authored JSON: days, letters, emails, endings, intro, schemas
art/kit/                         Source pixel art, palettes, manifests, layout inputs
        | publish/verify
        v
unity/Assets/Resources/           Runtime content and art consumed by Unity
unity/Assets/Scripts/Core/        C# data, deterministic run rules, scoring, saves, UI rules
unity/Assets/Scripts/Game/        Unity presentation, input routing, pages, audio, runtime boot
unity/Assets/Scripts/Editor/      HR//0D project setup, art import and desk-scene tools
        ^
tools/CoreTests/                  Headless tests compiling the project's real C# sources
tools/UnityStubs/                 Editor/Player compile checks outside the Unity Editor
scripts/                          PowerShell setup, build, repository and gate workflows
backend/                          Optional FastAPI service prototype; not needed to play
prototype/web/                    Browser-side prototype and generator/fairness fixtures
docs/                             Specifications, decisions, research, QA and current handover records
```

The Core rules/data layer is kept separate from most Unity-facing code so important game rules can be tested without starting the Editor. `tools/art/publish_to_unity.py` verifies/publishes authored content and art into Unity's `Resources` tree. Treat `content/` and `art/kit/` as authoring sources; do not hand-edit generated mirrors when a publishing tool owns them.

## Requirements

For the Unity game on Windows:

- Git and Unity Hub.
- **Unity Editor `6000.3.29f1`** (pinned in `unity/ProjectSettings/ProjectVersion.txt`).
- .NET SDK 8 for the headless C# test projects.
- Python 3 for repository, content, and art checks.
- PowerShell 5.1 is available on supported Windows installations and is used by the repository scripts.

For Android builds, install **Android Build Support**, including its SDK, NDK, and OpenJDK modules, through Unity Hub. The current approved build scope is a **local debug APK only**; release signing, AAB creation, and store submission are separate and not authorized by that scope.

## Get the repository

The project's documented GitHub repository is [`nonoyj/Human_Resources-Zero_Day`](https://github.com/nonoyj/Human_Resources-Zero_Day):

```powershell
$repo = Join-Path $HOME 'HR-ZeroDay'
git clone 'https://github.com/nonoyj/Human_Resources-Zero_Day.git' $repo
Set-Location $repo
git status --short --branch
```

If you already have a checkout, inspect `git status --short --branch` before pulling or changing branches. Preserve local work; do not run a hard reset or clean command as a setup shortcut.

## Open and run in Unity

1. Install Unity `6000.3.29f1` in Unity Hub. Add Android modules only if you intend to build for Android.
2. In Unity Hub, choose **Add project from disk** and select **`<repo>\unity`**--not the repository root and not a newly created template project.
3. Let the first asset import finish. If Unity reports compile errors, open **Window -> General -> Console** and resolve the first error before continuing.
4. In the Editor, run **HR//0D -> Setup Project (one click)** on a fresh checkout. This publishes/imports the project art and prepares the desk scene using the project's editor tooling.
5. Press **Play** in Unity. The desk/gameplay is assembled by project code; the Editor scene view may not resemble the running game before Play.

For current project-specific setup details and recovery guidance, see [`orders/03-unity-and-bundle.md`](orders/03-unity-and-bundle.md), [`docs/p6-android-build-readiness-2026-11-25.md`](docs/p6-android-build-readiness-2026-11-25.md), and [`docs/v184-handover-review.md`](docs/v184-handover-review.md).

## Run the source checks

From the repository root in PowerShell:

```powershell
Set-Location $repo

dotnet run --project tools\CoreTests\CoreTests.csproj -c Release
dotnet build tools\UnityStubs\CompileCheck.csproj -c Release
dotnet build tools\UnityStubs\CompileCheckPlayer.csproj -c Release
python tools\art\publish_to_unity.py --verify
python tools\comp\twin_desk.py --verify
.\scripts\Test-ArtPipeline.ps1
.\scripts\Test-Scripts.ps1
python tools\check_asks.py
```

Expected highlights include `ALL TESTS PASSED`, successful Editor and Player compile checks, and `ART PIPELINE OK`. A skipped optional tool is not evidence that its check passed. These checks do **not** replace opening the project in Unity or testing on a physical Android device.

## Build a local Android APK

1. Open the project in the pinned Unity Editor and install Android Build Support through Unity Hub.
2. In **Edit -> Project Settings -> Player -> Android -> Other Settings -> Configuration**, use **Input System Package (New)** for Android. Changing Active Input Handling restarts the Editor; let it reopen before building. Unity documents that **Both is not supported on Android** in its [Android Player Settings guide](https://docs.unity3d.com/6000.3/Documentation/Manual/class-PlayerSettingsAndroid.html).
3. In **File -> Build Profiles**, select Android. Leave **Build App Bundle (Google Play)** unchecked for an APK.
4. For local device testing, keep **Custom Keystore** off so Unity uses debug signing. Choose **Build**, not **Build And Run**, and save the APK outside the repository.
5. Record the output path, byte size, SHA-256, build result, and any Console errors. Install and device-test separately; a successful build alone does not establish installation or runtime QA.

Do not commit APKs, AABs, keystores, signing passwords, Unity `Library/` output, or local build products.

## Where to find more

- [`HANDOFF.md`](HANDOFF.md) -- current source snapshot and QA boundaries.
- [`docs/README.md`](docs/README.md) -- documentation index.
- [`docs/95-THE-ASKED-FOR-LIST.md`](docs/95-THE-ASKED-FOR-LIST.md) -- authoritative requested-work and evidence ledger.
- [`orders/05-phases.md`](orders/05-phases.md) -- eight-phase progress board.
- [`docs/92-THE-LEDGER.md`](docs/92-THE-LEDGER.md) -- current project ledger.
- [`AGENTS.md`](AGENTS.md), [`orders/00-READ-FIRST.md`](orders/00-READ-FIRST.md), and [`orders/CHECKLIST.md`](orders/CHECKLIST.md) -- contributor/agent workflow rules.
- [`docs/20-backend-runbook.md`](docs/20-backend-runbook.md) -- optional backend setup and current limitations.

## Contributing

Start from a clean, up-to-date branch and review the current decisions and asked-for list before changing behavior. Keep gameplay rules in the Core layer where practical, add or update regression tests with behavior changes, run the relevant gates, and describe any Unity/device checks separately from source-test results. Never include signing secrets or generated build artifacts in a commit.

## Dev Team

Full Stack:
Madredano, Ilczar June

Technical Game Designer:
Amarante, John Kyle

Sound Design:
Dela Cruz, Jrome

Data Analyst/VA:
Malan, Carl Luis

Art Director:
Arabaca, Monica Sophia

## AI Assistant
Arena.ai
