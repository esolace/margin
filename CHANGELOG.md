# Changelog

## 0.5.0-alpha.10 — 2026-12-01

- Keep copied GH1 groups complete and independently movable, including nested groups and native undo.
- Leave empty group names blank. Reveal a title when a new name is entered, while preserving deliberate title hiding and native undo.
- Apply saved defaults to ordinary groups in opened files without replacing custom Margin appearances or saving the source file.
- Preserve fully transparent native label groups instead of adding visible frames.
- Share group appearance rules across GH1 and GH2; expand native copy, movement, persistence and title regression coverage.
- Mac tested; Windows experimental. Rhino 7 remains an unpublished compatibility candidate. See docs/TESTING.md for exact coverage and remaining limits.

## 0.5.0-alpha.9 — 2026-11-16

- Add all 13 Rhino languages across Studio, menus, group editing and feedback. Follow Rhino automatically or save a manual language choice.
- Preserve literal group and preset names when switching languages, including Unicode names.
- Keep translated feedback consistent and recover invalid saved language preferences.
- Fix a crash when Studio closes or is disposed while a timer or browser callback is pending.
- Verify native group workflows, future defaults and full restart persistence on Mac Rhino 8/GH1 and Rhino 9/GH2. Windows remains experimental. Physical canvas title double-click retesting and independent translation review remain incomplete; see the testing record.
- Publish Rhino 8 and Rhino 9 packages. Rhino 7 remains an unpublished compatibility candidate.

## 0.5.0-alpha.8 — 2026-11-16

- Add Rhino 8.21+ packages for Grasshopper 1, compiled against the Rhino 8 SDK and .NET 8. Package Manager selects the correct Rhino version and operating system.
- Keep Rhino 9 packages with both Grasshopper adapters.
- Leave new Studio-created GH1 group names blank, matching the native Group command; visible unnamed headings still display “Group”.
- Support Studio window positioning across Rhino 8 Mac runtime updates.
- Audit host and runtime dependencies before packaging; build both Windows targets in CI.
- Mac tested on Rhino 8.37; Windows remains experimental. See the testing record for exact coverage.

## 0.5.0-alpha.7 — 2026-11-10

- Create GH2 groups with the saved appearance through Studio and the native Group command. Double-click a visible group title to edit its name and styling.
- Hide or restore a group heading in GH1 and GH2. The group picker in Studio can recover a hidden unnamed group. Older appearances keep their headings visible.
- Retain the native GH2 rectangular frame for selection, movement and context menus, including on groups with separated members.

- Apply saved future-group styling to Grasshopper's native Group command, which assigns a standard colour before adding the group. Preserve existing native appearances when copying.
- Match Studio's automatic title contrast and external heading preview to Blob, Rectangles and None.
- Keep component labels clear of group titles, including borderless groups.

- Respect GH1 Box, Blob, Rectangles and None outlines in both drawing and interaction. Freeform titles sit above the native contour; None retains a title without an enclosing frame.
- Keep Box heading bands, accents and corner styling; retain those settings when switching to an outline where they do not apply. Automatic freeform title contrast uses the actual canvas background.
- Display “Group” for unnamed groups on the canvas and in Studio. Preserve blank native names and distinguish a selected unnamed group from future defaults.
- Carry complete GH1 group appearance through copying within and between definitions, independent edits, undo/redo and save/reopen. Promote legacy saved styles before copying.
- Extend native and Studio regression coverage. See the November 10 testing record for GH2 candidate coverage. Interactive Windows testing remains outstanding.

## 0.5.0-alpha.6 — local development

- Keep title colour editable in Studio and the native group editor. Picking a colour switches to custom; Auto restores calculated contrast.
- Add As typed, UPPERCASE, Title Case, Sentence case and lowercase treatments without changing native group names.
- Save casing with group appearance and future defaults. Existing appearances remain As typed.
- Add browser workflow checks to CI and native editor colour/casing persistence checks.

## 0.5.0-alpha.5 — local development

- Fix pasted native groups retaining stale click/selection attributes, restoring heading editing and native ungroup behavior.
- Resolve group colours and heading treatments from shared policy, checked against Studio across light/dark backgrounds, opacity and overrides.
- Share label-session ownership across hosts; retain saved visibility through canvas changes and failures, with explicit retry in Studio.
- Add native copy/paste/rename/ungroup/undo/reopen regression coverage and a workflow-based release checklist.


## 0.5.0-alpha.4 — 2026-11-08

- Share the group edit session between Studio and the native title editor.
- Retain the acknowledged group revision if saving future defaults fails, so Save can be retried.
- Report partial success clearly and allow finishing without saving defaults.
- Avoid duplicate undo records caused by native opacity rounding.
- Keep stale-edit guards and preserve native group membership.

## 0.5.0-alpha.3 — local preview

- Add eight vivid group presets with coordinated title, fill, accent and border colours; retain the eight classic colours.
- Add editable title colour, automatic contrast, size/weight, heading treatments, frame colours, corners and border width.
- Persist the complete group appearance through undo/redo, save/reopen and GH1 future-group defaults; retain legacy styles.
- Match Studio specimens to both native renderers; keep component labels and workspace themes independent.

## 0.5.0-alpha.2 — local preview

- Remember label visibility across files, canvas recreation and application restarts in GH1 and GH2.
- Style native GH1 groups automatically, including Cmd/Ctrl+G; preserve the original group preset frames and separate heading hierarchy.
- Double-click a group heading to edit its native name and colour with undo support.
- Add working Studio group creation and persisted appearance defaults for future native groups.
- Retain explicit existing group colours when defaults change.
- Refresh GH1 group boundaries as members move, including nested groups; keep painting and hit testing on the same current frame.


## 0.5.0-alpha.1 (local preview)

- Add a Groups section with native group naming, colour and opacity editing.
- Add eight independent group colour presets and light/dark previews.
- Add opt-in group headings, accent edges and borders in GH1 and GH2.
- Preserve group membership, persist styles with definitions, and support Undo/Redo.
- Guard against editing a stale group or a different active definition.
- Keep all five component label presets and personal presets unchanged.

Mac native editing, undo/redo, serialization and Studio interactions verified.
Mac/Windows packages built and audited; Windows runtime testing is still unverified.

## 0.4.0-alpha.2

- Add a dedicated Grasshopper 2 renderer and Display menu integration.
- Share Label Studio, installed fonts and personal presets across GH1 and GH2.
- Correct Mac GH2 font sizing to match the Studio preview.
- Restrict GH2 label processing to the visible area and nearby collision bounds.
- Include both host adapters in separate Mac and Windows Yak distributions.
- Protect loaded assemblies with atomic staging and a regression check.
- Publish MIT source, build checks and a public issue tracker.

Mac GH1 and GH2 are tested locally. Windows interactive Rhino behavior remains
unverified. This release is a preview.

## 0.3.0-alpha.1

First public GH1 preview: Label Studio, five built-in styles, installed fonts,
personal preset management, theme import/export, Mac and Windows builds.
