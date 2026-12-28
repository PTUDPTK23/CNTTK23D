#requires -Version 7.0
# Chạy khi Submission.Api, Notification.Api và Grading.Worker đã sẵn sàng.
$ErrorActionPreference = 'Stop'
$parts = (Get-Content -LiteralPath "$PSScriptRoot/requests.http" -Raw) -split '(?m)^### '
$vars = @{}
foreach ($match in [regex]::Matches($parts[0], '(?m)^@(\w+)\s*=\s*(\S+)')) {
    $vars[$match.Groups[1].Value] = $match.Groups[2].Value
}

for ($i = 1; $i -lt $parts.Count; $i++) {
    $case = $parts[$i].Trim()
    foreach ($key in $vars.Keys) {
        $case = $case.Replace("{{$key}}", $vars[$key])
    }
    if ($case -notmatch '# Mong đợi: (\d{3})') { throw "Thiếu mã HTTP ở ca $i" }
    $expected = [int] $Matches[1]
    if ($case -notmatch '(?m)^(GET|POST) (\S+)') { throw "Thiếu URL ở ca $i" }
    $request = @{
        Method = $Matches[1]
        Uri = $Matches[2]
        SkipHttpErrorCheck = $true
        TimeoutSec = 10
    }
    $payload = $case -split '\r?\n\r?\n', 2
    if ($payload.Count -eq 2) {
        $request.ContentType = 'application/json'
        $request.Body = $payload[1]
    }

    # Kết quả bất đồng bộ nên có thể tạm thời trả 404 trước khi chấm xong.
    $deadline = [DateTime]::UtcNow.AddSeconds(15)
    do {
        $response = Invoke-WebRequest @request
        if ($i -ne 5 -or $response.StatusCode -ne 404) { break }
        Start-Sleep -Milliseconds 300
    } while ([DateTime]::UtcNow -lt $deadline)

    if ($response.StatusCode -ne $expected) {
        throw "Ca $i cần $expected, nhận $($response.StatusCode)"
    }
    if ($i -in 2,3,4,5,9) { $data = $response.Content | ConvertFrom-Json }
    switch ($i) {
        2 { if ($data.student -ne 'dtc245200478') { throw 'Sai MSSV' } }
        3 {
            $vars.id = $data.submissionId
            if ($data.status -ne 'Processing' -or $data.statusUrl -ne "/api/submissions/$($vars.id)") {
                throw 'Phản hồi tiếp nhận không đúng'
            }
        }
        4 {
            if ($data.status -ne 'Processing' -or $data.submissionId -ne $vars.id) {
                throw 'Sai trạng thái tiếp nhận'
            }
        }
        5 {
            if ($data.status -ne 'Graded' -or $data.score -ne 8 -or
                $data.submissionId -ne $vars.id -or $data.studentId -ne 'dtc245200478') {
                throw 'Sai kết quả chấm'
            }
        }
        9 { if (-not $data.connectionId) { throw 'Thiếu connectionId' } }
    }
    Write-Output "$i. $($request.Method) $($request.Uri)"
    Write-Output "HTTP $($response.StatusCode) $($response.StatusDescription)"
    if ($i -le 5) { Write-Output $response.Content }
    Write-Output ''
}
