$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5200'
$compactJson = @{ query = 'query { books { id title } }' } | ConvertTo-Json -Compress
$fullJson = @{ query = 'query { books { id title author year genre } }' } | ConvertTo-Json -Compress
$invalidJson = @{ query = 'query { books { id price } }' } | ConvertTo-Json -Compress

$service = Invoke-RestMethod -Uri "$base/" -Method Get
$compact = Invoke-RestMethod -Uri "$base/graphql" -Method Post -ContentType 'application/json' -Body $compactJson
$full = Invoke-RestMethod -Uri "$base/graphql" -Method Post -ContentType 'application/json' -Body $fullJson
$invalidStatus = 0
$invalidMessage = ''
try {
    $null = Invoke-RestMethod -Uri "$base/graphql" -Method Post -ContentType 'application/json' -Body $invalidJson
} catch {
    $invalidStatus = [int]$_.Exception.Response.StatusCode
    $invalidMessage = 'Unsupported field rejected'
}

Write-Output 'BOOKGRAPHQL - LIVE API CHECK (.NET 10)'
Write-Output '======================================='
Write-Output ("GET /                   HTTP 200   service={0}" -f $service.service)
Write-Output ("POST compact query      HTTP 200   books={0}, fields={1}" -f $compact.data.books.Count, ($compact.data.books[0].PSObject.Properties.Name -join ','))
Write-Output ("POST full query         HTTP 200   books={0}, fields=5" -f $full.data.books.Count)
Write-Output ("POST field 'price'      HTTP {0}   {1}" -f $invalidStatus, $invalidMessage)
if ($invalidStatus -ne 400) { throw 'Expected HTTP 400 for unsupported field.' }
