<!-- markdownlint-disable MD033 MD041 -- the logo, centered screenshot and <ins> need inline HTML on GitHub -->
<img src="docs/icon-180.png" alt="MIQ-Win icon" width="60" height="60">

# MIQ-Win: Medical Image QuickLook for Windows

MIQ-Win is a lightweight plugin for the [**Windows QuickLook**](https://github.com/QL-Win/QuickLook) implementation. It previews medical volume images in research formats. Press **Space** on a supported file in Explorer (or any QuickLook-enabled host) to instantly get an **interactive orthogonal slice view** (coronal, sagittal, axial) alongside a metadata panel:

<div align="center">
  <img src="docs/MIQ-Win_screenshot.webp" alt="MIQ-Win preview: coronal, sagittal and axial slices with a metadata panel" width="70%">
</div>

MIQ-Win is the Windows counterpart to [**MIQ**](https://github.com/marcoduering/MIQ), the macOS Quick Look extension, and reimplements the core functionality in C#.

## Main Features and Supported Formats

- **Instant, interactive preview** — press Space in Explorer for the 2×2 orthogonal slice and metadata view
- **Built for speed** — native [libdeflate](https://github.com/ebiggers/libdeflate) gzip decompression, and multi-volume NIfTI (and large uncompressed split-format files) that preview their first volume without waiting for the rest
- **4D support** — scrub through timepoints/volumes interactively
- **Segmentation coloring** — including automatic label-color detection for FreeSurfer-style parcellations
- **Interactive controls** — slice scrolling, linked crosshairs, and window/level adjustment right in the preview
- **Fully configurable** — orientation, intensity windowing, segmentation palette, axis-label and crosshair colors, and metadata panel content/order, from a plain-text settings file
- **No admin rights required** — installs into QuickLook's own plugin folder

Supported formats:

- :white_check_mark: **NIfTI-1 & NIfTI-2** — `.nii`, `.nii.gz`
- :white_check_mark: **FreeSurfer** — `.mgh`, `.mgz`, `.mgh.gz`
- :white_check_mark: **MRtrix** — `.mif`, `.mif.gz`
- :white_check_mark: **NRRD** — `.nrrd` *(`raw` and `gzip` encodings)*
- :white_check_mark: **ITK MetaImage** — `.mha` *(raw or zlib-compressed data)*
- :test_tube: **Split formats** *(experimental)* — header plus a separate data file:
  - **NRRD** — `.nhdr` + data file
  - **ITK MetaImage** — `.mhd` + `.raw`/`.zraw`
  - **Analyze 7.5 & NIfTI-1 pair** — `.hdr` + `.img` (or `.img.gz`)

Most formats are supported uncompressed and gzip-compressed. The plugin determines the format from the file extension, so it is **important that files have the correct extensions**. Compound extensions like `.nii.gz` work directly — the plugin matches by path suffix, independent of Windows file associations.

> [!NOTE]
> Split-format support is **experimental**. It has been tested less widely than the single-file formats; please [report](https://github.com/marcoduering/MIQ-Win/issues) files that fail to preview or look wrong.

**Split formats** (a header plus a separate data file) preview from **either file**: press Space on the `.hdr`, `.mhd` or `.nhdr`, or on its data file. A data file (`.img`, `.raw`, …) is only previewed when a header with the same name sits next to it and points at it, so camera RAW files, disk images and the like are left to other viewers. The data file must be in the header's folder or below it. Data split across several files (`LIST`, numbered patterns) is not supported. Plain Analyze files carry no reliable orientation and are shown as stored.

## Installation & Updates

**Requires [QuickLook](https://github.com/QL-Win/QuickLook/releases)** 4.5 or newer installed on Windows 11! Once QuickLook is installed:

1. 👉 **[Download the latest plugin release (`QuickLook.Plugin.MIQ.qlplugin`)](https://github.com/marcoduering/MIQ-Win/releases/latest/download/QuickLook.Plugin.MIQ.qlplugin)**
   [![Latest Release](https://img.shields.io/github/v/release/marcoduering/MIQ-Win)](https://github.com/marcoduering/MIQ-Win/releases/latest)
2. With QuickLook running, press **Space** on the `.qlplugin` file and then **"click here to install this plugin"**.
3. **Restart QuickLook**.
4. Press **Space** on any supported file in Explorer.

### Updating

Repeat the Install procedure with the new plugin version. Your settings are preserved across updates.

Starting with 1.8.0, version numbers are aligned with [MIQ](https://github.com/marcoduering/MIQ) for macOS: the first two numbers mark the same feature release on both platforms. The last number counts platform-specific fixes and can differ.

### Uninstall

1. **Quit QuickLook** (tray icon → *Quit*) — the plugin DLL is locked while it runs.
2. **Delete the `QuickLook.Plugin.MIQ` folder** from QuickLook's plugin directory (exact location varies by QuickLook version and install type).
3. **Restart QuickLook.**

This does **not** remove your settings, which live in QuickLook's data folder. To delete them too, right-click the QuickLook tray icon → **Open Data Folder** and delete `MIQ.settings.ini`.

## Usage

MIQ-Win is a lightweight convenience tool for quickly inspecting medical image files directly from Explorer. It prioritizes speed and ease of use over advanced visualization, and is not meant to replace dedicated medical image viewers.

Press **Space** on any supported file to get an instant preview. Navigate between files with the arrow keys, as with any other QuickLook plugin.

The preview is interactive:

- **Scroll** the mouse wheel over any pane to move through that plane's slices.
- **Click** (or drag) in a pane to set the focus point; all three planes link to it, with crosshairs marking the spot. The metadata panel then shows the voxel value and the voxel index (in the file's own axis order, counted from 0) under the crosshair.
- **Right-click + drag** to adjust the intensity window/level (brightness/contrast).
- **Alt + scroll** to step through volumes of a 4-D series.

Clicking or dragging in the preview leaves keyboard focus with your file manager, so the arrow keys keep switching files. Clicking QuickLook's title bar still focuses QuickLook, as usual.

### Customization

Preferences live in a plain-text **`MIQ.settings.ini`** — adjust intensity scaling, view orientation, segmentation coloring, axis-label colors, and the metadata panel (content and order of items). Changes apply on the next preview, no restart required. The file is kept in QuickLook's data folder so it survives updates; to open that folder, right-click the QuickLook tray icon and choose **Open Data Folder** (your `MIQ.settings.ini` is inside). A `MIQ settings location.txt` breadcrumb in the plugin folder also points to it.

### Orientation

By default, MIQ-Win displays data **as stored on disk**, without reorienting. Images may appear upside down, mirrored, or rotated depending on acquisition. This is by design, so you can inspect the raw data as-is. For files that carry orientation metadata, two canonical anatomical views are also available via the `Orientation` key in `MIQ.settings.ini`:

- **stored** (default): render axes exactly as stored.
- **neurological**: canonical anatomical view, patient-LEFT on the viewer's left (coronal/axial).
- **radiological**: same, but patient-LEFT on the viewer's right.

Files without orientation metadata always fall back to the stored view.

### Segmentation coloring

**Integer label maps** (segmentations) are colored per label rather than shown as grayscale. Controlled by the `SegmentationColors` key in `MIQ.settings.ini`:

- **auto** (default): detected label volumes are colored. **FreeSurfer** segmentations (`aseg`/`aparc`) use their canonical colors; other label maps get distinct per-label colors. A binary mask (single label) is shown white.
- **random**: as auto, but always uses per-label colors (never the FreeSurfer palette).
- **off**: grayscale for every file.

Detection is conservative, so ordinary intensity images stay grayscale.

> [!NOTE]
> `auto` is the default for **new installations only**. If you are upgrading and already have a `MIQ.settings.ini`, it keeps your existing setting — set `SegmentationColors = auto` yourself to enable coloring.

### Performance

Uncompressed files load instantly. All gzip-compressed files (`.nii.gz`, `.mgh.gz`/`.mgz`, `.mif.gz`) are decompressed with native [libdeflate](https://github.com/ebiggers/libdeflate) — far faster than .NET Framework's built-in gzip. Multi-volume NIfTI previews even quicker because only the **first volume** is shown for the initial view — for every `.nii.gz`, and for uncompressed `.nii` over 150 MB (likewise for uncompressed split-format data files over 150 MB). This is especially helpful on slow or network storage, where the preview appears without waiting for the whole file, and you can flick through many large files seeing just the first volume of each. The remaining volumes load on demand the first time you use the volume scrubber. Very large `.mgz` or `.mif.gz` files are decompressed in full up front, so they may take a few seconds. Extremely large 4-D series (over ~2 GB) are previewed using their first volume only — the metadata panel notes this and the volume scrubber is hidden.

## Active Development

MIQ-Win is free and open source, in active development, and was created with the support of AI coding agents. Report issues or feature suggestions via [**GitHub Issues**](https://github.com/marcoduering/MIQ-Win/issues), or see [CONTRIBUTING.md](./CONTRIBUTING.md) to contribute. If MIQ-Win is useful to you, consider [**sponsoring the project**](https://github.com/sponsors/marcoduering) (entirely optional, always appreciated).

## Disclaimer & License

MIQ-Win is provided "as is" under the [MIT License](./LICENSE), without warranty of any kind, express or implied. The authors and contributors accept no liability whatsoever for any direct, indirect, incidental, special, or consequential damages arising from the use or inability to use this software, including but not limited to data loss, incorrect image rendering, or any decisions made on the basis of previews generated by this tool.

MIQ-Win bundles third-party components ([libdeflate](https://github.com/ebiggers/libdeflate) and .NET Framework BCL backports, all MIT-licensed) and builds against the MIT-licensed [QuickLook.Common](https://github.com/QL-Win/QuickLook) host API. Their copyright and permission notices are reproduced in [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md), which is included in every release package.

> [!CAUTION]
> This software is **<ins>not</ins> a medical device and is <ins>not</ins> intended for diagnostic use**. It is a developer and researcher convenience tool only. Do not use it to make clinical decisions.
