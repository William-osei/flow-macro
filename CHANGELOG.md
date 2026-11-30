# Changelog

## 2.1.1 preview — 2026-11-30

- Kept screen capture and monitor checks in the same physical-pixel coordinate system on scaled Windows displays, including 150% scaling. The image maps back to the existing taught coordinate grid.
- Preserved saved checkpoint and click-coordinate formats; check taught regions again after changing a target's size, display scaling or layout.
- Clarified normal launcher use for the native Neverland PC client. The administrator launcher is for targets that require matching higher privileges.
- Continued the experimental capture work on an already-claimed reward result. This does not establish claim replay or quest completion. No OCR, quest-understanding or automatic-optimization feature was added.
- Version 2.0.0 remains the stable download; Android remains the unchanged 1.6.0 preview.

## 2.1.0 preview — 2026-11-30

- Added experimental Windows Teach & run: capture a start region, record a step with F8 and capture a distinct result region using local image matching.
- Required two consecutive checkpoint matches before actions and before advancing; identical or simultaneously matching start/result checkpoints need correction.
- Added screen checks that send no input, selected-step practice, one-pass task playback, visible activity and bounded waits. A focus change during actions stops for review and releases held inputs.
- Added a repeatable local Practice pad with a general Ready → Claim → Claimed lesson. Opening it loads a stopped lesson without selecting a target or starting playback.
- Added a separate taught-task library through Profiles, with draft saving and portable JSON containing the selected image crops. Existing workspace profile formats remain unchanged.
- Added model, image, persistence, engine and interface checks. Teaching supports up to 20 steps, 2,000 events and 10 minutes per step; the editor finishes recordings near 1,900 events or 9 minutes 55 seconds.
- Documented screen-capture privacy, the first Part-Time reward-claim workflow and live-session requirements. Neverland gameplay and quest completion remain unverified; OCR, general quest understanding and automatic optimization are future work.
- Published as an experimental preview; 2.0.0 remains the stable download. Android remains the unchanged 1.6.0 preview.

## 2.0.0 — 2026-11-30

- Redesigned the Windows workspace with an adaptive sidebar, a compact navigation rail for smaller windows, and clearer page headings.
- Kept the selected target and session controls in consistent positions across all five pages, with a visible status badge, counts and primary Start/Stop actions.
- Reworked mouse settings, numbered-point controls, routine toolbars, recording tools, profile management and device-transfer cards with aligned fields and more deliberate spacing.
- Refined the shared navy/mint palette, cards, button states, typography and native window styling. Updated the help guide and input-check dialog to match.
- Renamed mouse Click position to Destination, continuous clicking to Run until I stop it, and the profile starter browser to Browse starter presets.
- Preserved macro behavior, keyboard shortcuts, local settings and workspace profile compatibility. Launching, importing and loading continue to stay stopped.
- Android remains the unchanged 1.6.0 preview. Live target-app and phone behavior are not established by interface previews.

## 1.7.0 — 2026-11-16

- Added ordered multi-point clicking to the Windows Mouse clicker page, with numbered circles, Arrange points and F11 append.
- Added an over-target editor for placing, dragging, reordering and removing up to 100 points. Save and Cancel leave playback stopped; target changes close the editor for review.
- Point routes complete each point's burst before moving to the next, retain unfinished progress across focus pauses, and obey global click/time limits.
- Added deep point snapshots and version-2 route profiles; earlier profiles remain readable, and older apps reject new route files.
- Added route model, scheduling, persistence and small/scaled interface checks. Android remains the 1.6.0 preview.

## 1.6.0 — 2026-11-16

- Added Android straight-swipe actions alongside taps, with endpoint mapping and per-action duration.
- Added floating controls to add tap/swipe actions and remove the last action while stopped.
- Preserved serialized gesture callbacks, target checks and explicit Stop behavior. Swipe paths are checked for covering windows.
- Added backward-compatible tap profiles and version-2 swipe profiles; imports clear all points.
- Added Windows profile search with visible match counts and Escape to clear.
- Public examples and release packaging now contain only general starter presets. Personal setups remain local.
- Added privacy documentation and a researched Google Play publishing and one-time Pro plan. No billing or store enrollment added.

## 1.5.0 — 2026-11-16

- Browse included presets directly from the Profiles page, inspect a setup, and add it to the saved library without starting playback.
- Open the bundled preset folder or the saved profile directory from the app.
- Added general starter presets.
- Improved build output handling, public setup documentation and reproducible release packaging.
- Clarified that F9 starts/stops a session. Automatic focus pauses preserve optional cooldown deadlines; explicit Stop/Start begins fresh session timing.
- Added GitHub Actions checks for Windows tests, compilation and interface previews, plus Android scheduler tests.
- Published source and downloadable Windows/Android artifacts separately. Android remains the 1.4.0 preview in this release.

## 1.4.1

- Added optional cooldown-preserving timer rows for single presses. Focus and readiness pauses retain the last accepted press's deadline.
- Preserved independent timers that leave the pointer where the user aims it.
- Preserved cooldown settings through profile loading, duplication and portable transfer.

## 1.4.0

- Introduced the Flow Macro branding, icon and five-page Windows workspace.
- Added a dedicated mouse clicker with bursts, fixed/current points, exact click totals and timed or infinite sessions.
- Expanded supported keyboard inputs and retained compatibility with earlier profiles.
- Generalized Android's setup, tap pad and public branding while retaining its package and mobile profile format.

## Earlier development

- Added independent timers, ordered recording/replay, named profiles and portable JSON transfer.
- Added target-window focus checks, input diagnostics, permission matching and emergency release behavior.
- Built the Android accessibility tap-runner preview and Windows-to-Android timer export.
