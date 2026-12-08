[Setup]
SetupIconFile=src\MediaCatalogStudioLauncher.ico
AppId=MediaCatalogStudioLauncher
AppName=Media Catalog Studio Launcher
AppVersion=1.3.0
DefaultDirName={localappdata}\Programs\MediaCatalogStudioLauncher
PrivilegesRequired=lowest
OutputDir=dist
OutputBaseFilename=MediaCatalogStudioLauncher_1.3.0_Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
UninstallDisplayIcon={app}\MediaCatalogStudioLauncher.exe
[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\Media Catalog Studio Launcher"; Filename: "{app}\MediaCatalogStudioLauncher.exe"; IconFilename: "{app}\MediaCatalogStudioLauncher.exe"
[Run]
Filename: "{app}\MediaCatalogStudioLauncher.exe"; Description: "Launch Media Catalog Studio Launcher"; Flags: nowait postinstall skipifsilent
