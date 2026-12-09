namespace WindowsToolbox;

internal static class AudioRepairs
{
    // Keep running dependents in the restore list, including vendor services.
    public const string RestartServices = """
        $ErrorActionPreference = 'Stop'
        $stopOrder = [System.Collections.Generic.List[string]]::new()
        $visited = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        $roots = @('AudioEndpointBuilder', 'Audiosrv')

        function Add-ServiceToReset($service) {
            if (-not $visited.Add($service.Name)) { return }
            foreach ($dependent in $service.DependentServices) {
                Add-ServiceToReset $dependent
            }
            if ($service.Status -eq 'Running' -or $service.Name -in $roots) {
                $stopOrder.Add($service.Name)
            }
        }

        try {
            foreach ($name in $roots) {
                Add-ServiceToReset (Get-Service -Name $name)
            }
        } catch {
            exit 1
        }

        $failed = $false
        $timeout = [TimeSpan]::FromSeconds(20)
        try {
            foreach ($name in $stopOrder) {
                $service = Get-Service -Name $name
                if ($service.Status -ne 'Stopped' -and $service.Status -ne 'StopPending') {
                    $service.Stop()
                }
                $service.WaitForStatus('Stopped', $timeout)
            }
        } catch {
            $failed = $true
        } finally {
            for ($index = $stopOrder.Count - 1; $index -ge 0; $index--) {
                try {
                    $service = Get-Service -Name $stopOrder[$index]
                    if ($service.Status -eq 'StopPending') {
                        $service.WaitForStatus('Stopped', $timeout)
                    }
                    if ($service.Status -eq 'Stopped') {
                        $service.Start()
                    }
                    $service.WaitForStatus('Running', $timeout)
                } catch {
                    $failed = $true
                }
            }
        }

        if ($failed) { exit 1 }
        exit 0
        """;

    public static string RestartAmplifiers(IEnumerable<SpeakerAmplifier> devices)
    {
        // Encode device IDs so hardware metadata cannot become PowerShell syntax.
        var ids = string.Join(", ", devices.Select(device =>
            "'" + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(device.InstanceId)) + "'"));
        return """
            $result = 0
            foreach ($encodedId in @(
            """ + ids + """
            )) {
                $id = [Text.Encoding]::Unicode.GetString([Convert]::FromBase64String($encodedId))
                & (Join-Path ([Environment]::SystemDirectory) pnputil.exe) /restart-device $id
                if ($LASTEXITCODE -eq 3010 -and $result -eq 0) { $result = 3010 }
                elseif ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne 3010) { $result = 1 }
            }
            exit $result
            """;
    }
}
