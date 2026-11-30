# Flow Macro privacy policy

Effective 30 November 2026. This policy describes the Windows app, including the 2.1 Teach & run preview, and the unchanged Android 1.6 development build published by [William-osei](https://github.com/William-osei/flow-macro).

## Information kept on your device

Flow Macro stores routine names, selected input keys or app package, click/touch points, gesture endpoints and timing settings locally. Windows recordings contain the keys, holds and click points you explicitly record. Android stores the gestures you configure; it does not record arbitrary screen interaction. Start recording or playback only when you intend to use it.

The Windows app checks the selected window and its focus and permission level. In Teach & run, explicitly choosing Capture start, Capture result or Check screen starts a countdown before capturing the focused target's visible content. Playback captures the selected target while comparing taught checkpoints. Full frames are used temporarily in memory to choose or compare regions. Saved taught tasks keep the selected small image crops, target application name, recorded keys, click positions and timing. This feature uses local image matching; it does not perform OCR, record video or understand quest text. An image crop can still contain readable text or personal information visible in the region you choose.

Android's optional AccessibilityService checks the active app package, window identity, bounds and layers to decide whether your configured gesture can run. It can perform taps and swipes after you enable the service and explicitly start a routine. The Android 1.6 build does not inspect or save screen text or take screenshots. Android may describe broader system capabilities in its accessibility warning.

## Network, sharing and payments

The current apps do not send your profiles, taught images or input data to a server. The Android build has no Internet permission. There are no accounts, advertising SDKs, analytics, billing or subscriptions. Neither app automatically uploads personal presets or taught tasks. Importing and exporting a file uses a location you choose; anyone you share it with can inspect its configured routine. A portable taught-task JSON file also contains the selected image crops, which can be viewed using compatible tools.

GitHub downloads, issue reports and Android/Windows system services have their own privacy practices. Information you post in a public GitHub issue is public. Select checkpoint regions without private messages, account information or other sensitive content. Review exported files and diagnostic reports before sharing them. Personal game screenshots and taught tasks are not included in public starter presets or release packaging.

## Your controls

Windows settings are stored under `%LOCALAPPDATA%\FarmMacro`; taught tasks and their saved image crops are under its `training` subfolder. Use **Profiles → Browse taught tasks** to manage those tasks, or close the app before removing local files directly. Taught tasks are separate from regular workspace profiles. Personal portable backups remain wherever you saved them. Android profiles are in app-private storage; clearing the app's storage or uninstalling removes that local storage. Exported files remain until you delete them yourself.

Use Stop to prevent new input and cancel pending teaching capture. Teach & run releases held inputs and stops for review if focus changes during recorded actions. An Android gesture already dispatched may take up to one second to finish. Disable Flow Macro in Android Accessibility settings to revoke gesture access. Loading or importing a profile or taught task does not start a routine.

## Changes and contact

Any future billing, advertising, cloud sync or analytics release will need an updated policy and accurate disclosures before it is offered. Questions can be raised through the [project's issues page](https://github.com/William-osei/flow-macro/issues); do not include passwords, payment details or sensitive recordings there.
