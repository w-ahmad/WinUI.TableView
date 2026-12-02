# Tools

Scripts that build the sample app for each target the way users get it and open it for manual testing, the Store package build, and the recorder for the WebAssembly AOT profile.

| Script | Target | Result |
| --- | --- | --- |
| [`publish-and-serve-wasm.ps1`](publish-and-serve-wasm.ps1) | WebAssembly | Release publish with profile-guided AOT, served at http://127.0.0.1:8096 |
| [`publish-and-open-uno-desktop.ps1`](publish-and-open-uno-desktop.ps1) | Uno desktop (Skia) | Release publish, opened |
| [`publish-and-open-winui.ps1`](publish-and-open-winui.ps1) | WinUI (Windows App SDK) | Native AOT publish, opened |
| [`build-store-package.ps1`](build-store-package.ps1) | WinUI (Microsoft Store) | A `.msixupload` bundle of the sample against a released NuGet package |
| [`record-aot-profile.cjs`](record-aot-profile.cjs) | WebAssembly | A fresh `Platforms/WebAssembly/aot.profile` for the Uno sample |
| [`build-native.ps1`](build-native.ps1) | C++ apps | The native part of the package (`native/`), published with Native AOT and laid out in `artifacts\native` as it ships under `build\native` |
| [`run-cpp-sample.ps1`](run-cpp-sample.ps1) | C++ apps | The C++ sample (`samples/CppSampleApp`) built against `artifacts\native` and opened; `-SelfTest` to run its checks, `-Bench` to time it, `-Sandbox` to run it in Windows Sandbox |
| [`generate-native.ps1`](generate-native.ps1) | C++ apps | The forwarding code in `native\Generated`, rewritten from the library's public surface; `-Check` fails when it is out of date |
| [`test-native-package.ps1`](test-native-package.ps1) | NuGet package | A packed package checked from a C++ project and from a .NET project |

The scripts find the repository from their own location, so they work from any folder. Everything they produce goes under `artifacts/`, which git ignores. The target framework comes from `NetVersion` in `Directory.Build.props`, so nothing needs editing when it changes.

## Prerequisites

- The .NET SDK pinned in `global.json`.
- For WebAssembly: nothing else. The first publish downloads Uno's Emscripten toolchain to `~/.uno/emsdk` and takes several minutes; later publishes are faster.
- For WinUI: Visual Studio with the **Desktop development with C++** workload, which Native AOT links with.
- For the AOT recorder: Node.js 18 or later and PowerShell 7 (`pwsh`). The recorder drives a browser through Playwright, and offers to install it on first use.

## Publish and serve: WebAssembly

```powershell
.\tools\publish-and-serve-wasm.ps1
```

Publishes `WinUI.TableView.SampleApp.Uno` for `browserwasm` in Release and serves it on the loopback address. Open http://127.0.0.1:8096 in a browser.

It always publishes, because only a publish applies the profile-guided AOT compilation. A Release *build* runs mostly interpreted, so it scrolls and loads far slower than what users get and isn't worth judging performance on.

The server sends `Cache-Control: no-store`, so after a new publish a plain reload shows it. Stop the server with Ctrl+C.

| Option | Effect |
| --- | --- |
| `-NoPublish` | Serve the last publish as it is |
| `-Port <n>` | Serve on another port (default 8096) |
| `-Out <dir>` | Publish to and serve from another folder (default `artifacts\wasm-publish`) |

If the server was left running in a window that is gone, end the `pwsh` process that runs it. Stopping "whatever holds port 8096" doesn't work: Windows' HTTP driver owns the port (it shows as PID 4), not the script.

## Publish and open: Uno desktop

```powershell
.\tools\publish-and-open-uno-desktop.ps1
```

Publishes the Uno sample for `desktop` (Skia on Windows) in Release and opens it. The desktop head runs on the JIT, so this is the same code users run; there is no AOT step as there is for WebAssembly.

| Option | Effect |
| --- | --- |
| `-NoPublish` | Open the last publish as it is |
| `-Out <dir>` | Publish to and open from another folder (default `artifacts\uno-desktop-publish`) |

## Publish and open: WinUI

```powershell
.\tools\publish-and-open-winui.ps1
```

Publishes the WinUI sample with Native AOT, unpackaged and self-contained, and opens it. Native AOT is how the sample ships, and it behaves differently from a JIT run in ways tests don't catch: reflection only finds what the trimmer kept, and WinRT interop uses generated code only. Pages that show blank cells or crash only in this build usually point at missing metadata or binding code.

Two gaps in the toolchain are handled for you:

- The native link step runs `vswhere.exe`, which lives in the Visual Studio Installer folder. The script puts that folder on `PATH` for the publish.
- An unpackaged publish leaves out the compiled XAML files (`.xbf`), and the app then fails at startup with `0xC000027B`. The script copies them from the build output the publish just produced.

| Option | Effect |
| --- | --- |
| `-NoPublish` | Open the last publish as it is |
| `-Platform x64\|ARM64` | Architecture to publish (default: this machine's). A publish for another architecture isn't opened |
| `-Out <dir>` | Publish to and open from another folder (default `artifacts\winui-publish`) |

x86 isn't offered: the sample turns Native AOT off for x86.

### Frame log

To measure scrolling on Windows, set `TABLEVIEW_FRAME_LOG` to a file path before opening the published app, use it, and read the CSV it leaves: a row per rendered frame with the elapsed time, the interval since the previous frame, how much total GC pause time grew in that interval, and the collection counts per generation. A long interval with a matching pause delta is a GC stall; one without is UI-thread work. The file is appended in chunks, so stop interacting for a moment before reading it.

```powershell
$env:TABLEVIEW_FRAME_LOG = "$env:TEMP\tableview-frames.csv"
.\tools\publish-and-open-winui.ps1 -NoPublish
```

Both "publish and open" scripts first close a copy of the app already running from their output folder, because its files are locked while it runs. Security software that scans launched programs can keep the `.exe` open for a few minutes after the app has closed; the scripts then say what they are waiting for and carry on once it is released (or give up after five minutes; `-Out` publishes to a fresh folder instead). After opening the app they wait for its window and report an error if it exits during startup.

## The native part, for C++ apps

C++ apps use the control through `native/WinUI.TableView.Native.csproj`, a C# WinRT component around it. It is published with Native AOT into one native library per platform and packed into the NuGet package under `build\native`. These need Visual Studio with the **Desktop development with C++** workload; the C++ sample also needs its WinUI components.

```powershell
.\tools\build-native.ps1 -Platforms x64,x86,arm64
```

Publishes the component and lays it out in `artifacts\native` exactly as it ships: the `.targets` file C++ projects import, the component's `.winmd`, the manifest with its class entries for unpackaged apps, the control's `.pri`, and a library per platform. Without `-Platforms` it builds x64 only. `-Configuration Debug` builds it unoptimized, so the library's C# code can be stepped through from a C++ app's native debugger; build Release again before packing. The component is compiled with `OptimizationPreference=Size`, which makes the library smaller with no measurable change in the sample's sorting, filtering, copying and scrolling timings. A pack of `src/WinUI.TableView.csproj` picks the folder up; pass `/p:RequireNativeAssets=true` to the pack, as CI does, to fail when a platform is missing.

Two gaps in the toolchain are handled for you:

- CsWinRT 2.2 records the structs WinUI projects by hand (`GridLength`, which is the type of a column's `Width`) under the wrong assembly, and the C++ XAML compiler then fails with `WMC9999`. `tools\NativeGen fix-winmd` points the reference at `Microsoft.UI.Xaml` and checks the result.
- The class entries for unpackaged apps are written from the component's public classes, so a new class cannot be forgotten.

```powershell
.\tools\run-cpp-sample.ps1 -SelfTest
```

Builds the native part for x64 and `samples/CppSampleApp` against `artifacts\native`, then runs the sample's self-test: the app drives the table from C++ (properties, sorting, filtering, grouping, live changes, selection, copy, paste, events) and writes `self-test.txt` beside the exe. The exit code is the number of failed checks; a crash, or a run that is ended by the time limit, counts as one. Without `-SelfTest` the sample is opened.

| Option | Effect |
| --- | --- |
| `-Bench` | Run the bench instead of the self-test (see below) and print its results |
| `-NoBuild` | Use the last build as it is |
| `-AppPath <folder>` | Run a build of the app in another folder, without building: `test-native-package.ps1` uses it for the app it builds from the package |
| `-Sandbox` | Run the app in the Windows Sandbox the WinApp CLI manages (`winapp target ... sandbox`) instead of on this machine; a sandbox without the Visual C++ runtime for the app's platform gets it from Visual Studio's redistributable first |
| `-Rows <n>` | The number of rows the sample creates (default 1,000) |
| `-TimeoutMinutes <n>` | End a self-test or bench that is still running after this long (default 20) |

The bench (`-Bench`, or `--bench` on the sample itself) times the operations that touch every row (sorting and filtering by index, sorting by a property, selecting every row), inserts and removals under a sort by index (five passes, before and after Select All) and a thousand pastes, scrolls the table by 120 and 1,200 pixels a frame for 600 frames each and reports the frame intervals, and reports the working set.

```powershell
.\tools\generate-native.ps1
```

Rewrites `native\Generated` from the library's public surface: a forwarding member in the component for each public member of the table, the columns and the event arguments. Run it after changing that surface and commit the result; CI runs it with `-Check`. A member the generator has no rule for fails the run. Give it a rule, write the member by hand in `native\`, or list it in `Surface.NotForwarded` in `tools\NativeGen\Program.cs` with the reason, and repeat that reason in `docs/docs/getting-started-with-cpp.md`.

```powershell
.\tools\test-native-package.ps1
```

Checks the newest package in `artifacts\NuGet\Release` the way its users meet it: the package must hold the native part for x64, x86 and ARM64, a copy of the C++ sample that gets the control through a `PackageReference` must build and have the native library beside its exe, and a .NET library that references the package must get nothing of the native part.

| Option | Effect |
| --- | --- |
| `-Package <file>` | The package to check, instead of the newest one |
| `-SelfTest` | Run the self-test of the C++ app built from the package, as CI does; a failed check, a crash or a run that does not end fails the script |
| `-Sandbox` | Run that self-test in Windows Sandbox instead of on this machine |
| `-Platform x86` | Build and run the C++ app for x86 instead of x64. An ARM64 app needs an ARM64 machine to run, so the script builds none; it only checks that the package holds the ARM64 library |

## Build the Store package

```powershell
.\tools\build-store-package.ps1 1.5.1
```

Builds the `.msixupload` bundle (x86, x64 and ARM64) of the sample app for the Microsoft Store, referencing a **released** WinUI.TableView package from NuGet rather than the library project, so the Store app is what users of that package version get. The version given is written into `Package.appxmanifest` (as `1.5.1.0`; the Store requires a fourth component of 0) for the duration of the build only, and the manifest is restored afterwards. The sample's `bin` and `obj` folders are removed first, because switching between a project reference and a package reference leaves restore assets behind that break the build.

The script then asks for the WinUI.TableView NuGet version: press Enter to use the same version as the Store package, or type another one, such as a preview package that ships under a numeric Store version:

```powershell
.\tools\build-store-package.ps1 1.9.1 -NuGetVersion 2.0.0-preview1
```

Upload the `.msixupload` it reports to the app's submission in Partner Center.

| Option | Effect |
| --- | --- |
| `-NuGetVersion <version>` | WinUI.TableView package to build against, without being asked (default: the Store version) |
| `-Configuration <name>` | Build configuration (default `Release`) |
| `-OutputDirectory <dir>` | Where the bundle goes (default `artifacts\store`) |

It needs Visual Studio with the Windows App SDK workload, which provides the MSBuild packaging targets; the .NET SDK alone cannot produce a Store bundle.

## Record the WebAssembly AOT profile

```powershell
node tools\record-aot-profile.cjs
```

The WebAssembly sample is compiled ahead of time only for the methods listed in `samples/WinUI.TableView.SampleApp.Uno/Platforms/WebAssembly/aot.profile`; everything else runs in the interpreter. The profile is recorded from a real session of the app, so it goes stale.

**When to run it:**

- After every upgrade of the Uno packages (`Uno.Sdk`, `Uno.WinUI`). Method signatures in Uno change between versions, and a profile recorded against the old ones leaves the new hot paths interpreted. Scrolling then stutters badly even though nothing in this repository changed.
- After significant changes to the table's hot paths: creating, reusing or laying out rows and cells.

**What it does** (about ten minutes):

1. Checks that Playwright and its Chromium build are installed in `tests/WinUI.TableView.Tests.Uno`, and offers to install what is missing.
2. Publishes a profiling build of the sample (interpreter only, no linker) to `artifacts/aot-record/app`. That build has its own `obj` and `bin` under `artifacts/aot-record/build`: the WebAssembly build caches processed assemblies, and sharing the checkout's would mix a normal publish's trimmed assemblies into the profiling app, which then fails to start.
3. Records three sessions in headless Chromium, each from a fresh start: **scrolling** (every common page, a jump to row 5,000, a table of 100 columns scrolled sideways, grouping, a theme switch), **controls** (editing a cell, sorting, the filter flyout, row headers, row details, compact sizing) and **grouping**. Pages are opened by their names in the navigation menu, read through Uno's accessibility layer. That layer does not report the pages inside a menu group, so those are opened by typing their name into the search box. The browser window grows until the whole menu fits, because that layer only reports the menu's items in the right place while the menu is unscrolled.
4. Merges the three recordings, and writes `aot.profile` only if each recording holds the table's own methods (a recording of an app that never started doesn't) and the merged file read back still contains every recorded method.

**Then:** run `.\tools\publish-and-serve-wasm.ps1`, check that scrolling on the Overview and Grid Lines pages is smooth, and commit the new `aot.profile`.

| Option | Effect |
| --- | --- |
| `--setup` | Install missing browser dependencies without asking |
| `--no-build` | Record against the last profiling build as it is |
| `--only <name>` | Re-record one session (`scrolling`, `controls` or `grouping`), keeping the other recordings |
| `--merge-only` | Merge the recordings already on disk without opening a browser |
| `--out <file>` | Write the merged profile somewhere else, for example to compare it with the committed one |

**When something goes wrong,** look in `artifacts/aot-record/recordings`: each session leaves a screenshot of the app at its start and end, and the browser's console log.

- *"The app did not start"*: the console log shows why the .NET runtime or Uno failed to load.
- *"its accessibility layer could not be switched on"* or *"its navigation menu never appeared"*: the app is up (the startup screenshot shows it) but the script can't see the menu, so it can't find the pages. Uno's accessibility layer may have changed in a new version.
- *"holds almost no WinUI.TableView methods"*: the app loaded but the table never ran; the startup screenshot usually shows what it got stuck on. The committed profile is left as it was.
- *"no '…' page in this sample - skipped"*: the menu has no entry of that name. That's expected for a page this branch doesn't have; if the page was renamed, update the name in the script's recording functions.
- *"could not open the '…' page"* (a warning at the end): the menu entry was found, but clicking it didn't change the page title, so that page's steps ran on whatever page was showing.
- Clicks *inside* a page (the Group by button, a column header, an editable cell) are positions from the page's top-left corner in a 1280-wide window. If a page's layout changes, compare the end screenshots with what the session was meant to do.
- **Check the end screenshots after every recording.** The controls session should end on Compact Sizing and the other two on Grouping. A session that ends elsewhere opened the wrong pages, and the profile is missing their code even though the recording "succeeded".
