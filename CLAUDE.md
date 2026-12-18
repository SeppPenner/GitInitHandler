# Project rules for Claude

## What this is

GitInitHandler is a tiny Windows application that runs `git init` in a folder. It has no user
interface of its own: a file from the folder in question is dragged onto the executable, the
application takes the folder of that file, starts `cmd.exe` there and writes `git init` into its
standard input. That is the whole feature. The repository ships an Inno Setup installer, it is
**not** published as a NuGet package: no `GeneratePackageOnBuild`, no push script.

One solution `src/GitInitHandler.sln` with exactly one project:

- `src/GitInitHandler/GitInitHandler.csproj`, `OutputType` `WinExe`, `UseWindowsForms`, target
  `net11.0-windows`, `RuntimeIdentifiers` `win-x64`, application icon `Git.ico`. The only package
  reference is `GitVersion.MsBuild`.

Layout inside `src/GitInitHandler`:

- `Program.cs`: the only code file. `Main` checks the arguments, resolves the folder, starts
  `cmd.exe` with a redirected standard input and writes the `git init` line. Every step returns
  early instead of nesting, keep new logic in that shape.
- `GlobalUsings.cs`: all usings of the project.
- `Git.ico`: the application and installer icon. `License.txt`: copied to the output directory with
  `CopyToOutputDirectory=Always`, so the installer can show it and ship it.

Repository root: `README.md` (the only user documentation, three sentences and the badges),
`Changelog.md`, `License.txt` (MIT), `.gitattributes`, `.gitignore` and the `Setup` folder. There is
no test project, no `.github` folder, no `Updating.md`, no `HowToUse.md` and no screenshots.

`Setup` holds three tracked files: `GitInitHandler-Setup.iss` (the Inno Setup script),
`build-setup-files.bat` (cleans `bin` and `obj` below `src`, publishes self contained for `win-x64`
into `src/GitInitHandler/bin/publish`, deletes the `*.pdb`) and `GitInitHandler-Setup.exe` (the built
installer, not tracked, it hangs on the GitHub release of its version tag).

## Build

```powershell
dotnet build src/GitInitHandler.sln -c Release
```

- Single target framework `net11.0-windows`, no multi-targeting. `RuntimeIdentifiers` is `win-x64`,
  the publish in `build-setup-files.bat` uses that runtime identifier explicitly and passes
  `--self-contained true`, so the installer does not need a .NET runtime on the target machine. Tell
  the two apart by the `runtimeconfig.json` of a publish: `includedFrameworks` is self contained,
  `frameworks` is framework-dependent.
- All build properties live directly in `src/GitInitHandler/GitInitHandler.csproj`. There is **no**
  `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.8-1` for the first
  commit after tag `1.0.7`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/GitInitHandler.sln --source https://api.nuget.org/v3/index.json`.
- **There is no test project**, `dotnet test` finds nothing to run. A behaviour change is verified by
  hand: publish the executable, call it with the full path of a file in an empty scratch folder and
  check that a `.git` folder appears next to that file. Never claim a run happened without running
  it.

## Code conventions

Follow the surrounding code, it is consistent throughout every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into `GlobalUsings.cs`, inside the existing
  `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig requires
  usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`), which
  global usings cannot satisfy, that is what the pragma is for. Do not add other pragmas. The
  comment text in that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`). `Program` is static, so today no line
  needs it.
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. It sits in
  `src`, so the markdown files in the repository root are not covered by it. Analyzer warnings are
  fixed, not silenced.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **No console, therefore no console output.** The project is a `WinExe` with `UseWindowsForms`, so a
  run from Explorer has no console attached. `Console.WriteLine` goes nowhere and `Console.ReadKey`
  throws `InvalidOperationException` on top of the original exception, which is why `ShowError` uses
  `MessageBox.Show`. Do not "simplify" that back to `Console`. `MessageBox` needs no using
  directive here, the WinForms SDK adds `System.Windows.Forms` to the implicit usings.
- **The started `cmd.exe` is not waited for and not checked.** `Main` writes one line into the
  redirected standard input and returns, which closes the stream and makes `cmd.exe` exit after the
  command. Nothing checks whether `git` exists on the machine, what `git init` printed or which exit
  code it returned. A failing `git init` therefore looks exactly like a successful one, apart from
  the console window that flashes up. That is the design, the application is a drag'n'drop shortcut,
  not a wrapper.
- **`git init` in an existing repository is harmless.** Git answers
  `Reinitialized existing Git repository`, nothing is lost. The application does not check for an
  existing `.git` folder.
- **A dropped folder is handled separately from a dropped file.** `Path.GetDirectoryName` returns the
  *parent* of a folder, which would create the repository one level too high. `GetRepositoryFolder`
  therefore checks `Directory.Exists` first and only falls back to `Path.GetDirectoryName` for a
  file. Both cases are needed, both can be dropped onto the executable.
- **Only `args[0]` is used.** Dropping several files at once initializes the folder of the first one
  and ignores the rest. Since all dropped files usually come from the same folder, that is the
  intended shortcut.
- **The installer is the download of the release, not a tracked file.** `.gitignore` excludes
  `*.exe`, and up to and including 1.0.8 `Setup/GitInitHandler-Setup.exe` was tracked anyway, added
  with `git add -f` for every release. It hangs on the GitHub release of its version tag now, do not
  add it back.
- **`src/Git.ico` is an unused duplicate.** It is byte for byte identical to
  `src/GitInitHandler/Git.ico`, and only the copy inside the project is referenced, by
  `ApplicationIcon` in the `.csproj` and by `SetupIconFile` in the `.iss`. The same holds for
  `License.txt`, which exists identically in the repository root and in the project. Both duplicates
  are tracked, leave them alone.
- **The `.iss` is UTF-8 with a BOM, and that matters.** Inno Setup 6 only reads a script as UTF-8 if
  a BOM is present, otherwise it interprets the system code page. Without the BOM the publisher name
  `Hämmer Electronics` ends up as `HÃ¤mmer Electronics` in the installer on any machine whose code
  page is not Windows-1252. Keep the BOM and keep CRLF when editing that file.
- **No quick launch icon, and the compile has to stay warning-free.** The Inno Setup wizard template
  creates a `quicklaunchicon` task pointing into `{userappdata}`, limited to Windows 7 and older via
  `OnlyBelowVersion: 0,6.1`, so it never applied on a supported Windows. It did make every compile
  warn that per-user areas are written in an admin install (`PrivilegesRequired` defaults to
  `admin`), so both the task and the icon entry were removed after 1.0.8.0. A compile that prints a
  warning means something was added back that does not belong.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **`src/GitInitHandler.sln.DotSettings`** is tracked and holds nothing but a ReSharper user
  dictionary with the single word `H_00E4mmer`. Leave it alone.
- **`.gitattributes` sets `* text=auto`**, every rule of the Visual Studio template below it is
  commented out. Any binary file added later needs its own rule so that git does not decide by
  heuristic whether its line endings get normalized.
- **`README.md` is spelled in capitals here**, unlike the `Readme.md` of the sibling repositories.

## Releasing

1. Make the change and commit it.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.8.0 (2026-08-12)** : Short description.`
   Set `MyAppVersion` in `Setup/GitInitHandler-Setup.iss` to the same four part version, keeping the
   BOM and CRLF. Commit that.
3. Tag that commit with the plain version number, no `v` prefix (`1.0.7`, `1.0.6`, ...). The existing
   tags are lightweight tags, create new ones the same way. The tag comes **before** the installer
   build, otherwise GitVersion burns a prerelease version such as `1.0.8-1+Branch.master.Sha...`
   into the shipped executable.
4. Run `Setup/build-setup-files.bat`, then compile the installer with
   `"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" Setup\GitInitHandler-Setup.iss`.
5. Push the commits and the tag.
6. Attach `Setup/GitInitHandler-Setup.exe` to the GitHub release of that tag. **Never commit the
   installer.** `Setup/` is the `OutputDir` of the Inno Setup script, so the file lands there during
   the build and `.gitignore` covers it afterwards.

The version in the `Changelog.md` has four parts (`1.0.8.0`), the tag has three (`1.0.8`).

On a machine with `NoDefaultCurrentDirectoryInExePath` set, `cmd` does not search the current
directory for executables. The batch file then has to be started as `call .\build-setup-files.bat`
from within the `Setup` folder, because its own `cd ..\src` is relative to the start directory.

For step 6 there is no `gh` on this machine. The GitHub API does the job, with the token that
`git push` already uses, so nothing has to be stored anywhere:

```bash
c=$(printf "protocol=https\nhost=github.com\n\n" | git credential fill)
tok=$(printf "%s" "$c" | grep '^password=' | cut -d= -f2-)
id=$(curl -s -X POST -H "Authorization: Bearer $tok" \
  https://api.github.com/repos/SeppPenner/GitInitHandler/releases \
  -d '{"tag_name":"1.0.9","name":"1.0.9"}' | grep -m1 '"id"' | tr -dc 0-9)
curl -s -X POST -H "Authorization: Bearer $tok" -H "Content-Type: application/octet-stream" \
  --data-binary @Setup/GitInitHandler-Setup.exe \
  "https://uploads.github.com/repos/SeppPenner/GitInitHandler/releases/$id/assets?name=GitInitHandler-Setup.exe"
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
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
