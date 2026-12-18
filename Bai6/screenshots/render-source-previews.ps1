param([string]$Workspace = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path)

Add-Type -AssemblyName System.Drawing
$outDir = Join-Path $PSScriptRoot 'source-previews'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$cards = @(
    @{ File='TaskQueueDemo/docker-compose.yml' },
    @{ File='TaskQueueDemo/TaskQueueDemo.sln' },
    @{ File='TaskQueueDemo/src/TaskQueueDemo.Contracts/TaskMessage.cs' },
    @{ File='TaskQueueDemo/src/TaskQueueDemo.Sender/Program.cs' },
    @{ File='TaskQueueDemo/src/TaskQueueDemo.Worker/TaskQueueWorker.cs'; Start=1 },
    @{ File='TaskQueueDemo/src/TaskQueueDemo.Worker/TaskQueueWorker.cs'; Start=25 },
    @{ File='TaskQueueDemo/src/TaskQueueDemo.Worker/appsettings.json' },
    @{ File='EduSubmit/EduSubmit.sln' },
    @{ File='EduSubmit/src/EduSubmit.Contracts/Messages.cs' },
    @{ File='EduSubmit/src/Submission.Api/Program.cs' },
    @{ File='EduSubmit/src/Submission.Api/RabbitMqPublisher.cs' },
    @{ File='EduSubmit/src/Grading.Worker/GradingWorker.cs' },
    @{ File='EduSubmit/requests.http' }
)

$bg = [System.Drawing.Color]::FromArgb(12, 24, 42)
$white = [System.Drawing.Brushes]::White
$mono = [System.Drawing.Font]::new('Consolas', 13, [System.Drawing.FontStyle]::Regular)

for ($i = 0; $i -lt $cards.Count; $i++) {
    $card = $cards[$i]
    $path = Join-Path $Workspace $card.File
    $allLines = [System.IO.File]::ReadAllLines($path, [System.Text.Encoding]::UTF8)
    $start = if ($card.Start) { $card.Start } else { 1 }
    $take = [Math]::Min(100, $allLines.Length - $start + 1)
    $source = @($allLines | Select-Object -Skip ($start - 1) -First $take)
    $displayLines = [System.Collections.Generic.List[string]]::new()
    for ($line = 0; $line -lt $source.Count; $line++) {
        $remaining = $source[$line]
        $prefix = '{0,3}  ' -f ($start + $line)
        $displayLines.Add($prefix + $remaining.Substring(0, [Math]::Min(112, $remaining.Length)))
        if ($remaining.Length -gt 112) { $remaining = $remaining.Substring(112) } else { $remaining = '' }
        while ($remaining.Length -gt 0) {
            $displayLines.Add('     ' + $remaining.Substring(0, [Math]::Min(112, $remaining.Length)))
            if ($remaining.Length -gt 112) { $remaining = $remaining.Substring(112) } else { $remaining = '' }
        }
    }
    $height = [Math]::Max(150, 50 + ($displayLines.Count * 22))
    $bitmap = [System.Drawing.Bitmap]::new(1500, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
    $graphics.Clear($bg)
    $y = 24
    foreach ($text in $displayLines) {
        $graphics.DrawString($text, $mono, $white, 28, $y)
        $y += 22
    }
    $dest = Join-Path $outDir ('moc-{0:D2}.png' -f ($i + 1))
    $bitmap.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    Write-Output $dest
}

$mono.Dispose()
