# kiem-tra-requests.ps1 – chạy lần lượt các ca của requests.http bằng curl.exe của Windows, in mã trạng thái THẬT
# Cần: máy chủ BookGraphql.Api chạy cổng 5200
#   .\kiem-tra-requests.ps1
param([string]$Api = "http://localhost:5200")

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
    Write-Host ("{0,-34} mong doi {1}  thuc te {2}" -f $name, $expect, $r.Code)
    $short = if ($r.Body.Length -gt 95) { $r.Body.Substring(0, 95) + "..." } else { $r.Body }
    if ($short) { Write-Host "      $short" -ForegroundColor DarkGray }
}

function Q([string]$query) { return (@{ query = $query } | ConvertTo-Json -Compress) }

$r = Send-Request GET "$Api/";                                                   Show-Result " 1. GET /" 200 $r "BookGraphqlApi"
$r = Send-Request POST "$Api/graphql" (Q "query { books { id title } }");        Show-Result " 2. books { id title }" 200 $r '"title":"C# in Depth"}'
$r = Send-Request POST "$Api/graphql" (Q "query {`n  books {`n    id`n    title`n    author`n    year`n    genre`n  }`n}")
Show-Result " 3. books { 5 truong, nhieu dong }" 200 $r '"genre":"Programming"'
$r = Send-Request POST "$Api/graphql" (Q "query { books { id price } }");        Show-Result " 4. books { id price }" 400 $r "Truong khong ho tro: price"
$r = Send-Request POST "$Api/graphql" (Q "");                                    Show-Result " 5. query rong" 400 $r "khong duoc rong"
$r = Send-Request POST "$Api/graphql" (Q "{ books { Title } }");                 Show-Result " 6. books { Title } (hoa thuong)" 400 $r "Truong khong ho tro: Title"
$r = Send-Request POST "$Api/graphql" (Q "{ book(id: 3) { title } }");           Show-Result " 7. book(id: 3) { title }" 400 $r "Truy van can co dang"
$r = Send-Request POST "$Api/graphql" (Q "{ books { id id title } }");           Show-Result " 8. books { id id title }" 200 $r '{"id":1,"title":"C# in Depth"}'
$r = Send-Request GET "$Api/graphql";                                            Show-Result " 9. GET /graphql" 405 $r
$r = Send-Request POST "$Api/graphql" (Q "query { books { id title } }") $false; Show-Result "10. POST thieu Content-Type" 415 $r
$r = Send-Request POST "$Api/graphql" '{ "q": "query { books { id title } }" }'; Show-Result "11. than { q: ... } sai ten khoa" 400 $r "khong duoc rong"

Write-Host ""
Write-Host "Ket qua: dat $($script:dat)/$($script:tong) ca" -ForegroundColor $(if ($script:dat -eq $script:tong) { "Green" } else { "Yellow" })
Remove-Item $tmp, $bodyFile -ErrorAction SilentlyContinue
