using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Drywall;

public partial class Main
{
    // Windows PowerShell 5.1 exposes the inbox WinRT OCR API. Only the fixed
    // program is passed as code. Image bytes travel through standard input.
    const string ReadPageScript = """
        $ErrorActionPreference = 'Stop'
        [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
        Add-Type -AssemblyName System.Runtime.WindowsRuntime
        $null = [Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime]
        $null = [Windows.Graphics.Imaging.BitmapDecoder,Windows.Foundation,ContentType=WindowsRuntime]
        $null = [Windows.Graphics.Imaging.SoftwareBitmap,Windows.Foundation,ContentType=WindowsRuntime]
        $null = [Windows.Media.Ocr.OcrResult,Windows.Foundation,ContentType=WindowsRuntime]
        $bridge = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
            $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and
            $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
        } | Select-Object -First 1
        function Resolve-Operation($operation, $resultType) {
            $task = $bridge.MakeGenericMethod($resultType).Invoke($null,@($operation))
            $task.GetAwaiter().GetResult()
        }
        $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()
        if ($null -eq $engine) { throw 'No Windows OCR language is available.' }
        $buffer = [System.IO.MemoryStream]::new()
        [Console]::OpenStandardInput().CopyTo($buffer)
        $buffer.Position = 0
        $stream = [System.IO.WindowsRuntimeStreamExtensions]::AsRandomAccessStream($buffer)
        $decoder = Resolve-Operation ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
        $bitmap = Resolve-Operation ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
        $result = Resolve-Operation ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
        foreach ($line in $result.Lines) { [Console]::WriteLine($line.Text) }
        """;

    // Positioned lines for height reading. The page is read in tiles no larger than the
    // engine's limit, overlapping so a note cut by one tile edge is whole in the next.
    // Coordinates are written in invariant culture so comma-decimal Windows settings parse.
    const string ReadLinesScript = """
        $ErrorActionPreference = 'Stop'
        [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
        Add-Type -AssemblyName System.Runtime.WindowsRuntime
        $null = [Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime]
        $null = [Windows.Graphics.Imaging.BitmapDecoder,Windows.Foundation,ContentType=WindowsRuntime]
        $null = [Windows.Graphics.Imaging.SoftwareBitmap,Windows.Foundation,ContentType=WindowsRuntime]
        $null = [Windows.Graphics.Imaging.BitmapTransform,Windows.Foundation,ContentType=WindowsRuntime]
        $null = [Windows.Media.Ocr.OcrResult,Windows.Foundation,ContentType=WindowsRuntime]
        $bridge = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
            $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and
            $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
        } | Select-Object -First 1
        function Resolve-Operation($operation, $resultType) {
            $task = $bridge.MakeGenericMethod($resultType).Invoke($null,@($operation))
            $task.GetAwaiter().GetResult()
        }
        $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()
        if ($null -eq $engine) { throw 'No Windows OCR language is available.' }
        $buffer = [System.IO.MemoryStream]::new()
        [Console]::OpenStandardInput().CopyTo($buffer)
        $buffer.Position = 0
        $stream = [System.IO.WindowsRuntimeStreamExtensions]::AsRandomAccessStream($buffer)
        $decoder = Resolve-Operation ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
        $inv = [System.Globalization.CultureInfo]::InvariantCulture
        $max = [Math]::Min(4000, [int][Windows.Media.Ocr.OcrEngine]::MaxImageDimension)
        $overlap = [Math]::Min(300, [int]($max / 4))
        $W = [int]$decoder.PixelWidth; $H = [int]$decoder.PixelHeight
        for ($y = 0; $y -lt $H; $y += $max - $overlap) {
            for ($x = 0; $x -lt $W; $x += $max - $overlap) {
                $bounds = New-Object Windows.Graphics.Imaging.BitmapBounds
                $bounds.X = $x; $bounds.Y = $y
                $bounds.Width = [Math]::Min($max, $W - $x); $bounds.Height = [Math]::Min($max, $H - $y)
                $transform = [Windows.Graphics.Imaging.BitmapTransform]::new()
                $transform.Bounds = $bounds
                $bitmap = Resolve-Operation ($decoder.GetSoftwareBitmapAsync([Windows.Graphics.Imaging.BitmapPixelFormat]::Bgra8,
                    [Windows.Graphics.Imaging.BitmapAlphaMode]::Premultiplied, $transform,
                    [Windows.Graphics.Imaging.ExifOrientationMode]::IgnoreExifOrientation,
                    [Windows.Graphics.Imaging.ColorManagementMode]::DoNotColorManage)) ([Windows.Graphics.Imaging.SoftwareBitmap])
                $result = Resolve-Operation ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
                foreach ($line in $result.Lines) {
                    $l = [double]::MaxValue; $t = [double]::MaxValue; $r = 0.0; $b = 0.0
                    foreach ($word in $line.Words) {
                        $q = $word.BoundingRect
                        $l = [Math]::Min($l, $q.X); $t = [Math]::Min($t, $q.Y)
                        $r = [Math]::Max($r, $q.X + $q.Width); $b = [Math]::Max($b, $q.Y + $q.Height)
                    }
                    if ($r -le $l) { continue }
                    $text = $line.Text -replace "[`t`r`n]", ' '
                    [Console]::WriteLine([string]::Format($inv, "{0:0.##}`t{1:0.##}`t{2:0.##}`t{3:0.##}`t{4}", [object[]]@(($l + $x), ($t + $y), ($r - $l), ($b - $t), $text)))
                }
                if ($x + $max -ge $W) { break }
            }
            if ($y + $max -ge $H) { break }
        }
        """;

    // Runs a fixed PowerShell program on a PNG passed through standard input.
    static async Task<string> RunOcr(string script, BitmapSource image, TimeSpan limit, CancellationToken token = default)
    {
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image));
        using var input = new MemoryStream();
        png.Save(input);
        input.Position = 0;
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
            RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8
        };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        info.ArgumentList.Add("-Command");
        info.ArgumentList.Add(script);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Cannot start Windows OCR.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(limit);
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        try
        {
            await input.CopyToAsync(process.StandardInput.BaseStream, timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            var reason = await error;
            Rules.Require(process.ExitCode == 0, "Windows OCR unavailable. Check Windows OCR languages and PowerShell access. " +
                reason[..Math.Min(reason.Length, 240)]);
            return await output;
        }
        finally { if (!process.HasExited) process.Kill(true); }
    }

    // A page read by OCR, as positioned text in page units. It is drawn strip by strip (Blueprint.Strip).
    static async Task<List<TextPiece>> RecognizeLines(Blueprint pdf, int number, CancellationToken token)
    {
        var lines = new List<OcrLine>();
        int width = 1;
        for (int i = 0; await pdf.Strip(number, i) is { } strip; i++)
        {
            token.ThrowIfCancellationRequested();
            width = strip.Width;
            var image = BitmapSource.Create(strip.Width, strip.Height, 96, 96, PixelFormats.Gray8, null, strip.Pixels, strip.Width);
            lines.AddRange(OcrText.Parse(await RunOcr(ReadLinesScript, image, TimeSpan.FromMinutes(3), token), strip.Top));
        }
        return OcrText.Pieces(lines, width);
    }

    // One part of a page for Pick height (ClickReader). The lines are in pixels of the picture given.
    static async Task<List<OcrLine>> RecognizePart(PagePart part, CancellationToken token = default) =>
        OcrText.Parse(await RunOcr(ReadLinesScript, BitmapSource.Create(part.Width, part.Height, 96, 96, PixelFormats.Bgra32, null, part.Pixels, 4 * part.Width), TimeSpan.FromSeconds(40), token));

    // OCR for Auto heights: scanned pages only. After the first failure (no OCR language,
    // PowerShell blocked) the remaining scanned pages are left unread and reported.
    Func<int, CancellationToken, Task<List<TextPiece>>> HeightOcr(Blueprint pdf, Action<string> report, List<string> problems) =>
        async (number, token) =>
        {
            if (problems.Count > 0) return [];
            report($"Reading scanned page {number} with OCR…");
            try { return await RecognizeLines(pdf, number, token); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception ex) { problems.Add(ex.Message); return []; }
        };

    static async Task<string> Recognize(BitmapSource source)
    {
        double scale = Math.Min(1, 3200.0 / Math.Max(source.PixelWidth, source.PixelHeight));
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(new TransformedBitmap(source, new ScaleTransform(scale, scale))));
        using var input = new MemoryStream();
        png.Save(input);
        input.Position = 0;
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
            RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8
        };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        info.ArgumentList.Add("-Command");
        info.ArgumentList.Add(ReadPageScript);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Cannot start Windows OCR.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        try
        {
            await input.CopyToAsync(process.StandardInput.BaseStream, timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            var reason = await error;
            Rules.Require(process.ExitCode == 0, "Windows OCR unavailable. Check Windows OCR languages and PowerShell access. " +
                reason[..Math.Min(reason.Length, 240)]);
            return await output;
        }
        finally { if (!process.HasExited) process.Kill(true); }
    }

    async void ReadScan(object sender, RoutedEventArgs e)
    {
        if (Plan.Source is not BitmapSource image) return;
        string? result = null;
        await Run("Recognizing printed text locally…", async () =>
        {
            result = await Recognize(image);
            Status.Text = "OCR complete • Verify dimensions against the drawing.";
        });
        if (result == null) return;
        var d = new Dialog(this, $"Recognized text • page {page}", "Close", 620);
        d.Note("Check numbers and tags against the plan. Recognized text is temporary.");
        d.Add(new TextBox { Text = string.IsNullOrWhiteSpace(result) ? "No text found." : result,
            IsReadOnly = true, Height = 400, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        d.Run(() => { });
    }
}
