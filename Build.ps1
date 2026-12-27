param([Parameter(Mandatory=$true)][string]$Sdk)
$ErrorActionPreference='Stop'
$Sdk=(Resolve-Path -LiteralPath $Sdk).Path
Push-Location $PSScriptRoot
try {
 New-Item -ItemType Directory -Path Plugins -Force | Out-Null
 foreach($file in Get-ChildItem Source -Filter *.cs){
  foreach($call in [regex]::Matches((Get-Content -Raw $file.FullName),'GetNearby(?:Vehicles|Peds)\((\d+)\)')){
   $count=[int]$call.Groups[1].Value
   if($count -lt 1 -or $count -gt 16){throw "RAGE nearby count out of range in $file"}
  }
 }
 $vswhere="${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
 $install=& $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -property installationPath
 $compiler=Join-Path $install 'MSBuild\Current\Bin\Roslyn\csc.exe'
 $speech="${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\System.Speech.dll"
 $test=Join-Path $env:TEMP ("RoadTest-"+[guid]::NewGuid()+".exe")
 & $compiler /nologo "/out:$test" Tests/Checks.cs Source/School.cs Source/SafetyRules.cs Source/LaneRules.cs Source/SignRules.cs Source/Tachometer.cs Source/TrafficRules.cs Source/ClipTiming.cs Source/Assessment.cs Source/Indicators.cs Source/Rules.cs
 if($LASTEXITCODE){throw 'Tests could not compile'}
 & $test
 if($LASTEXITCODE){throw 'Checks failed'}
 & $compiler /nologo "/out:$test" /reference:System.Windows.Forms.dll Tests/Lessons.cs Source/Tutorial.cs Source/Rules.cs Source/Assessment.cs
 if($LASTEXITCODE){throw 'Tutorial checks could not compile'}
 & $test
 if($LASTEXITCODE){throw 'Tutorial checks failed'}
 & $compiler /nologo "/out:$test" Tests/ShopTests.cs Source/ShopLayout.cs
 if($LASTEXITCODE){throw 'Menu checks could not compile'}
 & $test
 if($LASTEXITCODE){throw 'Menu checks failed'}
 & $compiler /nologo /nowarn:0649,0169,0414 "/out:$test" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "/reference:$speech" Tests/SafetyScenarios.cs Source/School.cs Source/Circuit.cs Source/RoadSafety.cs Source/Replay.cs Source/Assessment.cs Source/Rules.cs Source/SafetyRules.cs
 if($LASTEXITCODE){throw 'Scenario simulations could not compile'}
 & $test
 if($LASTEXITCODE){throw 'Scenario simulations failed'}
 if(Test-Path Plugins/RoadTest/Satellite.bin){
  & $compiler /nologo "/out:$test" /reference:System.Drawing.dll Source/Atlas.cs Tests/AtlasChecks.cs
  if($LASTEXITCODE){throw 'Satellite tests could not compile'}
  & $test Plugins/RoadTest/Satellite.bin
  if($LASTEXITCODE){throw 'Satellite checks failed'}
  if(Test-Path Plugins/RoadTest/Satellite16.bin){
   & $test Plugins/RoadTest/Satellite16.bin
   if($LASTEXITCODE){throw 'High resolution satellite checks failed'}
  }
 }
 & $compiler /nologo /platform:x64 /optimize+ /target:library /out:Plugins/RoadTest.dll "/reference:$Sdk" "/reference:$speech" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:Microsoft.CSharp.dll Source/*.cs
 if($LASTEXITCODE){throw 'Build failed'}
}finally{Pop-Location}
