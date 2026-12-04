param([string]$BaseUrl = 'http://localhost:5104')

$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')

function Invoke-GraphqlBody([string]$Body) {
    Invoke-WebRequest -Uri "$BaseUrl/graphql" -Method Post -ContentType 'application/json' @bodyParameters -Body $Body
}

function ConvertTo-QueryBody([string]$Query) {
    @{ query = $Query } | ConvertTo-Json -Compress
}

$bodyParameters = @{ SkipHttpErrorCheck = $true; TimeoutSec = 5 }
$cases = @(
    @{ Body = '{}'; Code = 400; Message = 'Thiếu trường query' }
    @{ Body = ConvertTo-QueryBody '{ courses { id } }'; Code = 200; Message = "Trường gốc 'courses'" }
    @{ Body = ConvertTo-QueryBody '{ assignments }'; Code = 200; Message = 'phải có danh sách trường' }
    @{ Body = ConvertTo-QueryBody '{ assignments {} }'; Code = 200; Message = 'Phải chọn ít nhất một trường' }
    @{ Body = ConvertTo-QueryBody '{ assignments { deadline } }'; Code = 200; Message = "Trường 'deadline'" }
    @{ Body = ConvertTo-QueryBody '{ assignments { id { value } } }'; Code = 200; Message = 'là giá trị đơn' }
    @{ Body = ConvertTo-QueryBody '{ assignments { id }'; Code = 200; Message = "Cần dấu '}' đóng truy vấn" }
    @{ Body = '{"query":'; Code = 400; Message = 'Body phải là JSON' }
)

for ($index = 0; $index -lt $cases.Count; $index++) {
    $case = $cases[$index]
    $response = Invoke-GraphqlBody $case.Body
    $json = $response.Content | ConvertFrom-Json -AsHashtable
    $message = $json.errors[0].message
    $number = $index + 1

    if ($response.StatusCode -ne $case.Code -or $json.Contains('data') -or -not $message.Contains($case.Message)) {
        throw "Ca ${number}: HTTP $($response.StatusCode) $($response.Content)"
    }

    "Ca ${number}: HTTP $($response.StatusCode) | $message"
}

# Tạo một lượt nộp mẫu trên máy chủ local để kiểm tra nguồn dữ liệu của resolver.
$countQuery = ConvertTo-QueryBody '{ assignments { id submissionCount } }'
function Get-FourthAssignmentCount {
    $response = Invoke-GraphqlBody $countQuery
    $json = $response.Content | ConvertFrom-Json -AsHashtable
    if ($response.StatusCode -ne 200 -or $json.Contains('errors')) {
        throw "Không đọc được submissionCount: $($response.Content)"
    }

    ($json.data.assignments | Where-Object { $_.id -eq 4 }).submissionCount
}

$before = Get-FourthAssignmentCount
$submission = @{
    assignmentId = 4
    studentCode = 'SV-VERIFY'
    repositoryUrl = 'https://example.org/edusubmit-test'
} | ConvertTo-Json -Compress
$created = Invoke-WebRequest -Uri "$BaseUrl/api/submissions" -Method Post -ContentType 'application/json' -Body $submission -TimeoutSec 5
$after = Get-FourthAssignmentCount

if ($created.StatusCode -ne 201 -or $null -eq $before -or $after -ne ($before + 1)) {
    throw "submissionCount phải tăng đúng 1 sau khi thêm lượt nộp."
}

"Resolver: Bài 4 có $before lượt nộp trước và $after lượt sau khi REST trả 201."
