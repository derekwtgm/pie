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
