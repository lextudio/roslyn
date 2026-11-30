param(
    [Parameter(Mandatory = $true)]
    [string]$Package,

    [Parameter(Mandatory = $true)]
    [string]$TelemetryAssembly,

    [Parameter(Mandatory = $true)]
    [string]$RemoteControlAssembly,
    [Parameter(Mandatory = $true)]
    [string]$ServiceHubClientAssembly,

    [Parameter(Mandatory = $true)]
    [string]$DebuggerContractsAssembly
)

$ErrorActionPreference = 'Stop'

foreach ($path in @($Package, $TelemetryAssembly, $RemoteControlAssembly, $ServiceHubClientAssembly, $DebuggerContractsAssembly)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Required file is missing: $path"
    }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package))
try {
    $entries = @($archive.Entries)
    $names = @($entries | ForEach-Object FullName)

    foreach ($expected in @{
        'Microsoft.VisualStudio.Telemetry.dll' = $TelemetryAssembly
        'Microsoft.VisualStudio.RemoteControl.dll' = $RemoteControlAssembly
        'Microsoft.ServiceHub.Client.dll' = $ServiceHubClientAssembly
        'Microsoft.VisualStudio.Debugger.Contracts.dll' = $DebuggerContractsAssembly
    }.GetEnumerator()) {
        $matching = @($entries | Where-Object { $_.FullName -like "*/$($expected.Key)" })
        if ($matching.Count -eq 0) {
            throw "The package does not contain the required local compatibility assembly: $($expected.Key)"
        }

        # Every copy in the archive must be the source-built one; a second, closed-source copy elsewhere must not pass.
        foreach ($entry in $matching) {
            $temporary = Join-Path ([System.IO.Path]::GetTempPath()) ([System.Guid]::NewGuid().ToString('N'))
            try {
                [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $temporary, $true)
                if ((Get-FileHash -Algorithm SHA256 -LiteralPath $temporary).Hash -ne (Get-FileHash -Algorithm SHA256 -LiteralPath $expected.Value).Hash) {
                    throw "The package's $($entry.FullName) is not the source-built compatibility assembly."
                }
            }
            finally {
                Remove-Item -LiteralPath $temporary -Force -ErrorAction SilentlyContinue
            }
        }
    }

    # Every Microsoft.VisualStudio.* / Microsoft.ServiceHub.* assembly must have an open-source license (MIT) or
    # be one of the source-built compatibility assemblies above. Packages shipped under the Visual Studio add-on
    # terms (RpcContracts, Utilities.Internal and the original ServiceHub.Client, Telemetry, RemoteControl, Debugger.Contracts) are rejected.
    $allowed = @(
        'Microsoft.VisualStudio.Telemetry', 'Microsoft.VisualStudio.RemoteControl', 'Microsoft.ServiceHub.Client', 'Microsoft.VisualStudio.Debugger.Contracts', # compatibility shims
        'Microsoft.ServiceHub.Framework', 'Microsoft.VisualStudio.Composition', 'Microsoft.VisualStudio.Threading',
        'Microsoft.VisualStudio.Validation', 'Microsoft.VisualStudio.SolutionPersistence',
        'Microsoft.VisualStudio.TestPlatform.Common', 'Microsoft.VisualStudio.TestPlatform.ObjectModel') # MIT
    $unexpected = @($names |
        ForEach-Object { [System.IO.Path]::GetFileName($_) } |
        Where-Object { $_ -match '^Microsoft\.(VisualStudio|ServiceHub)\..*\.dll$' -and $_ -notmatch '\.resources\.dll$' } |
        ForEach-Object { $_ -replace '\.dll$', '' } |
        Where-Object { $_ -notin $allowed } |
        Where-Object { $_ -notlike 'Microsoft.VisualStudioCode.*' } |
        Sort-Object -Unique)
    if ($unexpected.Count -gt 0) {
        throw "The package contains assemblies that are not on the open-source allow-list: $($unexpected -join ', ')"
    }
}
finally {
    $archive.Dispose()
}

Write-Host "OpenDevelop language-server package closure passed."
