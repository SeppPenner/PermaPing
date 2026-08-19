# Project rules for Claude

## What this is

PermaPing is a small Windows tray application that watches the internet connection. It pings
`8.8.8.8` in an endless loop and shows the result as a tray icon plus a balloon tip whenever the
state flips between connected and not connected. There is no window, no console output and no
configuration, the tray icon is the entire user interface. The repository ships an Inno Setup
installer, it is **not** published as a NuGet package.

One solution `src/PermaPing.sln` with exactly two projects:

- `src/PermaPing/PermaPing.csproj`, `OutputType` `WinExe`, `UseWindowsForms`, the whole
  application.
- `src/PermaPing.Tests/PermaPing.Tests.csproj`, MSTest, added in version 1.0.8.0.

Layout inside `src/PermaPing`:

- `Program.cs`: `Main` with `[STAThread]`, enables visual styles and runs `EmptyForm`.
- `EmptyForm.cs` plus `EmptyForm.Designer.cs`: the invisible main form that owns the `NotifyIcon`
  and the ping timer. `Initialize` sets the window state, the title, the tray icon and the timer,
  in that order. `OnPingTimerTick` drives one round, `PingOnceAsync` does the ping, `AnalyzeState`
  decides whether the icon has to change, `SetIconSuccess` and `SetIconFail` do the change. Keep
  new logic in that shape.
- `PingState.cs`: the enum with `Success` and `Fail`.
- `PingStateTracker.cs`: the state machine behind `AnalyzeState`. It holds the last known state,
  maps an `IPStatus` to a `PingState` and reports whether a result is a change. It exists apart
  from the form so that it can be tested without one.
- `Properties/Resources.resx` plus `Resources.Designer.cs`: the five strings and the two icon
  references. `Properties/Settings.settings` plus `Settings.Designer.cs`: generated, empty, unused.
- `Connected.ico`, `NotConnected.ico`, `Wifi.ico`: the tray icons for both states and the
  application icon. `Wifi.ico` is only the `ApplicationIcon`, it never reaches the tray.
- `License.txt`: copied to the output directory, the installer reads it as its `LicenseFile`.
- `GlobalUsings.cs`: all usings of the project.

Layout inside `src/PermaPing.Tests`:

- `PingStateTrackerTests.cs`: the start state, the suppression of repeated results, every flip
  being reported and the mapping of the reply status including a missing reply.
- `GlobalUsings.cs`: all usings of the test project.

`Setup` holds the installer: `PermaPing-Setup.iss` (Inno Setup script),
`build-setup-files.bat` (cleans, publishes self contained, deletes the `*.pdb`) and the tracked
`PermaPing-Setup.exe`.

Repository root: `README.md` (the only user documentation), `Changelog.md`, `License.txt` (MIT),
`.gitignore` and `.gitattributes`. There is no `Updating.md`, no `HowToUse.md` and no screenshots.

## Build

```powershell
dotnet build src/PermaPing.sln
```

```powershell
dotnet test src/PermaPing.sln
```

- Single target framework `net10.0-windows` in both projects, no multi-targeting.
  `RuntimeIdentifiers` is `win-x64` in the application project. The test project has to target the
  same Windows platform, because a project reference to a Windows Forms project demands it.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.9-1` for the first
  commit after tag `1.0.8`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/PermaPing.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/PermaPing.Tests`, which follows the same package
  set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 13
  tests, they need no network and no fixture outside the repository. Never claim a test run happened
  without running it.
- The tests only reach the state machine. Everything around it, the tray icon, the timer and the
  ping itself, is verified by running the published executable. That run is worth the effort: the
  application shows no window and writes nothing to stdout, so a crash on startup looks exactly like
  a running application unless the process list is checked. Version 1.0.7.0 shipped in exactly that
  state, see the quirk about the resource name below.

## Code conventions

Follow the surrounding code, it is consistent in every hand written file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into `GlobalUsings.cs`, inside the existing `#pragma warning disable
  IDE0065` block, never at the top of a file. The editorconfig requires usings inside the namespace
  (`csharp_using_directive_placement=inside_namespace:warning`), which global usings cannot satisfy,
  that is what the pragma is for. Do not add other pragmas. The comment text in that block is German
  because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.
- The generated files `Properties/Resources.Designer.cs`, `Properties/Settings.Designer.cs` and
  `EmptyForm.Designer.cs` follow none of this. They carry German generator comments and block
  scoped namespaces. Leave them alone, they are regenerated by Visual Studio.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The form is never shown.** `EmptyForm.SetVisibleCore` ignores its `value` parameter and always
  calls `base.SetVisibleCore(false)`, `Initialize` additionally sets `FormWindowState.Minimized`.
  That is the whole trick behind the tray only application. `LoadTitle` still sets a window title
  that nobody can see, it only shows up in tools like the task manager.
- **The resource base name has to match the embedded name.** `Resources.Designer.cs` builds its
  `ResourceManager` from a hard coded string, and the SDK embeds `Properties/Resources.resx` under
  `PermaPing.Properties.Resources.resources`. Until version 1.0.7.0 the designer file still carried
  the namespace `Properties` and the base name `Properties.Resources` from the old project format,
  so the very first resource access threw a `MissingManifestResourceException` and the application
  died before the tray icon appeared. Both designer files use `PermaPing.Properties` now, which is
  what the resx generator produces for this project. If the resx is ever regenerated, check that
  string. `dotnet build` cannot catch this, only a run can.
- **The resource strings are German**, the code around them is English. There is no localization
  mechanism, no satellite assembly and no second `.resx`, the German text is what every user sees.
- **`Settings.Designer.cs` is empty and unused.** The generated `Settings` class has nothing but its
  `Default` instance, no setting is defined and nothing reads it. It stays because Visual Studio
  regenerates it from `Settings.settings`.
- **The ping target and the intervals are hard coded.** `8.8.8.8`, the three second ping timeout and
  the five second interval sit as constants in `EmptyForm`, they are neither a setting nor a
  resource.
- **The ping runs on the user interface thread on purpose.** `pingTimer` is a
  `System.Windows.Forms.Timer`, so its tick arrives on that thread and the tray icon is never
  touched from anywhere else. Nothing is blocked, because `PingOnceAsync` awaits
  `SendPingAsync`. The timer is stopped for the duration of a ping and started again afterwards, so
  a slow ping cannot pile up ticks. Do not turn this back into a `BackgroundWorker`, that was the
  earlier version and it wrote to the `NotifyIcon` across threads.
- **`PingOnceAsync` swallows `PingException` and `SocketException` by design.** A missing or broken
  network lets the ping throw instead of returning a failed reply. That is exactly the case the
  application has to report, so the exception becomes a failed ping and the loop keeps running. In
  the `BackgroundWorker` version it ended the monitoring silently and the tray icon froze in its
  last state.
- **`AnalyzeState` reacts to changes only.** `PingStateTracker.Update` returns `false` when the new
  state equals the current one, so a balloon tip appears at the flip and never repeats.
  `PingState.Success` is the default enum value and the tracker starts there, so the initial state
  matches the connected icon that `InitializeTrayIcon` sets.
- **There is no way to quit the application.** The tray icon has no context menu and the form can
  never be shown, so the process has to be killed from the task manager. `OnFormClosed` releases the
  tray icon and the timer for the case that something does close the form, but that path is not
  reachable through the user interface.
- **The installer is not tracked any more.** `.gitignore` contains `*.exe`, and up to and including
  1.0.8 `Setup/PermaPing-Setup.exe` was tracked anyway, added once with `git add -f` and then picked
  up by a plain `git add`, because `.gitignore` does not apply to files that are already tracked.
  Since version 1.0.8.0 the publish is self contained, so each of those copies carries a whole Net
  runtime. It hangs on the GitHub release of its version tag now, do not add it back.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **`MyAppURL` in the installer script** points at `www.softwareload24.de.tl`, an address that is no
  longer maintained. It ends up in the start menu as a "program on the web" link. Left as it is.
- **`src/PermaPing.sln.DotSettings`** is tracked and holds nothing but a ReSharper user dictionary
  (`H_00E4mmer`, `Perma`). Leave it alone.
- **`.gitattributes` sets `* text=auto`** and every rule of the Visual Studio template below it is
  commented out. Git decides by heuristic whether a file is binary. Any new binary file that must
  not be normalized needs its own rule.
- **The Inno Setup quick launch task is gone.** It was limited to `OnlyBelowVersion: 0,6.1`, so it
  never triggered on a supported Windows, and its icon pointed into `{userappdata}`, which made the
  compiler print the `UsedUserAreasWarning` about `PrivilegesRequired` being `admin`. That was the
  only warning the compile produced, and it went away with those two lines. Keep it warning free.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.9.0 (2026-09-01)** : Short description.`
3. Set `MyAppVersion` in `Setup/PermaPing-Setup.iss` to the same four part version.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.9`, `1.0.8`, ...). The existing
   tags are lightweight tags, create new ones the same way. **The tag has to exist before the
   installer is built**, otherwise GitVersion burns a prerelease version such as
   `1.0.9-2+Branch.master.Sha...` into the shipped executable.
6. Run `Setup/build-setup-files.bat`, then compile `Setup/PermaPing-Setup.iss` with `ISCC.exe`.
7. Push the commits and the tag.
8. Attach `Setup/PermaPing-Setup.exe` to the GitHub release of that tag. **Never commit the
   installer.** `Setup/` is the `OutputDir` of the Inno Setup script, so the file lands there during
   the build and `.gitignore` covers it afterwards.

The version in the `Changelog.md` has four parts (`1.0.9.0`), the tag has three (`1.0.9`).
GitVersion turns the tag into the assembly version, so an untagged commit produces something like
`1.0.9-1+Branch.master.Sha...`.

The batch file has to be started from the `Setup` folder, its `cd ..\src` is relative to the
starting directory. In an environment with `NoDefaultCurrentDirectoryInExePath` set, cmd does not
search the current directory, so the call is `call .\build-setup-files.bat` after a `cd /d` into
`Setup`.

For step 8 there is no `gh` on this machine. The GitHub API does the job, with the token that
`git push` already uses, so nothing has to be stored anywhere:

```bash
c=$(printf "protocol=https\nhost=github.com\n\n" | git credential fill)
tok=$(printf "%s" "$c" | grep '^password=' | cut -d= -f2-)
id=$(curl -s -X POST -H "Authorization: Bearer $tok" \
  https://api.github.com/repos/SeppPenner/PermaPing/releases \
  -d '{"tag_name":"1.0.9","name":"1.0.9"}' | grep -m1 '"id"' | tr -dc 0-9)
curl -s -X POST -H "Authorization: Bearer $tok" -H "Content-Type: application/octet-stream" \
  --data-binary @Setup/PermaPing-Setup.exe \
  "https://uploads.github.com/repos/SeppPenner/PermaPing/releases/$id/assets?name=PermaPing-Setup.exe"
```

Never print that token, and never write it into a file.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation. The German text in the generated files and in the
  resources is the documented exception.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
