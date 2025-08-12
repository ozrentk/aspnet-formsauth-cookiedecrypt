param(
  [Parameter(Mandatory=$true)][string]$Cookie
)

$webConfigPath = Join-Path $PSScriptRoot "web.config"
if (-not (Test-Path $webConfigPath)) {
  throw "Could not find web.config: $webConfigPath"
}

# Kompajliraj FormsAuthRunner.cs ak nije već kompajliran
$csPath  = Join-Path $PSScriptRoot "FormsAuthRunner.cs"
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $csPath).Hash.ToLower()
$dllDir  = Join-Path $env:TEMP ("fa-decrypt-" + $hash)
$dllName = "FormsAuthRunner.dll"
$dllPath = Join-Path $dllDir $dllName
if (-not (Test-Path $dllPath)) {
  New-Item -ItemType Directory -Path $dllDir -Force | Out-Null
  Add-Type -Path $csPath `
           -ReferencedAssemblies "System.Web.dll","System.Web.Extensions.dll" `
           -OutputAssembly $dllPath | Out-Null
}

# Učitaj DLL u trenutni AppDomain ak nije već učitan
$loaded = [AppDomain]::CurrentDomain.GetAssemblies() | Where-Object {
  $_.Location -eq $dllPath
}
if (-not $loaded) {
  Add-Type -Path $dllPath
}

# AppDomain s configom (mora biti u ovom folderu)
$setup = New-Object System.AppDomainSetup
$setup.ConfigurationFile = $webConfigPath
$setup.ApplicationBase   = $dllDir
$domain = [AppDomain]::CreateDomain("DecryptDomain", $null, $setup)

try {
  $runner = $domain.CreateInstanceFromAndUnwrap($dllPath, "FormsAuthRunner.Runner")
  $json   = $runner.DecryptToJson($Cookie)
  
  $parsedJson = $null
  try { $parsedJson = $json | ConvertFrom-Json } catch { $parsedJson = $null }
  if ($parsedJson) {
    $parsedJson | ConvertTo-Json -Depth 10 -Compress:$false
  } else {
    $json
  }
}
finally {
  if ($domain) { [AppDomain]::Unload($domain) }
  Remove-Item $dllDir -Recurse -Force -ErrorAction SilentlyContinue
}
