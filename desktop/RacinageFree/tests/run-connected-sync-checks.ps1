param([switch]$Preview)
$ErrorActionPreference = 'Stop'
$desktop = Split-Path $PSScriptRoot -Parent
$hostSources = Join-Path $desktop 'native-host'
$staging = Join-Path $desktop 'dist\staging'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$work = Join-Path $temp ('racinage-sync-test-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
  foreach ($dll in 'e_sqlite3.dll','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll') {
    Copy-Item -LiteralPath (Join-Path $staging $dll) -Destination $work
  }
  $exe = Join-Path $work 'Check.exe'
  $sources = @('Program.cs','FamilyTree.cs','FamilyTreeApi.cs','FamilyTreePage.cs','ShareCore.cs','FloatyCore.cs','AiCompanion.cs','ConnectedMessaging.cs') | ForEach-Object { Join-Path $hostSources $_ }
  & $csc /nologo /nowarn:0649 /target:exe /platform:x64 /out:$exe /main:RacinageFreeDesktop.ConnectedSyncCheck `
    /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Security.dll `
    /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll `
    /reference:"$work\Microsoft.Web.WebView2.Core.dll" /reference:"$work\Microsoft.Web.WebView2.WinForms.dll" @sources (Join-Path $PSScriptRoot 'ConnectedSyncCheck.cs')
  if ($LASTEXITCODE) { throw 'Sync center checks failed to compile.' }
  if ($Preview) { & $exe --preview; return }
  & $exe
  if ($LASTEXITCODE) { throw 'Sync center checks failed.' }
  & node --check (Join-Path $work 'sync.js')
  if ($LASTEXITCODE) { throw 'Sync center script failed syntax check.' }
} finally {
  $resolved = (Resolve-Path -LiteralPath $work).Path
  if ($resolved -ne $work -or !($resolved.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase)) -or (Split-Path $resolved -Leaf) -notmatch '^racinage-sync-test-[a-f0-9]{32}$') { throw 'Unexpected test folder.' }
  Remove-Item -LiteralPath $resolved -Recurse -Force
}
