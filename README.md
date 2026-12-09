# Windows Toolbox

Windows Toolbox lives in the Windows notification area. Right-click its icon to run a repair or exit. If you don't see it, check the hidden icons arrow next to the clock. Launching Windows Toolbox again while it is running keeps the existing tray icon.

## Launch at sign-in

Right-click the tray icon and choose **Settings…**. Check **Launch Windows Toolbox when I sign in** and select **Save**. The option is off by default and applies to your Windows account. Clear the checkbox and save to turn it off.

Keep the executable where you want it to live before enabling this option. If you move it or switch to a new copy, open Settings in that copy and save again to update the startup path.

## Restart the speaker amplifier

Choose **Restart speaker amplifier** and approve the Windows administrator prompt. The action runs `pnputil /restart-device "ACPI\CSC3551\1"`, the recovery confirmed on this Dell XPS 15 9530. Playback may briefly stop. Replay the same clip to check whether the bass returns.

The tray app runs as a regular user. Windows requests administrator access for each repair. Use the menu whenever you need it.

## Build and run

Install the .NET 10 SDK with Windows Desktop support, then run:

```powershell
dotnet run --project WindowsToolbox.csproj
```

To make a portable Windows x64 build for a machine with the .NET 10 Desktop Runtime:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

Run `WindowsToolbox.exe` from `bin/Release/net10.0-windows/win-x64/publish/`.

## Add a repair

Add a menu label, a Windows system executable, its fixed arguments, and a completion message to the `Repairs` list in `Program.cs`. The tray handles the elevation prompt, prevents overlapping repairs, and reports completion or failure. For a repair that needs multiple steps, extend the action runner once the recovery steps are known.
