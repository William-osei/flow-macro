# Teach & run preview

Teach & run is an experimental Windows feature in [Flow Macro 2.1.0 preview](https://github.com/William-osei/flow-macro/releases/tag/v2.1.0-preview.1). The latest stable release remains 2.0.0. Android remains the separate 1.6.0 preview and has no screen-checkpoint feature.

Teach one small task as **start screen → recorded actions → result screen**. The app compares local image regions with the screens you taught. It requires two consecutive matching observations before sending the recorded actions, then two matching result observations before advancing. A match is a visual check; inspect the actual reward or task outcome during early tests.

This preview has no text recognition, general quest understanding or automatic farming optimizer. It runs an explicitly taught task once. Begin with a repeatable local exercise before trying a live game.

## First try: the Practice pad

1. Open **Teach & run**, then choose **Practice pad**. This opens a local exercise and loads its general lesson while stopped. It does not select a target or begin playback.
2. Select the **Flow Macro Practice Pad** window in the app's **Target window** list. Its title includes a process number. Refresh the list if needed.
3. Keep the pad at its original size and use **Reset practice** so it shows **Ready to claim**.
4. Return to Flow Macro and choose **Practice step**. Focus the pad during the countdown and leave its controls alone. The taught flow is **Ready to claim → Claim practice reward → Reward claimed**.
5. Confirm the result in the pad and the verified-step result in Flow Macro. Use **Reset practice** before repeating the exercise. **F10** stops the attempt.

The pad is a contained way to learn the workflow. Passing it does not establish that a game accepts the same input or screen capture.

## Teach one task

Use a windowed target that is fully visible. Keep its window size, display scaling, language, zoom and interface layout unchanged throughout teaching and practice. Close chat, tooltips and other covering windows.

1. Select the target above the workspace. In **Teach & run**, choose **New task**, give it a name, and name its first step.
2. Put the target in the state immediately before the action. Choose **Capture start**, then focus the target during the five-second countdown.
3. In the captured image, select a tight region containing stable, distinctive text or an icon. Include enough detail to recognize this specific state. Plain backgrounds and animated areas make poor checkpoints.
4. Choose **Record / F8**, focus the target and perform only this step's actions. Finish with **F8**. Keys, holds and fixed mouse-click points are recorded; continuous pointer or camera movement is not.
5. Once the action has succeeded, choose **Capture result** and focus the target during its countdown. Select a region that distinguishes the completed state from the start. The start and result must not both match the starting screen.
6. Restore the start state. Use **Check screen**, focus the target during the countdown, then review the reported start/result matches. This control compares images and sends no actions.
7. Choose **Practice step** to try only the selected step. Watch the first attempts and confirm the outcome in the target. The activity view records screen checks and verified results.
8. Add and practice further steps with **+ Step**. **Earlier** and **Later** change their execution order. The main **Run taught task / F9** control runs all completed steps once, in that order.

If a reward is claimed while recording, teaching has already performed that claim. A repeatable practice run may need the next reward reset or another equivalent unclaimed reward. A saved demonstration alone is not a successful replay test.

## Running and stopping

The selected target must remain visible and focused. During screen checks, the app waits for the taught state. Losing focus during recorded actions releases held inputs and stops the attempt for review, so returning to the game does not silently repeat a partly completed action sequence. A resize, unavailable screen or expired wait also needs review.

Use **F10**, or the alternative Stop shortcut shown by the app, to stop or cancel. Stop before opening chat or typing inside the target. This preview does not enable background gameplay on another desktop.

| Setting or limit | Meaning |
| --- | --- |
| Wait · seconds | 5–600 seconds for a screen checkpoint; default 30 |
| Match · % | 85–99%; default 92. Higher values require a closer match |
| Task size | Up to 20 steps, all taught at the same target-window size |
| Recorded step | Up to 2,000 events and 10 minutes |
| Recording finish | The editor finishes near 1,900 events or 9 minutes 55 seconds, leaving room for releases |

Prefer a better checkpoint crop over lowering the match setting. Animation, changing counters, moving camera views and interface updates can invalidate an old checkpoint. Recapture and practice after changing the target's layout.

## Save and load

Use **Profiles → Browse taught tasks**, or **Saved tasks** in Teach & run, to open the separate taught-task library. **Save current** stores the open teaching draft, including incomplete steps. **Load selected** restores a task while stopped. Loading, importing and opening the Practice pad never start a run.

Taught tasks are separate from the clicker/timer/recording workspace profiles. Saving a regular workspace profile does not save the teaching draft. Windows keeps taught tasks under `%LOCALAPPDATA%\FarmMacro\training`; **Open task folder** opens that location.

Portable taught-task JSON files include the selected screenshot crops, application name, click points and recorded keys. Full captured frames are used temporarily to choose or compare regions; the saved task keeps the small crops. Choose regions without private messages, account details or other sensitive content. Review exported files before sharing them, and keep personal game images and tasks out of public GitHub issues and presets.

## What we need for the first Neverland session

The first live candidate is one **Part-Time reward claim** in the native PC version of The Legend of Neverland. We need:

- The game running in a visible, windowed, unchanged layout.
- An available, unclaimed Part-Time reward and a clear completed/claimed state.
- A short demonstration using Capture start, Record/F8 and Capture result.
- A chance to repeat the same task from its start state; already claimed daily rewards may require the next reset.

Practice the local pad first, then observe this single claim. Dailies, free shop claims and fishing can become separate taught tasks after their start states, actions and completion checks are understood and tested. Game capture/input acceptance, its automation rules and reliable live quest completion have not been verified by this preview.
