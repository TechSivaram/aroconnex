param(
    [string]$BaseUrl = "http://localhost:5197",
    [Parameter(Mandatory=$true)][string]$AccessToken
)
$headers = @{ Authorization = "Bearer $AccessToken"; Accept = "application/fhir+json" }
$patientIds = 1..10 | ForEach-Object { "patient-test-{0:D3}" -f $_ }
foreach ($patientId in $patientIds) {
    $url = "$BaseUrl/DiagnosticReport?patient=$patientId`&_count=20`&_sort=date"
    $allIds = [System.Collections.Generic.List[string]]::new()
    $page = 0
    $expectedTotal = 20
    while ($url) {
        $bundle = Invoke-RestMethod -Uri $url -Headers $headers
        $page++
        if ($page -eq 1) { $expectedTotal = [int]$bundle.total }
        if ([int]$bundle.total -ne $expectedTotal) { throw "Bundle.total changed for $patientId" }
        foreach ($entry in $bundle.entry) {
            if ($entry.resource.subject.reference -ne "Patient/$patientId") {
                throw "Patient isolation failure for $patientId"
            }
            $allIds.Add([string]$entry.resource.id)
            foreach ($result in $entry.resource.result) {
                $observationUrl = "$BaseUrl/" + $result.reference
                $observation = Invoke-RestMethod -Uri $observationUrl -Headers $headers
                if ($observation.subject.reference -ne "Patient/$patientId") {
                    throw "Cross-patient result reference in $($entry.resource.id)"
                }
            }
        }
        $next = $bundle.link | Where-Object { $_.relation -eq "next" } | Select-Object -First 1
        $url = if ($next) { [string]$next.url } else { $null }
    }
    if ($expectedTotal -lt 20) { throw "Expected at least 20 reports for $patientId" }
    if ($allIds.Count -ne $expectedTotal -or ($allIds | Select-Object -Unique).Count -ne $expectedTotal) {
        throw "Missing or duplicate reports across pages for $patientId"
    }
    Write-Host "$patientId : $expectedTotal reports across $page pages"
}
