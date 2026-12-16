# Compila le due app con il compilatore C# incluso in Windows (.NET Framework 4.x).
# Builds both apps with the C# compiler that ships with Windows (.NET Framework 4.x).
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$csc  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$gac  = "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL"
$uia  = 'UIAutomationClient','UIAutomationTypes','WindowsBase' | ForEach-Object {
  "/r:" + (Get-ChildItem "$gac\$_" -Recurse -Filter "$_.dll" | Select-Object -First 1).FullName
}

& $csc /nologo /codepage:65001 /target:winexe "/win32icon:$here\microfono.ico" "/out:$here\DettaturaWinH.exe" "$here\DettaturaWinH.cs"
& $csc /nologo /codepage:65001 /target:winexe "/win32icon:$here\microfono.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll @uia `
      "/out:$here\DettaturaAutomatica.exe" "$here\DettaturaAutomatica.cs"
Get-ChildItem "$here\*.exe" | Select-Object Name, Length
