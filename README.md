# Windows Toolbox

Windows Toolbox lives in the Windows notification area. Right-click its icon to run a repair or exit. If you don't see it, check the hidden icons arrow next to the clock. Launching Toolbox again keeps the existing tray icon.

## Audio repairs

- **Restart speaker amplifiers** lists present Windows multimedia devices that identify as audio or speaker amplifiers, including the Cirrus Logic amplifier found on the Dell XPS 15 9530. Pick a device by name, or choose **Restart all speaker amplifiers** if there are several. Windows may expose multiple physical amplifiers through one device, or may not expose an amplifier separately from the audio controller.
- **Restart audio services** restarts Windows Audio Endpoint Builder and Windows Audio, and restores their previously running dependent services. This can include a vendor audio service such as Realtek Audio Universal Service.

Both actions briefly interrupt audio and request administrator approval. Replay the same audio after a repair to check the result. Neither action schedules a reboot.

## Launch at sign-in

Right-click the tray icon and choose **Settings…**. Check **Launch Windows Toolbox when I sign in** and select **Save**. The option is off by default and applies to your Windows account. Clear the checkbox and save to turn it off.

Keep the executable where you want it to live before enabling this option. If you move it or switch to a new copy, open Settings in that copy and save again to update the startup path.

## Build and run

Install the .NET 10 SDK with Windows Desktop support, then run:

```powershell
dotnet run --project WindowsToolbox.csproj
```

To make a portable Windows x64 build for a machine with the .NET 10 Desktop Runtime:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

Run WindowsToolbox.exe from bin/Release/net10.0-windows/win-x64/publish/.

## Add a repair

Add the tray menu action in Program.cs and use the shared repair runner to request administrator access, prevent overlapping repairs, and show completion or failure. The audio repair commands live in AudioRepairs.cs.
