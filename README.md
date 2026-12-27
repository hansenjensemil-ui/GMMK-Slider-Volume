# GMMK Slider Volume

Maps the physical slider on the Glorious GMMK Numpad to the Windows system volume. Runs in the system tray.

Tested with firmware **0089** and Glorious Core **2.1**.

## Requirements

- Windows 10/11
- .NET 11 SDK (to build)
- GMMK Numpad connected

## Build

```cmd
dotnet restore
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The executable is created at:

```
bin\Release\net11.0-windows\win-x64\publish\GMMKSliderVolume.exe
```

## Usage

1. Connect your GMMK Numpad.
2. Run `GMMKSliderVolume.exe`.
3. Move the slider slightly when the program starts (so it can detect the correct interface).
4. Move the slider to change system volume.
5. Right-click the tray icon to exit.

## How it works

The GMMK Numpad exposes the slider as a HID device (VID `0x320F`, PID `0x5088`). On startup the program scans all interfaces and automatically finds the one that sends slider data (reports starting with `F8-32-00`). It then reads the absolute position and maps it to the Windows master volume via the Core Audio API.
