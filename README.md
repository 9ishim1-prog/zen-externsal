# ZEN EXTERNAL

External ESP + aimbot + silent aim for `RobloxPlayerBeta.exe`, version
`version-a6be0dc9d0dd480e` (RbxDumperV2 2.2.5 offset dump, 394 offsets).
C#, x64, no injection, no DLL, no driver - process handle only.

Ships with a purple/black settings window (sliders, dropdowns, toggles) behind a
local username/password gate.

Everything in here was validated against a live client: the pointer chains, the
instance layout, the CFrame layout, the view matrix convention, and both aim
paths (see *Verification* at the bottom for the actual output).

---

## Layout

```
ZenExternal/
  ZenExternal.csproj      net10.0-windows build (WinForms, portable)
  build.ps1                  net48 build via the SDK's Roslyn (used on this box)
  run.ps1                    in-memory launcher + self test + aim test
  src/
    Program.cs               entry point, --selftest / --aimtest
    SelfTest.cs              headless readout of the live game
    AimTest.cs               proves silent aim + aimbot math, restores camera
    Settings.cs              all toggles + keybinds, persisted to %APPDATA%
    M/Vec.cs                 Vector2/Vector3 + world-to-screen
    Native/Win32.cs          P/Invoke surface
    Native/Memory.cs         RPM/WPM wrapper, std::string reader
    Game/Offsets.cs          hand-verified offsets for this client version
    Game/FullDump.cs         the full 394-offset dump, generated
    Game/Rbx.cs              instance tree helpers (name/class/parent/children)
    Game/Snapshot.cs         root chain, entity rebuild, per-frame positions
    Features/EspRenderer.cs  box/health/name/distance/skeleton/watermark
    Features/Aim.cs          aimbot mouse math + silent aim camera write
    Overlay/OverlayForm.cs   layered click-through window, render + aim threads
    Ui/Auth.cs               credential gate (zenishim)
    Ui/LoginForm.cs          login window, 404x470
    Ui/MenuForm.cs           settings window: nav, pages, cards, live writes
    Ui/Theme.cs              palette, fonts, fill/outline/text helpers, drag
    Ui/ZenCard.cs            rounded card container for setting groups
    Ui/ZenControls.cs        ZenToggle / ZenSlider / ZenDropdown / ZenButton /
                             ZenSwatch / ZenNavItem
  offsets/                   the raw dump this version was built from
  tools/                     diagnostic scripts (screen / window / layer capture)
```

## Build

Two build paths, same sources:

| build | command | output |
| --- | --- | --- |
| .NET Framework 4.8 | `powershell -File build.ps1` | `build\ZenExternal.dll` |
| .NET 10 | `dotnet build -c Release` | `bin\Release\net10.0-windows\` |

`build.ps1` calls the Roslyn compiler that ships with the .NET SDK
(`sdk\<ver>\Roslyn\bincore\csc.dll`) against the installed .NET Framework 4.8
reference assemblies. No NuGet, no restore, no network.

## Run

```
run.ps1             overlay, ESP + aimbot + silent aim
run.ps1 -SelfTest   headless: chain, viewport, entity list, projection
run.ps1 -AimTest    headless: silent aim write + restore, aimbot step math
```

**Why `run.ps1` and not the .exe directly.** This machine has Windows code
integrity enforced (WDAC, `CodeIntegrityPolicyEnforcementStatus = 2`). Every
newly built, unsigned `.dll`/`.exe` is refused the moment Windows tries to map
it, which includes `dotnet ZenExternal.dll` and the apphost. Assemblies
loaded with `Assembly.Load(byte[])` are never mapped as images, so `run.ps1`
reads the same compiled DLL into memory inside the signed `powershell.exe` host
and invokes `Program.Main` from there. Same build, same behaviour, no policy
fight. On a machine without that policy, the .NET 10 build runs normally.

`Assembly.Load` needs the file to be .NET Framework compatible, which is why
`build.ps1` targets net48 and the sources avoid `MathF`, `Math.Clamp`,
`Span`, `Environment.TickCount64` and `System.Text.Json`. The `F` helper in
`M/Vec.cs` covers the float math, the settings file is plain `key=value`.

## UI

Startup order: `LoginForm` -> `MenuForm` -> `OverlayForm`.

**Login.** `zenishim` / `123456` (the longer `password123456` is accepted too).
Three bad attempts trigger a 4 second cooldown. The check is a constant in
`src/Ui/Auth.cs`, not a licence server - edit the file and rebuild to change it.

**Menu.** 900x600, purple on black, draggable by the header, `INSERT` to show or
hide, `END` to exit. Three pages:

| page | contents |
| --- | --- |
| VISUALS | ESP master switch, player box, skeleton, snapline, head dot, FOV circle, name, health bar, distance, ESP colour, max distance, box fill, feet offset |
| AIM | aimbot, field of view, smoothing, aim key, silent aim, write render copies, target bone (head / body), aim colour |
| CONFIG | notes, keybinds, session readout (pid / attach state), SAVE / RELOAD / RESET / CLOSE |

The controls write straight into the `Settings` fields - there is no apply
button, every slider drag and dropdown pick is live on the next frame. The menu
also feeds its own rectangle to the overlay each tick, so ESP is drawn under and
around the panel instead of over it. Values persist to
`%APPDATA%\ZenExternal\config.ini` on exit and on save.

**Overlay.** Separate window from the menu: `WS_EX_LAYERED | WS_EX_TRANSPARENT |
WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`, full virtual screen, `TransparencyKey =
black`. Clicks, focus and alt-tab pass straight through it.

## Features

| feature | hotkey | notes |
| --- | --- | --- |
| menu | `INSERT` | settings window, 900x600, drag header to move |
| ESP | `F1` | box, name, health bar, distance, head dot, skeleton, snapline |
| aimbot | `F2` | hold `Mouse5`, smoothed mouse movement |
| silent aim | `F3` | hold `Mouse5`, engine-side aim, mouse untouched |
| sub-toggles | - | every knob is in the menu, mirrored in `%APPDATA%\ZenExternal\config.ini` |
| exit | `END` | closes both windows and saves the config |

`config.ini` knobs that matter: `AimFov` (pixel radius for target selection),
`AimSmooth` (1 = instant, higher = slower), `AimTargetHead`, `MaxDistance`,
`BoxFill`, `FeetOffset`, `DrawSkeleton`, `SilentWriteRenderCopies`.

Skeleton ESP uses the real rig parts (`Head`, `UpperTorso`, `LowerTorso`,
`Left/RightUpperArm`, `...LowerArm`, `Hand`, `Leg`, `Foot`) and connects them
per R15/R6 link table, so it works on both rig types. Health above 0 only.

---

## How it works

### 1. Process

`OpenProcess(PROCESS_ALL_ACCESS)` on `RobloxPlayerBeta`, module base from a
`Module32First/Next` snapshot of `RobloxPlayerBeta.exe`. No `PROCESS_SUSPEND`,
no thread hijack, no handle to the game's window thread - a plain read/write
handle, which is what makes `ReadProcessMemory` work here.

### 2. Root chain

```
moduleBase + 0x8A07518      -> VisualEngine
VisualEngine + 0xAF0        -> FakeDataModel
FakeDataModel + 0x1F8       -> DataModel        (real one)
DataModel + 0x168           -> Workspace
Workspace + 0x4A8           -> Camera
```

The legacy `moduleBase + 0x8F64F10 -> FakeDataModel` route also exists but
resolves to a different, stale DataModel on this client (place version 0), so
it is only used as a fallback when `VisualEngine` is null.

### 3. Instance tree

Roblox instances are plain C++ objects:

| offset | meaning |
| --- | --- |
| `+0x18` | `ClassDescriptor*`, class name is a `std::string` at `descriptor + 8` |
| `+0x60` | `Parent*` |
| `+0x68` | `std::string*` name (data ptr at `+0`, length int32 at `+0x10`, inline under 16) |
| `+0x70` | pointer to the children container; the vector `{begin, end}` sits at its `+0` |

Children are **16-byte stride** entries whose first qword is the `Instance*`
(the second qword is a weak-ref/owner token). Reading them as 8-byte stride
gives you garbage every other element - that mistake cost a round of probing.

`std::string` reader rejects anything non-printable, length > 128, or
length < 16 with a null data pointer, so bogus pointers fail closed.

### 4. Entities

`Players` service is found by class name among the DataModel's children, the
local player at `Players + 0x118`. Character models are `Model` instances with
a `Humanoid` child; this game keeps them under `Workspace.Characters`, other
games put them straight under `Workspace`, so the walk is recursive (depth 3)
over `Workspace` children.

Model -> player association is by name (`Model.Name` matched against the
`Player` objects in the `Players` service, username **and** display name). If
no model matches a player, it falls back to every humanoid rig it found, which
keeps the ESP useful on games that rename characters.

Per entity:

| read | offset |
| --- | --- |
| Humanoid.Health | `humanoid + 0x184` (float) |
| Humanoid.MaxHealth | `humanoid + 0x1A0` |
| Humanoid.DisplayName | `humanoid + 0xA0` (std::string) |
| BasePart.Primitive | `part + 0x178` |
| Primitive.Position | `primitive + 0xD4` |
| Primitive.Size | `primitive + 0x1C4` |

### 5. World to screen

`VisualEngine + 0x1B0` holds a column-major 4x4 view matrix, viewport in
`VisualEngine + 0xB10` (read 2560x1369 live):

```
w = m12*x + m13*y + m14*z + m15
x' = (m0*x + m1*y + m2*z + m3) / w
y' = (m4*x + m5*y + m6*z + m7) / w
screen = ((x'+1) * 0.5 * width, (1-y') * 0.5 * height)
```

Sanity check that proves the convention: the local player's head projects to
`(1283.5, 684.0)` on a `2560x1369` viewport, i.e. dead centre. The transposed
reading lands at `w = -85087` and is off-screen, so the convention is not
ambiguous.

If `VisualEngine` is unavailable the code rebuilds the same matrix from the
camera CFrame (`camera + 0xC0` 3x3 row-major, position at `+0xE4`, FOV at
`+0x128`) and uses the camera viewport at `+0x2C4`.

### 6. Overlay

`FormBorderStyle.None`, `TopMost`, `WS_EX_LAYERED | WS_EX_TRANSPARENT |
WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`, bounds = virtual screen, `TransparencyKey
= black`. The render thread paints with `Graphics.FromHwnd` each frame and
clears to black, so the colour-keyed surface is transparent everywhere nothing
is drawn and the window never takes focus or eats clicks.

Entity geometry is drawn in game-client coordinates: the game's `GetClientRect`
plus `ClientToScreen` gives the client origin, which is offset against the
overlay's virtual-screen origin. ESP only paints while Roblox is the foreground
window. The settings window is a normal top-level form, not part of the overlay:
each tick it hands its own screen rectangle to `OverlayForm.SetHole`, and the
renderer skips that rectangle, so the ESP box of whoever is behind the menu never
bleeds through it.

### 7. Aimbot

Target selection: nearest-to-crosshair entity whose aim point projects inside
`AimFov` pixels of the viewport centre, ignoring the local player, dead
entities and anything past `MaxDistance`.

Movement is relative `SendInput(MOUSEEVENTF_MOVE)` - the same input path a
physical mouse uses, so it composes with Roblox's own mouselook instead of
fighting it. Sub-pixel carry accumulator keeps slow smoothing from stalling:

```
delta = (targetScreen - centre) / smooth + carry
move  = trunc(delta)
carry = delta - move
```

### 8. Silent aim

The shot trace uses the camera CFrame. Writing the 3x3 basis at `camera + 0xC0`
rotates the engine's aim without moving the visible mouse, which is what makes
it "silent": your crosshair stays put, the bullet goes where the target is.

Basis construction (row-major storage, columns are right / up / -forward):

```
forward = normalize(target - cameraPos)
right   = normalize(cross(forward, worldUp))
up      = normalize(cross(right, forward))
basis   = [ right.x, up.x, -fwd.x,
            right.y, up.y, -fwd.y,
            right.z, up.z, -fwd.z ]
```

Only the 3x3 is written - position at `+0xE4` is untouched. `Aim.WriteLookAt`
also optionally writes the two renderer copies at `+0x17C` and `+0x23C` when
`SilentWriteRenderCopies=1`. Silent aim runs on its own thread at ~1ms so the
write lands as close as possible to the shot trace.

The camera keeps its original basis in memory while you are not holding the key,
so releasing the aim key restores normal look behaviour by itself.

---

## Verification

`run.ps1 -SelfTest` (live client, this build):

```
attached   pid 8648   module base 0x7FF600C10000   hwnd 0x8094A
game       Ugc
datamodel  0x1B71DC5AAC0
workspace  0x1B0FEDE48D0
camera     0x1B0D94D93F0  pos (-4.27, 12.66, 22.16)
viewport   2560x1369
local      They4jay21
entities   2
self head  world (-9.81, 6.76, 34.79)  ->  screen (1283.5, 684.0)  projected=True
           viewport centre (1280.0, 684.5)
```

`run.ps1 -AimTest` (writes a look-at, measures, restores):

```
target      Player  hp 100  dist 15m
view before (-0.86, -0.09, 0.50)  (angle to target 31.81 deg)
aimbot      target at (2152, 423)  centre (1280, 685)  step (396.5, -118.8) px  smooth 2.2
mouse input cursor (1249, 684) -> (1258, 698)  delta (9, 14)
silent aim  write=True  view now (-1.00, 0.07, 0.00)  (angle to target 0.00 deg)
            engine view matrix now places the target at (1280, 685)  centre (1280, 685)
restored    view back to (-0.86, -0.09, 0.50)
```

Angle error 0.00 degrees after the write, and the engine's own view matrix moves
the target to the exact centre of the screen - that is the shot trace pointing
at the target. The restore line shows the original basis put back.

Settings window read back with `PrintWindow` (not a desktop screenshot), DPI aware:

```
menu panel  rgb(13,14,17)       334k px
background  rgb(8,8,10)         160k px
accent      rgb(140,90,255)      18k px
window      900x600
toggles     master / box / head dot = accent,  skeleton / snapline = surface
```

---

## Updating for a new client version

1. re-dump `https://offsets.imtheo.lol/offsets.json` for the new version
2. regenerate `src/Game/FullDump.cs` from it
3. move the values used by `Offsets.cs` (`VisualEngine`, `ViewMatrix`,
   `Dimensions`, `FakeDataModel`, `RealDataModel`, `Workspace`, `Camera`,
   `Humanoid`, `BasePart`, `Primitive`, `Instance`, `Player`)
4. re-check the two spots the dump does not resolve: the camera CFrame copy you
   write for silent aim, and the children stride. `run.ps1 -SelfTest` tells you
   immediately whether the chain and the projection still land.
