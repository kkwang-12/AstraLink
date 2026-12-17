# Windows x64, PowerShell 7. The Framework compiler is included with Windows.
#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if (-not $IsWindows -or -not [Environment]::Is64BitOperatingSystem) {
    throw 'Run this build on Windows x64.'
}
$version = '1.0.3537.50'
$sha = '5EA526BBD728ADDA0DA4D31219267E96460494A427E4894C4E09D9F320F4B9AA'
$cache = Join-Path $PSScriptRoot '.cache'
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $cache,$out | Out-Null
$zip = Join-Path $cache "webview2-$version.zip"
if (!(Test-Path -LiteralPath $zip) -or (Get-FileHash -LiteralPath $zip).Hash -ne $sha) {
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $zip
}
if ((Get-FileHash -LiteralPath $zip).Hash -ne $sha) { throw 'Unexpected WebView2 SDK checksum.' }
$sdk = Join-Path $cache "sdk-$version"
Expand-Archive -LiteralPath $zip -DestinationPath $sdk -Force
$core = Join-Path $sdk 'lib\net462\Microsoft.Web.WebView2.Core.dll'
$forms = Join-Path $sdk 'lib\net462\Microsoft.Web.WebView2.WinForms.dll'
$loader = Join-Path $sdk 'build\native\x64\WebView2Loader.dll'
$html = Get-Content -Raw -Encoding utf8 template.html
$html = $html.Replace('{{PARTNER_PNG}}',[Convert]::ToBase64String([IO.File]::ReadAllBytes("$PSScriptRoot\Partner.png")))
$css = (Get-Content -Raw -Encoding utf8 extra.css,surface.css,typography.css) -join [Environment]::NewLine
$js = Get-Content -Raw -Encoding utf8 client.js
$policy = "<meta http-equiv='Content-Security-Policy' content=`"default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; img-src data:; base-uri 'none'`">"
$html = $html.Replace('<head>',"<head>$policy").Replace('</head>',"<style>$css</style></head>")
$html += '<div role="status" hidden id="notice"></div><script>' + $js + '</script></body></html>'
$view = Join-Path $cache 'index.html'
[IO.File]::WriteAllText($view,$html)
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$options = @(
    '/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',
    '/win32icon:Astra.ico','/main:Boot','/r:System.Web.Extensions.dll',
    "/r:$core","/r:$forms","/resource:$loader,loader","/resource:$view,html",
    "/resource:$core,Microsoft.Web.WebView2.Core","/resource:$forms,Microsoft.Web.WebView2.WinForms",
    '/resource:Astra.ico,icons','/out:dist\Astra.exe',
    'Motion.cs','WindowEdges.cs','Glass.cs','Engine.cs','Clients.cs','ClientExit.cs','Interface.cs','Boot.cs','Tests.cs'
)
& $csc @options
if ($LASTEXITCODE) { throw 'Compilation failed.' }
Copy-Item -LiteralPath LICENSE -Destination $out
Copy-Item -LiteralPath "$sdk\LICENSE.txt" -Destination "$out\WebView2-LICENSE.txt"
Copy-Item -LiteralPath "$sdk\NOTICE.txt" -Destination "$out\WebView2-NOTICE.txt"
Write-Host "Built $out\Astra.exe"
