# Installation for Windows

## Base plugin

1. Close the game. Back up your existing RoadTest files and use a separate Story Mode save.
2. Install a **RAGE Plugin Hook** build matching your GTA V Enhanced executable. See the [Enhanced Preview package and hook compatibility notes](https://www.lcpdfr.com/downloads/gta5mods/g17media/52970-lspd-first-response-enhanced-preview/) and [Microsoft .NET Framework 4.8](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48). Police gameplay plugins are unnecessary. Follow the hook provider's instructions for your version.
3. Extract the named release ZIP to a working folder. Copy its **Plugins** folder into the GTA V Enhanced installation folder. Check that you have `Plugins/RoadTest.dll` and `Plugins/RoadTest/Art`, `Foley` and `Voice`. Keep just one copy of the plugin.
4. Launch Story Mode with RAGE Plugin Hook. If needed open its console with F4 and run `LoadPlugin RoadTest.dll`. On foot, look for the D at City Hall. Keep a clean installation for online play.

The base plugin runs with the fixed mirrors on a white Premier. Everything below is optional. Older packs lack the new door graphics and persistent belt. Rebuild for these features.

## FleetBuilder tutorial

The ZIP includes 20 custom models in FleetBuilder/Models/rt_glass.rpf, the model definitions, mirror face edits, mount settings and the offline builder. Base vehicles and game metadata come from your own Enhanced installation. The builder writes a separate file and never edits the game. Only matching exports work. Unsupported revisions stop before writing a DLC.

1. Install the [Windows x64 .NET 10 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). For archive editing use [OpenIV](https://openiv.com/) with [Enhanced support if required](https://www.gta5-mods.com/tools/openiv-fix-for-gta-5-enhanced). For loading the mods folder see [OpenRPF and its loader requirements](https://www.gta5-mods.com/tools/openrpf-openiv-asi-for-gta-v-enhanced). Check compatibility with your game version before editing.
2. In the archive browser search your original Enhanced archives for the base vehicles. Export the following files as ordinary resources, keeping their original extensions. Place all ten in a new folder called **Input** beside BuildFleet.dll inside FleetBuilder. Use the main vehicles.meta containing all three entries. Avoid replacement car files and XML mesh conversions.

   - premier.yft, premier_hi.yft and premier.ytd
   - primo.yft, primo_hi.yft and primo.ytd
   - asea.yft, asea_hi.yft and asea.ytd
   - vehicles.meta

   Search each filename in OpenIV and use Extract on the original resource. Keep YTD dictionaries intact. Skip +hi.ytd, modified vehicles and files in the mods folder. For vehicles.meta choose the main vehicle list with premier, primo and asea under InitDatas.

3. In File Explorer open FleetBuilder, click the address bar, type `powershell` and press Enter. Confirm that BuildFleet.dll, Models and Input are together. Run these commands one at a time.

   ```powershell
   dotnet --list-runtimes
   Get-ChildItem .\Input -Name
   dotnet .\BuildFleet.dll
   Get-FileHash .\rtglass\dlc.rpf -Algorithm SHA256
   ```

   Look for Microsoft.NETCore.App 10.x, ten input files, nine conversion lines and a final **Verified** path. The expected SHA256 is `2426E1E0D78691D63FD94AB5A9C8E6C5268FA9B7B552CBFDCB2CD5D990B8F7D5`. Only install after verification.

   If the output exists, keep it as a backup and choose a fresh destination with `dotnet .\BuildFleet.dll .\Input .\NewBuild\rtglass`. If a resource is unsupported, check the named file against your original Enhanced installation. For a size or verification error check vehicles.meta and the .NET 10 runtime. Different game revisions may be incompatible. Use the base plugin if verification fails.

4. Close GTA and back up your mods folder. If upgrading, move the old rtglass folder to a backup location outside dlcpacks and keep its existing list entry. Copy the resulting rtglass folder to `mods/update/x64/dlcpacks/rtglass`. Use a mods-folder copy of update.rpf. In that copy only, add `<Item>dlcpacks:/rtglass/</Item>` once under Paths in common/data/dlclist.xml. Leave the original archives intact.
5. Restart the game. Enable ray-traced reflections for the glass. Expect DMV Premier, Asea and Primo. If only the fixed Premier appears, inspect the DMV model registration lines in RagePluginHook.log. If loading fails, remove that entry and the rtglass folder to return to the base plugin.

## Optional satellite replay background

Incident trajectories and nearby markers work without a map. No minimap installation is required. The conversion scripts use Windows PowerShell and System.Drawing. Run them from the extracted ZIP before copying Plugins, or copy the resulting cache into Plugins/RoadTest afterwards.

- For the [16K Standard map by Loren Vidican](https://www.gtainside.com/gta5/mods/151363-satellite-map-16k-that-also-works-in-radar/), use your own copy. Export the six land textures as 8192 × 8192 PNGs from their YTD files into a folder named Tiles. Keep the names minimap_0_0.png through minimap_2_1.png, with three rows and two columns. Run `./BuildAtlas16.ps1 -Source ./Tiles` to create Satellite16.bin.
- For the [8192 × 8192 satellite image](https://www.bragitoff.com/wp-content/uploads/2015/11/GTAV-HD-MAP-satellite.jpg), run `./BuildAtlas.ps1 -Source ./map.jpg` with a local copy named map.jpg to create Satellite.bin.

Map textures and external dependencies are separate downloads. CC0 audio credits are included in Plugins/RoadTest/Foley/CREDITS.txt. The two English voice banks are prerecorded synthetic speech.

## Removal

With the game closed, back up your preferences, remove RoadTest.dll and the RoadTest asset folder, then remove the optional rtglass entry and folder if installed. Local results and licence text files in Plugins can be retained. Do not remove shared loader files needed by other mods.
