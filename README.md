# Flow Macro

A general-purpose Windows mouse clicker, keyboard timer and macro recorder, with an Android tap-runner preview. The desktop workspace brings together numbered click points, routines, recordings, saved profiles and device transfers. The experimental Teach & run preview adds local screen checkpoints to explicitly taught tasks.

[Download latest stable](https://github.com/William-osei/flow-macro/releases/latest) · [Try Teach & run preview](https://github.com/William-osei/flow-macro/releases/tag/v2.1.1-preview.1) · [Training guide](docs/TRAINING_GUIDE.md) · [Android guide](android/README.md) · [Changelog](CHANGELOG.md)

![Flow Macro mouse clicker workspace](docs/images/flow-macro.png)

The latest stable Windows release is **2.0.0**. **2.1.1 is an experimental Windows preview** for Teach & run, including a capture correction for scaled displays. Android **1.6.0** remains unchanged. Existing `FarmMacro.exe` launchers, local settings and workspace profiles remain compatible.

- Left, right and middle clicking, numbered point routes, bursts, exact click totals and infinite sessions.
- Independent keyboard and mouse timers, including cooldown timing across focus pauses.
- Ordered recordings with key holds, chords and click positions.
- Searchable named profiles, portable JSON import/export and a browser for general starter presets.
- Preview: teach start/result image regions, record a step, check its screen and practice it before running a complete taught task once.
- Android floating controls for adding tap points, straight swipes and removing the last action.
- Focus pausing, an emergency stop, tray controls and a local input test pad.

## Start

1. Download the Windows ZIP from [stable Releases](https://github.com/William-osei/flow-macro/releases/latest), or choose the [2.1.1 preview](https://github.com/William-osei/flow-macro/releases/tag/v2.1.1-preview.1) for Teach & run. Extract the whole archive, including its `presets` folder.
2. Open **FarmMacro.exe** or **Start Farm Macro.cmd**.
3. Choose the application window you want to control and configure a mode below.
4. Start the task, then focus that window during the countdown. Use **F10** to stop.

A new session does not automatically choose a game or another app. Launching, importing and loading profiles always leaves playback stopped.

The sidebar shows page names and descriptions in a wider window, then becomes a compact icon rail when space is limited. Hover over an icon to see its page name. The **Target window** selector stays above the workspace; session status, counts and the main Start/Stop controls stay below it. Choose an input workflow before starting a task.

| Page | Use it for |
| --- | --- |
| Mouse clicker | One mouse task or an ordered route of numbered click points |
| Routines | Several keys or click points with independent timers |
| Record & replay | An ordered sequence of keyboard holds and mouse clicks |
| Profiles | Named workspace setups, portable JSON and a separate taught-task library |
| Devices | Timer drafts for the Android tap runner |
| Teach & run (preview) | Screen-checked recorded steps, local practice and one-pass taught tasks |

## Mouse clicker

Choose left, right or middle click; set the interval and press duration; then choose single clicks, a double-click burst or a custom burst. The rate preview includes the time required to release each click.

Use the current pointer position or a fixed point inside the target. **F11** captures a point while stopped; use the exact shortcut shown if Windows reserves that key. Coordinates are relative to the target's client area. Recheck points after resizing or changing its layout.

Choose **Destination → Multiple points → Arrange points** to place numbered circles over the selected app. Click empty space to add **1, 2, 3…**, drag a circle to move it, and use Earlier/Later or Remove to change the route. The floating **+** adds another point. Save returns to Flow Macro without starting; Cancel keeps the previous layout. You can also hover over a visible target point and press F11 to append it while stopped.

Start cycles **1 → 2 → 3 → 1**, completing the selected single/double/custom burst at each point. The interval applies between point visits, subject to completing the burst and releases. The click cap counts all individual clicks across the route. A focus pause releases held buttons and resumes the remaining route without catching up missed time. A new Start begins at point 1. Up to 100 points are supported.

Editing circles close before playback so they cannot intercept clicks. Target moves are tracked during arrangement; a resize, close or minimize cancels the editor for review. Points remain relative to that target's client area. Recheck or re-map them before using a different app or layout.

![Multiple numbered mouse points](docs/images/mouse-points.png)

Use an exact **click limit**, an active-time limit, or **Run until I stop it**. The total counts individual clicks, including clicks in a burst; the final burst can be partial. Counted completion lets the last held button release normally. Stop/F10 releases held inputs immediately.

Focus the target during the countdown. **F9** starts or stops the session; **F10** is the emergency stop. A new Start resets session timing. The app shows Ctrl+Alt alternatives when another program reserves a shortcut.

## Routines and recordings

Add a key or mouse click, then edit its interval, hold, burst and first-delay values. Separate click rows can use different points. Each enabled row has its own timer. Use Record & replay when order matters.

The **Keep CD** checkbox preserves a single-press row's next allowed time across focus and modifier pauses. Its first cast uses the initial delay; subsequent casts wait the full interval from the last accepted press. A long pause produces one due press instead of catching up missed cycles. Explicit Stop/Start creates a fresh session. This schedules input and does not read the target app's actual cooldown display.

Supported inputs include letters, digits, navigation/editing keys, F1–F7 and F12, and the number pad. F8–F11 remain reserved for macro controls. Number-pad behavior follows Windows' Num Lock state; the app does not change it.

Included examples are general-purpose. Your own imported routines stay in your local library. Personal profiles are excluded from public downloads and source tracking.

Start Record/F8 explicitly, focus the target and perform your actions. Finish with F8, then review events and delays before playing. Keys, chords, holds and click positions are recorded. Continuous camera or pointer movement is not recorded.

The recorder starts empty on a new installation. Add keys/clicks or choose a single-click, double-click or Space example. Clear and example replacement ask before discarding current events. Saved recordings load stopped.

Keep each input down balanced by an up event. Choose infinite replay, a loop count or an active-time limit. A focus pause releases held inputs and restarts the current pass.

## Profiles

**Profiles → Save current** stores the clicker, timer rows and recording together. Loading never starts a macro. Older profiles receive default clicker settings while keeping their original timers and recordings.

Profiles with numbered mouse points use workspace format version 2, so older Windows builds reject them safely. The current app reads versions 1 and 2. Point order and inactive saved layouts are preserved through save, import and export. Timer and recorder subformats retain their version 1 identifiers.

Use **Profiles → Browse starter presets** to browse the general examples shipped beside the app. Choose a preset and **Add to library**, then select it in the saved list and choose **Load selected**. Pick **Mouse clicker**, **Routines** or **Record & replay** before starting. **Find** filters saved names; Escape clears the filter. Searching never loads or starts a routine.

The preset browser's **Open folder** button opens the portable `presets` folder. The saved-library **Open folder** link opens this Windows user's saved profile directory. Bundled files do not appear in the saved library until you add or import them.

![Finding a saved profile](docs/images/profiles-search.png)

Portable JSON imports receive a new name if needed and stay in the library for review. Importing does not start playback. Page-level Save/Load controls remain available for the most recent timer or recording setup.

Settings stay under `%LOCALAPPDATA%\FarmMacro`. The Windows app needs no account or network connection.

## Teach & run preview

![Teach and run with the local practice lesson](docs/images/teach-and-run.png)

Teach **start screen → recorded actions → result screen** for a small, repeatable task. Capture a stable start region, record its actions with **F8**, then capture a distinct result region. The selected app must be visible and stay at its taught size. The app needs two consecutive start matches before sending input and two result matches before advancing.

Begin with **Teach & run → Practice pad**. It opens a local Ready → Claim → Claimed exercise and loads a general lesson while stopped. Select **Flow Macro Practice Pad** as your target, use **Reset practice**, start **Practice step**, then focus it during the countdown. Opening the pad does not select a target or start playback.

**Check screen** compares the selected step's taught regions without sending actions. **Practice step** tries only the selected step; the main **Run taught task / F9** control runs all taught steps once. A focus change during recorded actions stops the attempt for review and releases held inputs. Loading remains stopped.

Use **Profiles → Browse taught tasks** to save/load teaching drafts or import/export their separate JSON files. Regular workspace profiles keep the existing clicker/timer/recording format; they do not include taught tasks. Taught-task files live under `%LOCALAPPDATA%\FarmMacro\training` and include the selected image crops. Review them before sharing.

This preview uses local image matching, with no OCR, general quest understanding or automatic reward optimizer. Native Neverland gameplay, Part-Time claims, other dailies, free shop claims and fishing have not been verified. Start with one Part-Time claim after practicing the pad; a reward claimed during teaching may need its next reset for replay testing. See the [training guide](docs/TRAINING_GUIDE.md) for the full workflow and what we need for a live session.

## Input checks and focus

**Check input** tests any supported key or mouse button once or twice with a configurable hold and countdown. Select the local input test pad for a contained delivery check. Counters show inputs accepted by Windows; check the receiving app to see what it did.

Mouse, routine and replay input pauses when the selected window loses focus. Teach & run waits for focus during screen checks; losing focus during its recorded actions stops the attempt for review. Switching desktops or hiding the macro in the tray does not enable background input. Stop before an in-app text field, chat or menu: foreground protection cannot distinguish them from the rest of the same app.

Flow Macro repeats the inputs and timings you configure. Teach & run adds image checks for known, taught screens. The app does not read a game's cooldowns, understand quests or infer new controls. Capture and input acceptance depend on the target app.

F10 remains available when hidden. Double-click the tray icon to restore the window. A second launch restores the existing copy rather than creating another macro engine.

## Windows permissions

Use **Start Farm Macro.cmd** for targets running normally, including the native Neverland PC client in the current teaching setup.

If the target runs as administrator, the macro needs matching privileges. Close it completely, then use **Start Farm Macro as Administrator.cmd**, or right-click **FarmMacro.exe → Run as administrator** and review Windows' prompt yourself. Running the target normally is another option.

Higher or unknown target privileges block starting with a readable explanation. The app never elevates itself or changes security policy. [Microsoft documents the Windows input restriction](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput).

## Android

The Android preview uses mapped on-screen taps and straight swipes. Fresh setups begin with one general Tap 1 action and the local tap test pad. From the floating controls, add a tap or swipe, map its point or endpoints, and remove the last action while stopped. Every action has its own timing. Choose another target and map its controls before starting. Existing tap-only profiles remain compatible.

**Devices → Export Android draft** transfers timer settings as unmapped taps. Imports clear all points for fresh mapping and never start playback. Android requires manually enabled accessibility access. Stop prevents subsequent gestures; a gesture already dispatched can finish within one second. Profiles containing swipes use mobile format version 2, which older Android builds reject.

Download `FlowMacro-Android.apk` from [Releases](https://github.com/William-osei/flow-macro/releases/latest) and see [the Android guide](android/README.md). The Android preview has automated gesture/profile/scheduler checks; physical-device layouts and target-app acceptance remain untested. macOS, Linux and iOS builds are not included.

## Future Play Store release

The app is free in this development release, with no billing, ads or paid unlocks. The [publishing and income plan](docs/PLAY_STORE_PLAN.md) covers Google Play requirements and a possible one-time Pro upgrade after phone testing. Store submission, account verification, AAB signing and real purchases are future work. See the [privacy policy](PRIVACY.md).

## Build and check

```powershell
.\build.ps1
.\test.ps1
$preview = Start-Process .\FarmMacro.exe -ArgumentList '--preview', 'build/previews' -WindowStyle Hidden -Wait -PassThru
if ($preview.ExitCode -ne 0) { throw 'Preview checks failed.' }
```

The Windows app builds with the .NET Framework compiler included on Windows, without NuGet packages. Previews send no input and register no hotkeys. To build a separate executable while another copy is open, use `./build.ps1 -OutputPath ./build/FarmMacro.next.exe`.

For a full Android APK, run `./scripts/PrepareAndroidTools.ps1`, then `./scripts/BuildAndroid.ps1` on Windows. This downloads project-local Android SDK/OpenJDK tools and creates a local development signing key. See the [Android build guide](android/README.md#build-on-windows). After building both platforms, `./scripts/PackageWindows.ps1` creates the Windows ZIP and checksum in `dist`.

Git contains source, icons, documentation and general starter presets. The release script uses `presets/catalog.txt` to select its public examples. `personal-presets/` is ignored and never packaged. Personal taught tasks and image crops stay local; the public Practice pad lesson is general-purpose. Generated executables, APKs, ZIPs, SDK caches and signing keys stay out of the repository; downloadable binaries live in GitHub Releases. The CI workflow defines Windows tests and interface previews plus Android's gesture/profile/scheduler tests; see [Actions](https://github.com/William-osei/flow-macro/actions) for hosted run results.

Icon source: `assets/farm-macro.svg`; regenerate its nine sizes with `scripts/BuildBrand.ps1`. Development and verification details are in [CONTRIBUTING.md](CONTRIBUTING.md).
