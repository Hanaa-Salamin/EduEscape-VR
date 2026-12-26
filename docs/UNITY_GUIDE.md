# Unity Guide

## Structure (`vr-app/Assets/EduEscape`)
| Folder | Content |
|---|---|
| `Scripts/Api` | HTTPS client, connection settings, certificate check, reply validation |
| `Scripts/Managers` | `GameManager` (start and end), `ContentService` (device texts) |
| `Scripts/Devices` | Grabbing, return to the stand, information button logic |
| `Scripts/Quiz`, `Scripts/Door`, `Scripts/UI` | Quiz states, exit door, panels |
| `Editor` | Tools that generate the room, models, prefabs and UI |
| `Generated`, `Prefabs` | Output of those tools; do not edit by hand |
| `Tests` | Edit Mode and Play Mode tests |

## Editor menu "EduEscape"
| Item | Effect |
|---|---|
| 1. Build Lab Scene | Creates the lab again. Replaces only the `EduEscapeLab` object and generated assets; can be repeated |
| 2. Bake Lighting | Needed after item 1 |
| 3. Validate Scene | Missing scripts, references, materials, device count, build settings |
| 4. Save Preview Pictures | Writes `docs/images` |
| 5. Apply Player Settings | App name, id, HTTPS only, Quest only |
| 6. Build Android APK | Writes `vr-app/Builds/EduEscapeVR.apk` |

## Connection settings
`scripts/configure-unity-api.ps1` writes `Assets/StreamingAssets/api-config.json` (example: `docs/api-config.example.json`).

| Field | Meaning |
|---|---|
| `editorBaseUrl` | Used in the Unity Editor |
| `deviceBaseUrl` | Used on the headset. `localhost` there means the headset itself, so this must be the computer's network address |
| `certificateSha256` | Fingerprint of `web/certs/server.crt`, the only self-signed certificate that is accepted. Leave empty for a server with a public certificate |
| `timeoutSeconds` | 2 to 60 |

Only HTTPS addresses are accepted. The file is not in Git, because it belongs to one computer.

**Change the address without a new build:** put an edited `api-config.json` on the headset at
`/sdcard/Android/data/com.eduescape.vr/files/api-config.json`; it wins over the built-in file.

## Mouse and keyboard (no headset)
`DesktopPlayer` starts by itself with Play in the Editor and in the Windows program. Click the Game view once.
It is not used when a headset is active and is not part of the Quest app. `DesktopTests` plays a whole game with it.

| Key | Action |
|---|---|
| `W A S D` | Walk |
| Mouse or arrow keys | Look around |
| `E` | Pick up the device in front of you, put it back, or start the quiz at the EXIT door |
| `I` | Open or close the information of the device in your hand |
| `R` | Turn the device |
| `1 2 3 4`, `Enter` | Choose an answer, next question or submit |
| Left click | Press what is in the middle of the picture |
| `Esc` | Pause |

To test the VR controllers without a headset, switch on Unity's simulator: Project Settings > XR Plug-in Management >
XR Interaction Toolkit > use the XR Interaction Simulator in scenes. `DesktopPlayer` then stays off. `KeyboardTests` covers the simulator.

## Windows program and zip files for teammates
Menu **EduEscape > 7. Build Windows Program** writes `vr-app/Builds/Windows`. Then `scripts\make-packages.ps1` makes both zip files
in `EduEscape-Packages` next to the project folder. It stops if a password from `.env`, a key or a certificate would be included.
On the other computer `START.bat` starts a separate server (`laptop/docker-compose.yml`, ports 9443 and 9081) with its own random passwords
and connects the game to it. Instructions in Arabic: `laptop/GUIDE-AR.html`.

On the headset: **grip** picks up a device or selects the door, **trigger** presses panel buttons, **left stick** walks,
**right stick** turns and teleports.

## Android build
Start the server, run `configure-unity-api.ps1`, close Unity, then:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-android.ps1
```

The menu item **EduEscape > 6. Build Android APK** does the same inside the Editor. The result is
`vr-app/Builds/EduEscapeVR.apk`. The first build takes about 12 minutes, later ones less.

## Meta Quest
1. Turn on developer mode for the headset in the Meta Horizon phone app, connect USB, accept the prompt in the headset.
2. Install (`adb.exe` is in Unity's `AndroidPlayer\SDK\platform-tools` folder):

```powershell
adb install -r vr-app\Builds\EduEscapeVR.apk
```

3. Network, one of:
   - **Wi-Fi:** headset and computer on the same network. On the development computer Windows Firewall blocks Docker on networks
     marked *Public*, and the current network is marked Public. On a home network that you trust, set it to *Private* in
     Windows Settings > Network. Do not turn the firewall off. University networks often block device-to-device traffic.
   - **USB (simplest for a demonstration):** build after `configure-unity-api.ps1 -Usb`, then run:

```powershell
adb reverse tcp:8443 tcp:8443
```

4. The app is in the headset's library under *Unknown sources*, "EduEscape VR".

| Problem | Cause |
|---|---|
| "Setup needed" | `api-config.json` missing or not HTTPS when the app was built |
| "Connection problem" in the headset only | Other network, firewall, or the computer's address changed |
| "Connection problem" everywhere | Server not running, or a new certificate: run the configure script again |
