# 3D Pipes

A C# recreation of the classic Windows NT "3D Pipes" screensaver, built on Direct3D 11 via [Vortice.Windows](https://github.com/amerkoleci/Vortice.Windows).

Multiple pipes grow concurrently through a 3D grid, turning at random, capped with rounded ball joints, in a fixed palette of solid colors. A slowly orbiting camera follows a tilted, off-center elliptical path that periodically swoops in close to the structure. A strong overhead point light casts hard-edged shadows and drives glossy Blinn-Phong specular highlights. The whole scene wipes and restarts periodically, just like the original.

## Requirements

- Windows with a Direct3D 11 capable GPU
- .NET 8 SDK

## Building

```
dotnet build
```

This produces a single file, `bin\Debug\net8.0-windows\Pipes.scr` β€” there is no separate `.exe`. A `.scr` is byte-identical to a `.exe`; only the extension differs, and it can be run directly like any other executable.

## Running

`Pipes.scr` behaves differently depending on how it's invoked, matching the standard Windows screensaver contract:

| Invocation | Behavior |
|---|---|
| `Pipes.scr` (no arguments) | Windowed mode β€” a normal resizable window. Handy for development and quick checks. Esc or the close button exits. |
| `Pipes.scr /s` | Real fullscreen screensaver mode on the primary monitor. Cursor is hidden; any key press, mouse click, or mouse movement exits. |
| `Pipes.scr /c` | Opens the settings dialog (see below). |
| `Pipes.scr /p <HWND>` | Preview mode β€” renders embedded into the given window handle. This is how Windows drives the small live thumbnail in Screen Saver Settings; you shouldn't need to invoke it by hand. |

### Installing it as your actual screensaver

Right-click `Pipes.scr` in Explorer and choose **Install**, or open **Settings > Personalization > Lock screen > Screen saver settings**, click **Browse...**, and select the file. Windows will then invoke it with `/p`, `/c`, and `/s` as appropriate.

## Settings

`Pipes.scr /c` opens a small dialog with:

- **Pipe count** (2-16) β€” how many pipes grow concurrently.
- **Growth speed** (50%-300%) β€” how fast pipes extend.
- **Enable shadows** β€” toggles the shadow-map pass; turn off for lower GPU usage.

Settings are saved to `HKEY_CURRENT_USER\Software\Pipes3DScreensaver` and take effect the next time the screensaver, preview, or windowed mode is launched.

## Project layout

- `Program.cs` β€” entry point; parses the screensaver command-line contract and dispatches to windowed/fullscreen/preview/config modes.
- `AppWindow.cs` β€” the window itself, configured differently per mode (bordered/resizable, borderless fullscreen, or embedded child).
- `Renderer.cs`, `Shaders/` β€” the Direct3D 11 pipeline: instanced draws, the shadow-map depth pass, and the lit/shadowed pixel shader.
- `Camera.cs` β€” the orbiting camera.
- `Simulation/` β€” the pipe growth/collision/spawn simulation and grid occupancy tracking.
- `Geometry/` β€” procedural cylinder/sphere mesh generation and GPU buffer types.
- `ScreensaverSettings.cs`, `SettingsDialog.cs` β€” registry-backed settings and their config UI.
- `Win32Interop.cs` β€” the P/Invoke calls needed for fullscreen input handling and preview-window embedding.
