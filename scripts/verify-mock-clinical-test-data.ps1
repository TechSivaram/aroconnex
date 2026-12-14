param(
    [string]$BaseUrl = "http://localhost:5197",
    [Parameter(Mandatory = $true)]
    [string]$AccessToken
)

$ErrorActionPreference = "Stop"
$headers = @{
    Authorization = "Bearer $AccessToken"
    Accept = "application/fhir+json"
}

function Invoke-FhirGet([string]$Url) {
    Invoke-RestMethod -Method Get -Uri $Url -Headers $headers
}

$patientIds = 1..10 | ForEach-Object { "patient-test-{0:D3}" -f $_ }
foreach ($patientId in $patientIds) {
    $patient = Invoke-FhirGet "$BaseUrl/Patient/$patientId"
    if ($patient.resourceType -ne "Patient" -or $patient.id -ne $patientId) {
        throw "Patient retrieval failed for $patientId"
    }
}

$patientSearch = Invoke-FhirGet "$BaseUrl/Patient"
$foundPatientIds = @($patientSearch.entry | ForEach-Object { $_.resource.id })
foreach ($patientId in $patientIds) {
    if ($foundPatientIds -notcontains $patientId) {
        throw "Patient search did not return $patientId"
    }
}

foreach ($patientId in $patientIds) {
    $url = "$BaseUrl/Observation?patient=$patientId&_count=20&_sort=date"
    $all = [System.Collections.Generic.List[object]]::new()
    $pageNumber = 0
    $reportedTotal = $null
    $pageUrls = [System.Collections.Generic.List[string]]::new()

    do {
        $pageUrls.Add($url)
        $bundle = Invoke-FhirGet $url
        $pageNumber++
        if ($bundle.resourceType -ne "Bundle") {
            throw "Observation search for $patientId did not return a Bundle."
        }
        if ($null -eq $reportedTotal) { $reportedTotal = [int]$bundle.total }
        if ([int]$bundle.total -ne $reportedTotal) {
            throw "Bundle.total changed while paging $patientId."
        }
        foreach ($entry in @($bundle.entry)) {
            $resource = $entry.resource
            if ($resource.subject.reference -ne "Patient/$patientId") {
                throw "Patient isolation failure: $($resource.id) belongs to $($resource.subject.reference)"
            }
            $all.Add($resource)
        }

        $next = @($bundle.link | Where-Object { $_.relation -eq "next" } | Select-Object -First 1)
        $url = if ($next.Count -gt 0) { [string]$next[0].url } else { $null }
    } while ($url)

    $ids = @($all | ForEach-Object { $_.id })
    if ($reportedTotal -ne 101 -or $all.Count -ne 101) {
        throw "$patientId expected 101 observations; Bundle.total=$reportedTotal, retrieved=$($all.Count)"
    }
    if (@($ids | Select-Object -Unique).Count -ne 101) {
        throw "$patientId contains duplicate observation IDs across pages."
    }
    if ($pageNumber -ne 6) {
        throw "$patientId expected six pages (five full pages and one final result); received $pageNumber."
    }

    $dates = @($all | ForEach-Object { [DateTimeOffset]::Parse($_.effectiveDateTime) })
    for ($i = 1; $i -lt $dates.Count; $i++) {
        if ($dates[$i] -lt $dates[$i - 1]) {
            throw "$patientId results are not in ascending date order."
        }
    }

    Write-Host "$patientId : $($all.Count) observations across $pageNumber pages; total=$reportedTotal"
    if ($patientId -eq "patient-test-001") {
        Write-Host "FIRST PAGE REQUEST : $($pageUrls[0])"
        Write-Host "SECOND PAGE REQUEST: $($pageUrls[1])"
        Write-Host "FINAL PAGE REQUEST : $($pageUrls[$pageUrls.Count - 1])"
    }

    # Independently verify descending date order across every page.
    $descendingUrl = "$BaseUrl/Observation?patient=$patientId&_count=20&_sort=-date"
    $descendingDates = [System.Collections.Generic.List[DateTimeOffset]]::new()
    do {
        $descendingBundle = Invoke-FhirGet $descendingUrl
        foreach ($entry in @($descendingBundle.entry)) {
            $descendingDates.Add([DateTimeOffset]::Parse($entry.resource.effectiveDateTime))
        }
        $nextDescending = @($descendingBundle.link | Where-Object { $_.relation -eq "next" } | Select-Object -First 1)
        $descendingUrl = if ($nextDescending.Count -gt 0) { [string]$nextDescending[0].url } else { $null }
    } while ($descendingUrl)
    for ($i = 1; $i -lt $descendingDates.Count; $i++) {
        if ($descendingDates[$i] -gt $descendingDates[$i - 1]) {
            throw "$patientId results are not in descending date order."
        }
    }
}

$searches = @(
    "code%3Atext=Glu",
    "code%3Atext=Blood",
    "code%3Atext=Heart",
    "code%3Atext=Cholesterol",
    "code=http%3A%2F%2Floinc.org%7C2345-7",
    "code=http%3A%2F%2Floinc.org%7C1558-6",
    "category=vital-signs",
    "category=laboratory",
    "status=final"
)
foreach ($search in $searches) {
    $result = Invoke-FhirGet "$BaseUrl/Observation?patient=patient-test-001&_count=100&$search"
    if ([int]$result.total -le 0) {
        throw "Expected matching Observation results for $search"
    }
    Write-Host "$search : $($result.total) matches"
}

Write-Host "PASS: all ten patients, 1,010 test observations, patient isolation, six-page pagination, and search filters verified."
