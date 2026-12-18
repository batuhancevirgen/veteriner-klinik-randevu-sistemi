# Windows development setup. Only the current process receives the settings.
[CmdletBinding()]
param(
    [string]$AdminEposta = "g221210078@sakarya.edu.tr",
    [switch]$Kontrol
)

$ErrorActionPreference = 'Stop'
$klasor = Join-Path $PSScriptRoot 'VeterinerKlinikRandevuSistemi'
$onceki = @{}
foreach ($isim in 'ConnectionStrings__DefaultConnection','AdminHesabi__Eposta','AdminHesabi__Parola','ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT') {
    $onceki[$isim] = [Environment]::GetEnvironmentVariable($isim, 'Process')
}
Push-Location -LiteralPath $klasor
try {
    if (-not (Test-Path -LiteralPath 'VeterinerKlinikRandevuSistemi.csproj')) { throw 'Proje dosyasi bulunamadi.' }
    if (-not (Get-Command SqlLocalDB -ErrorAction SilentlyContinue)) { throw 'SQL Server Express LocalDB gerekli.' }
    if (-not (dotnet --list-sdks | Where-Object { [int]($_.Split('.')[0]) -ge 10 })) { throw '.NET 10 veya daha yeni SDK gerekli.' }
    if (-not (dotnet --list-runtimes | Where-Object { $_ -match '^Microsoft.AspNetCore.App 10\.' })) { throw 'ASP.NET Core 10 Runtime gerekli.' }
    $ef = dotnet ef --version
    if ($LASTEXITCODE -ne 0 -or -not ($ef -match '10\.\d+\.')) { throw 'README dosyasindaki dotnet-ef 10 kurulumunu tamamlayin.' }
    $env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=VeterinerKlinikSunum;Trusted_Connection=True;TrustServerCertificate=True'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:AdminHesabi__Eposta = $AdminEposta
    if ($Kontrol) {
        Write-Host 'On kosullar hazir. Veritabaninda degisiklik yapilmadi.'
        return
    }
    dotnet build
    if ($LASTEXITCODE -ne 0) { throw 'Derleme basarisiz.' }
    dotnet ef database update --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Veritabani guncellenemedi.' }
    $gizli = Read-Host 'Yerel admin parolasi (yalniz ilk hesap olusturulurken kullanilir)' -AsSecureString
    if ($gizli.Length -eq 0) { throw 'Parola bos olamaz.' }
    $env:AdminHesabi__Parola = [System.Net.NetworkCredential]::new('', $gizli).Password
    dotnet run --no-build --launch-profile https
    if ($LASTEXITCODE -ne 0) { throw 'Uygulama baslatilamadi.' }
}
finally {
    foreach ($isim in $onceki.Keys) {
        [Environment]::SetEnvironmentVariable($isim, $onceki[$isim], 'Process')
    }
    Pop-Location
}
