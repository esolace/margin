# Margin

**Labels and groups, with character.**

A visual label studio for Grasshopper: installed fonts, considered colour,
backgrounds, borders and spacing, with personal presets you can keep and reuse.
No extra component is added to your definition.

![Margin Label Studio](docs/images/studio.png)

## Install

In Rhino 8.21 or newer (including Rhino 9), open **PackageManager**, enable **Include prereleases**, search for
**Margin**, and install **0.5.0-alpha.10**. Save your work before restarting Rhino.
In GH1 or GH2, choose **Display → Margin → Open Studio…** and turn labels on.
The label switch is saved automatically. It retains both ON and OFF across definitions, canvas recreation and Rhino restarts. Rendering errors can still pause a faulty overlay without changing that preference.

Rhino chooses the matching version and platform package. Rhino 8 includes
the Grasshopper 1 adapter. Rhino 9 includes both adapters; GH2 must also be
available in your Rhino installation.

## Groups

In GH1 and GH2, select components and use Grasshopper’s **Group** command
or **Group selection** in Studio. Choose a preset or adjust the fill, opacity,
title, border and accents. **Apply to group** updates the selected group.
**Use appearance for future groups** saves the default for new groups on this
computer, including after restarting Rhino.

Double-click a visible title to edit it. Clear the name to leave the canvas
heading empty; Studio still lists the unnamed group as **Group**. Typing a new
name reveals its title. Turn off **Show title** to hide a named heading and reclaim
its space; enable it in Studio to restore the same title.

When you open someone else's definition, ordinary visible groups adopt your
saved group defaults. Existing Margin styling stays intact, and fully transparent
label groups stay transparent. Opening a file never automatically saves it.

GH1 respects **Box**, **Blob**, **Rectangles** and **None**. GH2 keeps its native
rectangular frame, draggable edge and group menu. Copies retain their own
appearance within and between definitions, including after saving and reopening.

## Make it yours

Start with Paper, Ink, Outline, Signal or Petal. Search installed font families,
change the colour and surface treatment, or adjust spacing and visibility.
**+ Save preset** adds a style to **Your presets**, where it can be renamed,
updated or deleted. **Set as default** separately remembers the startup style.
Themes can also be exported and imported as JSON.

The Studio runs offline. Margin has no account requirement or telemetry.
No fonts are bundled. If an imported font is unavailable, an installed fallback
is used. GH1 and GH2 share the local preset library.

## Language

Margin supports all 13 Rhino languages: English, Czech, German, Spanish, French,
Italian, Japanese, Korean, Polish, Brazilian Portuguese, Russian, Simplified
Chinese and Traditional Chinese. Studio follows Rhino's language automatically;
use **Language** to choose another. Your choice is saved across restarts.
Group names and personal preset names stay exactly as you entered them.

## Compatibility

| Host | Mac (Apple Silicon) | Windows |
| --- | --- | --- |
| Rhino 8.21+ · Grasshopper 1 | Tested on Rhino 8.37 | Experimental |
| Rhino 9 · Grasshopper 2 | Tested on Rhino 9.1 | Experimental |
| Rhino 9 · Grasshopper 1 | Tested on Rhino 9.1 | Experimental |

The Rhino 8 package targets .NET 8 and the Rhino 8.21 SDK. Native testing uses
Rhino 8.37.26307.15002 with its bundled .NET 10 runtime; older Rhino 8 builds
have not been tested interactively. Update Rhino 8 if Margin does not appear.
Rhino 9 Mac packages require Rhino 9.1; Windows packages require build
9.0.26300 or newer. Both use .NET 10.
.NET Framework mode and Linux are not supported. Windows builds and package
checks are automated; interactive Windows testing is pending.
Mac testing covers all 13 manual language choices, automatic selection in an
English Rhino host, native group workflows and full restart persistence. Physical
canvas title double-click targeting could not be reverified reliably with the
automation tool; the native title handler and editor passed. Independent
native-speaker review is pending. Rhino 7 is not part of this public release.
See [testing status](docs/TESTING.md) for coverage and remaining limits.
A native Rhino/GH2 font-processing crash was reproduced on a large migrated
definition with Margin removed; the testing notes describe the evidence and
recovery workaround.

Your presets stay in your user account:

- Mac: `~/Library/Application Support/Margin/`
- Windows: `%APPDATA%\Margin\`

Uninstalling Margin does not remove `presets.json`, `theme.json` or `preferences.json`.
Disable other component-label overlays to avoid duplicated labels.

## Build and contribute

[Build instructions](release/BUILDING.md) · [Contributing](CONTRIBUTING.md) ·
[Report a bug](https://github.com/esolace/margin/issues) · [Changelog](CHANGELOG.md)

MIT licensed. Source, Studio design and the Margin icon are included under the
[MIT license](LICENSE). Rhino, Eto and operating-system libraries are supplied
by the host and are not redistributed. The Yak package includes a source archive.
