# THUAI9 Unity Project Fix Script
# Run: powershell -ExecutionPolicy Bypass -File fix_unity.ps1

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "THUAI9 Unity Project Fix Tool" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Stop Unity processes
Write-Host "[1/5] Stopping Unity processes..." -ForegroundColor Yellow
Get-Process unity -ErrorAction SilentlyContinue | Stop-Process -Force
Get-Process "Unity" -ErrorAction SilentlyContinue | Stop-Process -Force
Write-Host "      Unity processes stopped." -ForegroundColor Green

# Step 2: Delete Library folder
Write-Host "[2/5] Deleting Library folder..." -ForegroundColor Yellow
$libraryPath = "C:\Users\zyfkid\Desktop\THUAI\THUAI9\interface\Unity\THUAI9_Unity\Library"
if (Test-Path $libraryPath) {
    Remove-Item -Path $libraryPath -Recurse -Force
    Write-Host "      Library folder deleted." -ForegroundColor Green
} else {
    Write-Host "      Library folder not found, skipping." -ForegroundColor Yellow
}

# Step 3: Build Protobuf
Write-Host "[3/5] Building Protobuf..." -ForegroundColor Yellow
Set-Location "C:\Users\zyfkid\Desktop\THUAI\THUAI9\dependency\proto"
dotnet build Proto.csproj -c Release
if ($LASTEXITCODE -eq 0) {
    Write-Host "      Protobuf build succeeded." -ForegroundColor Green
} else {
    Write-Host "      Protobuf build failed." -ForegroundColor Red
    exit 1
}

# Step 4: Copy Protobuf files
Write-Host "[4/5] Copying Protobuf files to Unity..." -ForegroundColor Yellow
$protoDir = "C:\Users\zyfkid\Desktop\THUAI\THUAI9\dependency\proto\obj\Release\net8.0"
$unityDir = "C:\Users\zyfkid\Desktop\THUAI\THUAI9\interface\Unity\THUAI9_Unity\Assets\Scripts\Protobuf"

if (-not (Test-Path $protoDir)) {
    $protoDir = "C:\Users\zyfkid\Desktop\THUAI\THUAI9\dependency\proto\obj\Debug\net8.0"
}

if (Test-Path $protoDir) {
    New-Item -ItemType Directory -Force -Path $unityDir | Out-Null
    $files = @("Message2Clients.cs", "Message2Server.cs", "MessageType.cs", "Services.cs")
    foreach ($file in $files) {
        $source = Join-Path $protoDir $file
        $dest = Join-Path $unityDir $file
        if (Test-Path $source) {
            Copy-Item $source $dest -Force
            Write-Host "      Copied: $file" -ForegroundColor Green
        } else {
            Write-Host "      Warning: $file not found" -ForegroundColor Yellow
        }
    }
    Write-Host "      Protobuf files copied." -ForegroundColor Green
} else {
    Write-Host "      Error: Protobuf output directory not found." -ForegroundColor Red
    exit 1
}

# Step 5: Clean Temp folder
Write-Host "[5/5] Cleaning Temp folder..." -ForegroundColor Yellow
$tempPath = "C:\Users\zyfkid\Desktop\THUAI\THUAI9\interface\Unity\THUAI9_Unity\Temp"
if (Test-Path $tempPath) {
    Remove-Item -Path $tempPath -Recurse -Force
    Write-Host "      Temp folder cleaned." -ForegroundColor Green
}

# Done
Write-Host ""
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Fix Complete!" -ForegroundColor Green
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next Steps:" -ForegroundColor Cyan
Write-Host "1. Open Unity Hub and re-add the project" -ForegroundColor White
Write-Host "2. Install NuGet packages in Unity:" -ForegroundColor White
Write-Host "   - Google.Protobuf (3.34.0)" -ForegroundColor Yellow
Write-Host "   - Grpc.Core (2.46.6)" -ForegroundColor Yellow
Write-Host "   - Grpc.Tools (2.78.0)" -ForegroundColor Yellow
Write-Host ""
Write-Host "Press any key to exit..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
