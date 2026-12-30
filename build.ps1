$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /platform:x64 /win32icon:Pulse.ico /resource:public.xml,public.xml /out:PulseStart.exe Package.cs
if($LASTEXITCODE){throw 'launcher'}
& $csc /nologo /target:winexe /define:SETUP /platform:x64 /win32icon:Pulse.ico /resource:public.xml,public.xml /resource:PulseStart.exe,PulseStart.exe /resource:release/Pulse.exe,Pulse.exe /resource:Guia.txt,Guia.txt /resource:COPYING.txt,COPYING.txt /resource:LICENSE-rosu.txt,LICENSE-rosu.txt /out:Pulse-7.4-Setup.exe Package.cs
if($LASTEXITCODE){throw 'setup'}

