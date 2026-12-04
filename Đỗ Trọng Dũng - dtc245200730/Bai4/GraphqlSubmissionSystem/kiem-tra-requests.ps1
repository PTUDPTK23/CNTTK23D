# kiem-tra-requests.ps1 – chạy lần lượt các ca của requests.http bằng curl.exe của Windows, in mã trạng thái THẬT
# Cần: máy chủ Submission.GraphqlApi chạy cổng 5000
#   .\kiem-tra-requests.ps1
param([string]$Api = "http://localhost:5000")

# Dùng curl của Windows: máy em có curl của msys2 đứng trước trong PATH, bản đó làm mất thân -d
$curl = Join-Path $env:SystemRoot "System32\curl.exe"
$tmp = [IO.Path]::GetTempFileName(); $bodyFile = [IO.Path]::GetTempFileName()
$script:dat = 0; $script:tong = 0

function Send-Request([string]$method, [string]$url, [string]$json, [bool]$contentType = $true) {
    $a = @("-s", "-o", $tmp, "-w", "%{http_code}", "-X", $method, $url)
    if ($json) {
        [IO.File]::WriteAllText($bodyFile, $json)
        if ($contentType) { $a += @("-H", "Content-Type: application/json") }
        $a += @("--data-binary", "@$bodyFile")
    }
    $code = [int](& $curl @a)
    $body = Get-Content $tmp -Raw -Encoding UTF8
    [pscustomobject]@{ Code = $code; Body = "$body".Trim() }
}

function Show-Result([string]$name, [int]$expect, $r, [string]$mustContain = "") {
    $script:tong++
    $ok = ($r.Code -eq $expect) -and ($mustContain -eq "" -or $r.Body.Contains($mustContain))
    if ($ok) { $script:dat++ }
    Write-Host $(if ($ok) { "[DAT] " } else { "[SAI] " }) -ForegroundColor $(if ($ok) { "Green" } else { "Red" }) -NoNewline
    Write-Host ("{0,-38} mong doi {1}  thuc te {2}" -f $name, $expect, $r.Code)
    $short = if ($r.Body.Length -gt 95) { $r.Body.Substring(0, 95) + "..." } else { $r.Body }
    if ($short) { Write-Host "      $short" -ForegroundColor DarkGray }
}

function Q([string]$query) { return (@{ query = $query } | ConvertTo-Json -Compress) }

$r = Send-Request GET "$Api/";                                                           Show-Result " 1. GET /" 200 $r "EduSubmitGraphqlApi"
$r = Send-Request POST "$Api/graphql" (Q "query { assignments { id title isOpen } }");    Show-Result " 2. assignments { id title isOpen }" 200 $r '"isOpen":false}'
$r = Send-Request POST "$Api/graphql" (Q "query {`n  assignments {`n    id`n    title`n    dueDate`n    submissionCount`n  }`n}")
Show-Result " 3. id title dueDate submissionCount" 200 $r '"submissionCount":2'
$r = Send-Request POST "$Api/graphql" (Q "query { assignments { id title maxPoints } }"); Show-Result " 4. BT1 id title maxPoints" 200 $r '"maxPoints":5}'
$r = Send-Request POST "$Api/graphql" (Q "query { assignments { id score } }");          Show-Result " 5. assignments { id score }" 400 $r "Truong khong ho tro: score."
$r = Send-Request POST "$Api/graphql" (Q "");                                            Show-Result " 6. query rong" 400 $r "khong duoc rong"
$r = Send-Request POST "$Api/graphql" (Q "{ assignments { Title } }");                   Show-Result " 7. assignments { Title } (hoa thuong)" 400 $r "Truong khong ho tro: Title."
$r = Send-Request POST "$Api/graphql" (Q "query { assignments { id title } }") $false;   Show-Result " 8. POST thieu Content-Type" 415 $r
$r = Send-Request POST "$Api/graphql" (Q "{ assignments { title submissions { status } } }")
Show-Result " 9. submissions { status } (long nhau)" 400 $r "Truy van can co dang"
$r = Send-Request POST "$Api/graphql" (Q "{ assignment(id: 1) { title } }");             Show-Result "10. assignment(id: 1) { title }" 400 $r "Truy van can co dang"
$r = Send-Request POST "$Api/graphql" (Q "{ assignments { id id title } }");             Show-Result "11. assignments { id id title }" 200 $r '{"id":1,"title":"Bai tap REST API"}'
$r = Send-Request POST "$Api/graphql" (Q "query { banana { id } assignments { id } }");  Show-Result "12. banana { id } assignments { id }" 200 $r '{"assignments":[{"id":1}'
$r = Send-Request GET "$Api/graphql?query=%7Bassignments%7Bid%7D%7D";                    Show-Result "13. GET /graphql?query=..." 405 $r
$r = Send-Request POST "$Api/graphql" '{ "q": "query { assignments { id title } }" }';   Show-Result "14. than { q: ... } sai ten khoa" 400 $r "khong duoc rong"
$r = Send-Request GET "$Api/api/assignments";                                            Show-Result "15. GET /api/assignments (REST)" 200 $r '"submissions":[{"studentCode":"SV001"'

Write-Host ""
Write-Host "Ket qua: dat $($script:dat)/$($script:tong) ca" -ForegroundColor $(if ($script:dat -eq $script:tong) { "Green" } else { "Yellow" })
Remove-Item $tmp, $bodyFile -ErrorAction SilentlyContinue
