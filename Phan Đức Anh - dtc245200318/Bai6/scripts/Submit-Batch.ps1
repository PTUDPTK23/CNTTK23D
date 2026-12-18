param(
    [string]$BaseUrl = "http://localhost:5000",
    [int]$Count = 10,
    [int]$WaitSeconds = 60
)

$ErrorActionPreference = "Stop"
$submitted = [System.Collections.Generic.List[object]]::new()

for ($index = 1; $index -le $Count; $index++) {
    $priority = if ($index % 3 -eq 0) { 3 } elseif ($index % 3 -eq 1) { 1 } else { 2 }
    $body = @{
        assignmentId = 6
        studentId = "DTC245200318"
        answerText = "Bai $index: worker can doc hang doi, cham diem va ACK sau khi luu ket qua."
        priority = $priority
    } | ConvertTo-Json

    $accepted = Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/submissions" `
        -ContentType "application/json" -Body $body

    $submitted.Add([pscustomobject]@{
        SubmissionId = $accepted.submissionId
        Priority = $accepted.priority
        StatusUrl = $accepted.statusUrl
    })
}

$deadline = (Get-Date).AddSeconds($WaitSeconds)
$graded = [System.Collections.Generic.List[object]]::new()
do {
    $graded.Clear()
    foreach ($item in $submitted) {
        try {
            $status = Invoke-RestMethod -Method Get -Uri "$BaseUrl$($item.StatusUrl)"
            if ($status.status -eq "Graded") {
                $graded.Add([pscustomobject]@{
                    Worker = $status.gradedBy
                    SubmissionId = $status.submissionId
                    Priority = $status.priority
                    Score = $status.score
                })
            }
        }
        catch {
            # Keep polling until the worker has published the result.
        }
    }

    if ($graded.Count -lt $Count -and (Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 1
    }
} while ($graded.Count -lt $Count -and (Get-Date) -lt $deadline)

if ($graded.Count -gt 0) {
    $graded | Sort-Object Worker, SubmissionId | Format-Table -AutoSize
    $outputPath = Join-Path $PSScriptRoot "..\docs\evidence\bt2-worker-assignments.csv"
    $graded | Sort-Object Worker, SubmissionId | Export-Csv -NoTypeInformation -Encoding utf8 $outputPath
    Write-Host "Da ghi ket qua thuc te vao $outputPath"
}

if ($graded.Count -ne $Count) {
    throw "Moi $($graded.Count)/$Count bai duoc cham trong $WaitSeconds giay. Kiem tra worker va API."
}
