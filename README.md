# pxbHub Viewer (`PxbViewer`)

**Current build:** `2026-12-01`  
**Website & Online Tools:** <https://pxbhub.net>

A lightweight, zero-install Windows desktop viewer for **PixelImage (`.pxi`)** and **PixelBanner (`.pxb`)** files created on pxbHub.net.

---

## Features

- **Full Palette Support:** 8-bit Classic VGA (256), 9-bit Retro (512), 12-bit Amiga (4,096), 16-bit RGB565 (65,536), and 24-bit True Color.
- **Auto-RLE & Raster Rendering:** Binary decompression with inner-gap raster rendering (Full Grid, Horizontal Scanlines, Vertical Lines).
- **Flicker-Free Animations:** Double-buffered rendering (`OptimizedDoubleBuffer`) for smooth `.pxb` playback.
- **Crisp Pixel Scaling:** Nearest-neighbor integer scaling when resizing the viewer window.
- **Drag & Drop + Metadata:** Drop `.pxi` or `.pxb` files directly into the window to inspect dimensions, frame count, and creator signature.
- **1-Click Windows File Association:** Register `.pxi` and `.pxb` in Windows Explorer (`HKCU`, no admin rights required) with custom icons.

---

## Download & Installation

1. Download the latest Windows release (`PxbViewer-win-x64.zip`) from the **[Releases](../../releases)** page on GitHub or via <https://pxbhub.net>.
2. Extract the ZIP archive to a permanent folder on your computer (for example `C:\Apps\PxbViewer\`).
3. Double-click **`PxbViewer.exe`** to launch.
   > **Note on Windows SmartScreen:** Because this is an indie-built executable without a commercial code-signing certificate, Windows SmartScreen may show a prompt on first launch. Click **More info** → **Run anyway** to proceed.
4. *(Optional)* Click **Associate .pxi & .pxb Icons** inside the app so Windows Explorer shows custom icons and opens `.pxi` / `.pxb` files automatically when double-clicked.
   > If you move `PxbViewer.exe` to another folder later, simply click the button again to update the file path.

### Custom File Icons
Place `pxi.ico` and `pxb.ico` in the same folder as `PxbViewer.exe` before clicking **Associate .pxi & .pxb Icons** to assign separate icons to `.pxi` and `.pxb` files.

---

## Building from Source

Requires **.NET 8.0 SDK (Windows)**.

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

---

## About pxbHub.net

pxbHub.net is a zero-dependency pixel graphics platform and Small Web hub built around the compact 16-byte binary `.pxi` (still image) and `.pxb` (animation) formats — featuring an online **pxi Studio**, **pxb Animator**, **Format Converter**, **Interactive Pixel Scenes**, and **The .pxb Swap** banner exchange.

---

## License

MIT License — Created by [BjornEriksson](https://github.com)
