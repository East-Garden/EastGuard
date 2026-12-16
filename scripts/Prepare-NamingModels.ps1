#requires -Version 7.0
# Explicit setup only. Run from the repository root with uv, curl and .NET 10 installed.
param([ValidateSet('both', 'laya', 'unixcoder')][string]$Provider = 'both')
$ErrorActionPreference = 'Stop'
$root = Join-Path (Get-Location) 'artifacts'
$python = if ($IsWindows) { "$root/venv/Scripts/python.exe" } else { "$root/venv/bin/python" }
$laya = 'ed6524f5ce8961e6b8dbd25004fa9b8ac8e80ec5'
$unix = '5604afdc964f6c53782a6813140ade5216b99006'
$sdk = '4f71f1ce525413573d9e3e83bbe7de76a05ae102'

function Get-NamingArtifact([string]$Uri, [string]$Path, [string]$Sha256) {
    if (!(Test-Path -LiteralPath $Path)) {
        New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
        $curl = if ($IsWindows) { 'curl.exe' } else { 'curl' }
        & $curl --fail --silent --show-error --location --retry 3 --proto '=https' $Uri -o "$Path.partial"
        if ($LASTEXITCODE) { throw "Download failed for $Path." }
        if ((Get-FileHash "$Path.partial").Hash -ne $Sha256) { throw "Invalid digest for $Path." }
        Move-Item -LiteralPath "$Path.partial" -Destination $Path
    }

    if ((Get-FileHash $Path).Hash -ne $Sha256) { throw "Invalid digest for $Path." }
}

if (!(Test-Path $python)) {
    uv venv --python 3.11.15 "$root/venv"
    if ($LASTEXITCODE) { throw 'Virtual environment creation failed.' }
}

uv pip install --python $python -r "$PSScriptRoot/naming-requirements.txt"
if ($LASTEXITCODE) { throw 'Dependency setup failed.' }

if ($Provider -ne 'laya') {
    $files = @{
        'config.json' = 'a7c07558348da020fb6055541fd593f21a6f0142a398da17bc452d50d3aef927'
        'vocab.json' = '81c76e8f61bb1df102044d9b3d72070e3b2ac4d484b087ecb23b8633d6874f4b'
        'merges.txt' = '3b84414c9f8804a621da0fd4bfe77104ef536c350baaaf3c99003356b0cc85f4'
        'tokenizer_config.json' = '44b6e7a4fd703a619b6f8c297a8799f71ac14fdcb7f2d1ad8d8211649abed5e4'
        'special_tokens_map.json' = 'c611b1f7d416eb001ee4f293d903ea8c88e703463f1d403f1866a0352743fd00'
        'pytorch_model.bin' = '6732b60037b086557e4c731c3748c99b4fec735d9ffe3c4c70061fd142e6b9d9'
    }

    foreach ($name in $files.Keys) {
        $url = "https://huggingface.co/microsoft/unixcoder-base/resolve/$unix/$name"
        Get-NamingArtifact $url "$root/models/unixcoder/$name" $files[$name]
    }
}

if ($Provider -eq 'unixcoder') { return }

Get-NamingArtifact "https://codeload.github.com/NandhaKishorM/laya/zip/$sdk" "$root/laya.zip" `
    '817eba881ef27692f53e93a9a1bde66742d4ce950efcc96002d0fb9bd8c54556'
$sdkPath = "$root/sdk/laya-$sdk/laya-dotnet"
if (!(Test-Path $sdkPath)) { Expand-Archive "$root/laya.zip" "$root/sdk" }
$files = @{
    'encoder/config.json' = '83f6916d13ef0f556ac461f28308dc2bffa7ebeadee8ec9e2db5812020ea5bb4'
    'rl_agent_config.json' = '25061739243b617ad88d1219ba6f8a9c86c5881ca28df024fa2d9b3b2fcc30c6'
    'tokenizer/tokenizer_config.json' = '6c6b2d8e3c84ce0e671c129cd6b374b235d6f9863042a5836358d00a89bbb5a1'
    'tokenizer/tokenizer.json' = '609d8f4c067cd3950f88594c5a802616cea245823836ef5848ee4fc40aab5b6f'
    'model.safetensors' = '9d628fd971b700382ac6f65920a86f149777b2e748e0c955fb3b19695aa8f204'
}

foreach ($name in $files.Keys) {
    $url = "https://huggingface.co/convaiinnovations/laya/resolve/$laya/multilingual/$name"
    Get-NamingArtifact $url "$root/models/laya/multilingual/$name" $files[$name]
}

$dir = "$root/onnx/multilingual"
if (Test-Path "$dir/SHA256SUMS") {
    Write-Output 'Existing export retained. The runner verifies its checksums.'
    return
}

$previousOffline = $env:HF_HUB_OFFLINE
$previousThreads = $env:OMP_NUM_THREADS
try {
    $env:HF_HUB_OFFLINE = '1'
    $env:OMP_NUM_THREADS = '4'
    & $python -X utf8 "$sdkPath/tools/export_onnx.py" "$root/models/laya/multilingual" --out "$root/onnx" --verify
    if ($LASTEXITCODE) { throw 'ONNX export or verification failed.' }
}
finally {
    $env:HF_HUB_OFFLINE = $previousOffline
    $env:OMP_NUM_THREADS = $previousThreads
}

$files = 'model.onnx','model.onnx.data','rl_agent_config.json','tokenizer/tokenizer.json','tokenizer/tokenizer_config.json'
$hashes = foreach ($name in $files) {
    "$((Get-FileHash "$dir/$name").Hash.ToLowerInvariant())  $name"
}
$hashes | Set-Content "$dir/SHA256SUMS" -Encoding ascii
