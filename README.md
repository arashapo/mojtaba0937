# AlphaCode Windows Installer

A lightweight, multi-step Windows setup wizard for installing an AlphaCode package from a ZIP archive supplied by the user.

## Design
- Native Windows 11 DWM system backdrop (real Acrylic-style desktop blur where supported; graceful fallback on older Windows).
- Dark glass visual language, custom wizard navigation, progress feedback.
- WPF / .NET 8, x64, self-contained single-file publish.

## Important
This project does **not** bundle AlphaCode or download it from an unverified source. Select the official or otherwise trusted AlphaCode Windows ZIP package yourself. The installer checks that the archive contains `alphacode.exe` before copying files.

## Build
The GitHub Actions workflow builds a self-contained EXE for Windows x64 and uploads it as an artifact.

For a local build with .NET 8 SDK on Windows:
```powershell
dotnet publish .\src\AlphaCodeGlassInstaller.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Output: `src\bin\Release\net8.0-windows\win-x64\publish\AlphaCodeGlassInstaller.exe`

## Install flow
1. Welcome and compatibility note.
2. Select a trusted AlphaCode ZIP package.
3. Choose destination folder.
4. Review choices.
5. Extract, verify and install; optionally create a desktop shortcut and add the install folder to the current user's PATH.

The installer never edits AlphaCode provider credentials or API keys.
