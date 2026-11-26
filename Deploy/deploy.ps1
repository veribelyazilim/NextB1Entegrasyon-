# NextB1Entegrasyon deploy betigi (NextB1 Deploy\deploy.ps1 mantigiyla).
# Akis: proje/ortam secimi -> onay -> migration sorusu -> publish -> web.config ortami
#       -> sunucu yedegi -> app_offline -> (migration) -> robocopy -> bakimdan cikis.
# Sifreler: sunucudaki appsettings.secrets.json'a dokunulmaz; kopyalamada haric tutulur.
# Not: Mesajlar Windows PowerShell 5.1 icin bilerek ASCII yazildi.
param(
 [string]$Project,
 [string]$Target,
 [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$RepoRoot = Split-Path $PSScriptRoot -Parent
$SecretsName = 'appsettings.secrets.json'

function Read-Json($Path) {
 if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Dosya bulunamadi: $Path" }
 try { Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json } catch { throw "JSON bicimi gecersiz: $Path" }
}

function Full-Path($Relative) { [IO.Path]::GetFullPath((Join-Path $PSScriptRoot $Relative)) }

# /MT:16: ag paylasimi (c$) uzerinden binlerce kucuk dosya oldugu icin 16 is parcacigiyla kopyalar.
function Invoke-Robocopy($From, $To, [string[]]$ExtraArgs, [string]$Aciklama = 'Kopyalaniyor') {
 $baslangic = Get-Date
 Write-Host "$Aciklama..." -NoNewline
 & robocopy $From $To /E /MT:16 /R:5 /W:3 /COPY:DAT /DCOPY:DAT /NFL /NDL /NJH /NJS /NP @ExtraArgs | Out-Null
 $rc = $LASTEXITCODE
 Write-Host (" {0:N0} sn" -f ((Get-Date) - $baslangic).TotalSeconds)
 return $rc
}

function Set-WebConfigEnvironment($Stage, $AspNetEnvironment) {
 $webPath = Join-Path $Stage 'web.config'
 [xml]$web = Get-Content -LiteralPath $webPath -Raw
 $asp = $web.SelectSingleNode('//system.webServer/aspNetCore')
 if ($null -eq $asp) { throw 'Publish web.config icinde aspNetCore eksik.' }
 $vars = $asp.SelectSingleNode('environmentVariables')
 if ($null -eq $vars) { $vars = $web.CreateElement('environmentVariables'); [void]$asp.AppendChild($vars) }
 foreach ($name in @('ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT')) {
  $node = $vars.SelectSingleNode("environmentVariable[@name='$name']")
  if ($null -eq $node) { $node = $web.CreateElement('environmentVariable'); $node.SetAttribute('name',$name); [void]$vars.AppendChild($node) }
  $node.SetAttribute('value',$AspNetEnvironment)
 }
 $web.Save($webPath)
}

# Migration yerel makineden DbMigrator ile, yereldeki DbMigrator secrets dosyasiyla ve hedef ortamin
# ayarlariyla (appsettings.<Ortam>.json) calisir. Connection string komut satirina yazilmaz;
# secrets dosyasi is bitince migrator klasorunden silinir. Migrator sunucuya kopyalanmaz.
function Invoke-Migration($MigratorDir) {
 $migratorSecrets = Join-Path $MigratorDir $SecretsName
 Copy-Item -LiteralPath $localMigratorSecrets -Destination $migratorSecrets -Force
 $oldAsp = $env:ASPNETCORE_ENVIRONMENT; $oldDotnet = $env:DOTNET_ENVIRONMENT
 Push-Location $MigratorDir
 try {
  $env:ASPNETCORE_ENVIRONMENT = $envConfig.AspNetEnvironment
  $env:DOTNET_ENVIRONMENT = $envConfig.AspNetEnvironment
  Write-Host "Migration calisiyor (DbMigrator, $($envConfig.AspNetEnvironment))..." -ForegroundColor Cyan
  & dotnet (Join-Path $MigratorDir $projectConfig.Migrator.Dll)
  if ($LASTEXITCODE -ne 0) { throw 'Migration basarisiz; deploy durduruldu. Veritabani degisiklikleri otomatik geri alinmaz.' }
 } finally {
  Pop-Location
  $env:ASPNETCORE_ENVIRONMENT = $oldAsp; $env:DOTNET_ENVIRONMENT = $oldDotnet
  Remove-Item -LiteralPath $migratorSecrets -Force -ErrorAction SilentlyContinue
 }
}

function Resolve-Offline($Destination, $Offline) {
 Write-Host ''
 Write-Host 'UYARI: Hedef zaten bakim modunda (app_offline.htm var). Onceki deploy yarim kalmis olabilir.' -ForegroundColor Yellow
 $previousBackup = Get-ChildItem -LiteralPath $projectRoot -Directory -ErrorAction SilentlyContinue |
  Sort-Object LastWriteTime -Descending |
  ForEach-Object { $c = Join-Path $_.FullName 'backup'; if (Test-Path -LiteralPath $c -PathType Container) { Get-Item -LiteralPath $c } } |
  Select-Object -First 1
 if ($null -ne $previousBackup) {
  Write-Host "Son yedek: $($previousBackup.FullName)" -ForegroundColor Cyan
  Write-Host '1 - Son yedekten geri don ve bakimdan cikar'
 }
 Write-Host '2 - Sadece bakimdan cikar'
 Write-Host '3 - Bakim modunu koru ve deploya devam et'
 Write-Host 'Q - Cikis'
 switch ((Read-Host 'Secim').ToUpperInvariant()) {
  '1' {
   if ($null -eq $previousBackup) { throw 'Gecersiz secim.' }
   $rc = Invoke-Robocopy $previousBackup.FullName $Destination @('/XF','app_offline.htm',$SecretsName,'/XD','Logs') 'Yedek geri yukleniyor'
   if ($rc -ge 8) { throw "Yedekten geri donus BASARISIZ. Hedef bakimda birakildi. Robocopy ExitCode: $rc" }
   Remove-Item -LiteralPath $Offline -Force
   throw 'Yedek geri yuklendi ve uygulama bakimdan cikarildi. Deployu yeniden calistirin.'
  }
  '2' {
   if ((Read-Host 'Dosyalar yarim kalmis olabilir. Yine de bakimdan cikarilsin mi? (Y/N)') -ine 'Y') { throw 'Islem iptal edildi.' }
   Remove-Item -LiteralPath $Offline -Force
   throw 'Bakim modu kaldirildi. Deployu yeniden calistirin.'
  }
  '3' { Write-Host 'Bakim modu korunarak deploy devam edecek.' -ForegroundColor Yellow }
  'Q' { throw 'Deploy iptal edildi.' }
  default { throw 'Gecersiz secim.' }
 }
}

try {
 $config = Read-Json (Join-Path $PSScriptRoot 'targets.json')
 $projects = @($config.PSObject.Properties.Name)

 # 1. Proje secimi
 if (!$Project) {
  if ($projects.Count -eq 1) { $Project = $projects[0]; Write-Host "Proje: $Project" }
  else {
   for ($i=0; $i -lt $projects.Count; $i++) { Write-Host "$($i+1) - $($projects[$i])" }
   $selection = Read-Host 'Proje secin (Q: cikis)'
   if ($selection -eq 'Q') { exit 0 }
   $number = 0
   if (![int]::TryParse($selection,[ref]$number) -or $number -lt 1 -or $number -gt $projects.Count) { throw 'Gecersiz proje secimi.' }
   $Project = $projects[$number-1]
  }
 }
 if ($projects -notcontains $Project) { throw "Tanimlanmamis proje: $Project" }
 $projectConfig = $config.$Project

 # 2. Ortam secimi
 $environments = @($projectConfig.Environments.PSObject.Properties.Name)
 if (!$Target) {
  if ($environments.Count -eq 1) { $Target = $environments[0] }
  else {
   for ($i=0; $i -lt $environments.Count; $i++) { Write-Host "$($i+1) - $($environments[$i])" }
   $selection = Read-Host 'Ortam secin (Q: cikis)'
   if ($selection -eq 'Q') { exit 0 }
   $number = 0
   if (![int]::TryParse($selection,[ref]$number) -or $number -lt 1 -or $number -gt $environments.Count) { throw 'Gecersiz ortam secimi.' }
   $Target = $environments[$number-1]
  }
 }
 if ($environments -notcontains $Target) { throw "$Project icin tanimlanmamis ortam: $Target" }
 $envConfig = $projectConfig.Environments.$Target
 $destination = $envConfig.Path
 Write-Host "$Project / $Target ($($envConfig.AspNetEnvironment)) -> $destination"

 # 3. On kontroller
 if (!$envConfig.Ready) { throw 'Hedef hazir degil. targets.json icinde Ready=true yapin.' }
 $projectFile = Full-Path $projectConfig.Project
 if (!(Test-Path -LiteralPath $projectFile -PathType Leaf)) { throw "Proje dosyasi bulunamadi: $projectFile" }
 $localSecrets = Full-Path $projectConfig.Secrets
 $migratorProjectFile = Full-Path $projectConfig.Migrator.Project
 if (!(Test-Path -LiteralPath $migratorProjectFile -PathType Leaf)) { throw "DbMigrator proje dosyasi bulunamadi: $migratorProjectFile" }
 $localMigratorSecrets = Full-Path $projectConfig.Migrator.Secrets
 if (!(Test-Path -LiteralPath $destination -PathType Container)) { throw "Hedef klasor yok veya erisilemiyor: $destination" }
 $serverSecrets = Join-Path $destination $SecretsName
 $hasServerSecrets = Test-Path -LiteralPath $serverSecrets -PathType Leaf
 $hasLocalSecrets = Test-Path -LiteralPath $localSecrets -PathType Leaf
 Write-Host "Sunucuda $SecretsName : $(if ($hasServerSecrets) { 'var' } else { 'YOK' })"
 Write-Host "Yerelde $SecretsName  : $(if ($hasLocalSecrets) { 'var' } else { 'YOK' })"
 $hasLocalMigratorSecrets = Test-Path -LiteralPath $localMigratorSecrets -PathType Leaf
 Write-Host "DbMigrator ${SecretsName}: $(if ($hasLocalMigratorSecrets) { 'var' } else { 'YOK' })"

 if ($DryRun) { Write-Host 'On kontrol tamamlandi; publish, migration veya deploy yapilmadi.' -ForegroundColor Green; exit 0 }

 # 4. Onay ve migration sorusu
 if ($envConfig.AspNetEnvironment -eq 'Production') {
  Write-Host "DIKKAT: $Project CANLI sunucusuna deploy yapilacak!" -ForegroundColor Yellow
  if ((Read-Host 'Emin misiniz? (Y/N)') -ine 'Y') { Write-Host 'Deploy iptal edildi.'; exit 0 }
 }
 if (!$hasServerSecrets) {
  if (!$hasLocalSecrets) { throw "Sunucuda da yerelde de $SecretsName yok. Once sunucuda bu dosyayi olusturun." }
  Write-Host "Sunucuda $SecretsName yok; uygulama veritabanina baglanamaz." -ForegroundColor Yellow
  if ((Read-Host "Yereldeki $SecretsName sunucuya kopyalansin mi? (E/H)") -ine 'E') { throw "Deploy durduruldu. Sunucuda $SecretsName dosyasini olusturup tekrar deneyin." }
  $copySecrets = $true
 } else { $copySecrets = $false }
 do { $migrationChoice = (Read-Host 'Migration uygulansin mi? (E/H)').Trim().ToUpperInvariant() } while ($migrationChoice -notin @('E','H'))
 $applyMigration = $migrationChoice -eq 'E'
 if ($applyMigration -and !$hasLocalMigratorSecrets) { throw "Migration icin DbMigrator klasorunde $SecretsName gerekli." }

 # 5. Publish
 $projectRoot = Join-Path $RepoRoot "artifacts\deploy\$Project"
 New-Item -ItemType Directory -Path $projectRoot -Force | Out-Null
 $lock = $null
 try {
  $lock = [IO.File]::Open((Join-Path $projectRoot 'deploy.lock'),'OpenOrCreate','ReadWrite','None')
  $runRoot = Join-Path $projectRoot ((Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + $Target)
  $stage = Join-Path $runRoot 'package'
  $backup = Join-Path $runRoot 'backup'
  New-Item -ItemType Directory -Path $stage -Force | Out-Null

  $migratorDir = Join-Path $runRoot 'DbMigrator'  # sunucuya kopyalanmaz
  Push-Location $RepoRoot  # global.json (SDK 9) burada
  try {
   & dotnet publish $projectFile -c Release -o $stage
   if ($LASTEXITCODE -ne 0) { throw 'Publish basarisiz.' }
   if ($applyMigration) {
    & dotnet publish $migratorProjectFile -c Release -o $migratorDir
    if ($LASTEXITCODE -ne 0) { throw 'DbMigrator publish basarisiz.' }
   }
  } finally { Pop-Location }

  # Yerel gelistirme dosyalari ve sifreler pakete girmesin.
  foreach ($dir in @($stage, $migratorDir)) {
   foreach ($name in @($SecretsName,'appsettings.Development.json')) {
    $p = Join-Path $dir $name
    if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force }
   }
  }
  Set-WebConfigEnvironment $stage $envConfig.AspNetEnvironment

  # 6. Bakim modu kontrolu ve yedek
  $offline = Join-Path $destination 'app_offline.htm'
  if (Test-Path -LiteralPath $offline) { Resolve-Offline $destination $offline }
  New-Item -ItemType Directory -Path $backup -Force | Out-Null
  $rc = Invoke-Robocopy $destination $backup @('/XD','Logs','/XF','app_offline.htm') 'Sunucu yedegi aliniyor'
  if ($rc -ge 8) { throw "Yedek alinamadi; deploy baslamadi. Robocopy ExitCode: $rc" }
  Write-Host "Sunucu yedegi alindi: $backup"

  # 7. Bakima al
  if (!(Test-Path -LiteralPath $offline)) {
   Set-Content -LiteralPath $offline -Value '<html><body>NextB1Entegrasyon guncelleniyor...</body></html>' -Encoding UTF8
  }
  Start-Sleep -Seconds 3

  # 8. Migration (hata olursa uygulama bakimda kalir)
  if ($applyMigration) { Invoke-Migration $migratorDir }

  # 9. Kopyala (sunucudaki secrets dosyasina ve Logs'a dokunulmaz)
  $rc = Invoke-Robocopy $stage $destination @('/XF','app_offline.htm',$SecretsName,'/XD','Logs') 'Yeni surum sunucuya kopyalaniyor'
  if ($rc -ge 8) {
   Write-Host "Deploy basarisiz. Robocopy ExitCode: $rc. Yedekten geri donuluyor..." -ForegroundColor Red
   $rb = Invoke-Robocopy $backup $destination @('/XF','app_offline.htm',$SecretsName,'/XD','Logs') 'Yedekten geri donuluyor'
   if ($rb -ge 8) { throw "DEPLOY BASARISIZ, GERI DONUS DE BASARISIZ. Uygulama BAKIM MODUNDA birakildi. Yedek: $backup" }
   Remove-Item -LiteralPath $offline -Force
   throw "Deploy basarisiz oldu; onceki surum geri yuklendi ve bakimdan cikarildi. Yedek: $backup"
  }
  if ($copySecrets) {
   Copy-Item -LiteralPath $localSecrets -Destination $serverSecrets -Force
   Write-Host "$SecretsName sunucuya kopyalandi." -ForegroundColor Yellow
  }

  # 10. Bakimdan cikar
  Remove-Item -LiteralPath $offline -Force
  Write-Host 'Dosyalar aktarildi, uygulama bakimdan cikarildi.' -ForegroundColor Green
  if ($envConfig.Url) { Write-Host "Kontrol: $($envConfig.Url)/swagger" }

  # 11. Eski yerel deploy klasorlerini temizle (sadece basarili deploy sonunda).
  # En yeni YedekSayisi kadar <tarih>-<ortam> klasoru kalir; bu deploy'un klasoru her zaman en yenisidir.
  $yedekSayisi = 3
  if ($null -ne $projectConfig.YedekSayisi) { $yedekSayisi = [int]$projectConfig.YedekSayisi }
  if ($yedekSayisi -lt 1) { $yedekSayisi = 1 }
  $eskiler = @(Get-ChildItem -LiteralPath $projectRoot -Directory |
   Where-Object { $_.Name -match '^\d{8}-\d{6}-' } |
   Sort-Object Name -Descending |
   Select-Object -Skip $yedekSayisi)
  foreach ($eski in $eskiler) {
   try {
    Remove-Item -LiteralPath $eski.FullName -Recurse -Force -ErrorAction Stop
    Write-Host "Eski deploy klasoru silindi: $($eski.Name)"
   } catch { Write-Host "Eski deploy klasoru silinemedi (deploy etkilenmedi): $($eski.Name) - $($_.Exception.Message)" -ForegroundColor Yellow }
  }
 } finally { if ($null -ne $lock) { $lock.Dispose() } }
 Write-Host 'DEPLOY TAMAMLANDI' -ForegroundColor Green
} catch { Write-Host "HATA: $($_.Exception.Message)" -ForegroundColor Red; exit 1 }
