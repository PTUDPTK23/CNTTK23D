param([string[]]$Names)

$ErrorActionPreference = 'Stop'

$outputDirectory = Join-Path $PSScriptRoot 'anh'
$allFileNames = @(
    'B1.png', 'B2.png', 'B3.png', 'B4.png', 'B5.png', 'B6.png', 'B7.png',
    'E4.png', 'E5.png', 'P3.png', 'P4.png', 'P5.png', 'P7.png',
    'PT1.png', 'PT2a.png', 'PT2b.png', 'PT3.png', 'PT4a.png', 'PT4b.png'
)
if ($Names -and $Names.Count -gt 0) {
    $fileNames = @($Names | ForEach-Object {
        $candidate = $_.Trim()
        if (-not $candidate.EndsWith('.png', [StringComparison]::OrdinalIgnoreCase)) { $candidate += '.png' }
        if ($candidate -notin $allFileNames) { throw "Unknown capture name: $candidate" }
        $candidate
    })
} else {
    $fileNames = $allFileNames
}

New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms

$captureSource = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public static class VsCodeScreenCapture
{
    private const int WmHotKey = 0x0312;
    private const int CaptureHotKeyId = 1;
    private const int StopHotKeyId = 2;
    private const uint VkF9 = 0x78;
    private const uint VkF10 = 0x79;

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public IntPtr Hwnd;
        public uint Id;
        public UIntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public Point Position;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetMessage(out Message message, IntPtr window, uint min, uint max);

    public static void Run(string outputDirectory, string[] fileNames)
    {
        if (!RegisterHotKey(IntPtr.Zero, CaptureHotKeyId, 3, VkF9))
            throw new InvalidOperationException("Khong dang ky duoc Ctrl+Alt+F9. Hay dong phien chup cu roi chay lai script.");
        if (!RegisterHotKey(IntPtr.Zero, StopHotKeyId, 3, VkF10))
        {
            UnregisterHotKey(IntPtr.Zero, CaptureHotKeyId);
            throw new InvalidOperationException("Khong dang ky duoc F10.");
        }

        try
        {
            Console.WriteLine("Ctrl+Alt+F9 = chup man hinh; Ctrl+Alt+F10 = dung. Anh luu vao: " + outputDirectory);
            Console.WriteLine("Hay mo dung ket qua trong VS Code, bam Ctrl+Alt+F9 de chup ten dang chon.");
            int index = 0;
            while (index < fileNames.Length)
            {
                Message message;
                int result = GetMessage(out message, IntPtr.Zero, 0, 0);
                if (result <= 0) break;
                if (message.Id != WmHotKey) continue;

                ulong hotKey = message.WParam.ToUInt64();
                if (hotKey == StopHotKeyId) break;
                if (hotKey != CaptureHotKeyId) continue;

                Rectangle bounds = Screen.PrimaryScreen.Bounds;
                using (Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height))
                {
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                        graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size);
                    string path = Path.Combine(outputDirectory, fileNames[index]);
                    bitmap.Save(path, ImageFormat.Png);
                    Console.WriteLine("Da chup " + path);
                }
                index++;
            }
            Console.WriteLine("Da chup " + index + "/" + fileNames.Length + " anh.");
        }
        finally
        {
            UnregisterHotKey(IntPtr.Zero, CaptureHotKeyId);
            UnregisterHotKey(IntPtr.Zero, StopHotKeyId);
        }
    }
}
'@

Add-Type -TypeDefinition $captureSource -ReferencedAssemblies 'System.Drawing.dll', 'System.Windows.Forms.dll'
[VsCodeScreenCapture]::Run($outputDirectory, $fileNames)
