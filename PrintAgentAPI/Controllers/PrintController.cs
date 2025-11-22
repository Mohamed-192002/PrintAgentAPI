using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Drawing.Printing;

namespace PrintAgentAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PrintController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        public PrintController(IWebHostEnvironment env)
        {
            _env = env;
        }

        public class PrintRequest
        {
            public string Data { get; set; } // base64|printerName
        }

        [HttpPost]
        public async Task<IActionResult> Print([FromBody] PrintRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request?.Data))
                    return BadRequest(new { message = "❌ Request body is empty or invalid." });

                var parts = request.Data.Split('|');
                if (parts.Length != 2)
                    return BadRequest(new { message = "❌ Invalid format. Use 'base64Data|printerName'." });

                string base64Data = parts[0];
                string printerName = parts[1];

                byte[] pdfBytes;
                try
                {
                    pdfBytes = Convert.FromBase64String(base64Data);
                }
                catch
                {
                    return BadRequest(new { message = "❌ Invalid Base64 data." });
                }

                // حفظ الـ PDF مؤقتًا
                string tempPdfPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
                await System.IO.File.WriteAllBytesAsync(tempPdfPath, pdfBytes);

                // مسار SumatraPDF داخل المشروع
                string originalExePath = Path.Combine(_env.WebRootPath, "SumatraPDF", "SumatraPDF.exe");

                if (!System.IO.File.Exists(originalExePath))
                    return BadRequest(new { message = $"❌ SumatraPDF.exe not found at {originalExePath}" });

                if (!PrinterExists(printerName))
                    return BadRequest(new { message = $"❌ Printer '{printerName}' is not installed on this machine." });

                var psi = new ProcessStartInfo
                {
                    FileName = originalExePath,
                    Arguments = $"-print-to \"{printerName}\" \"{tempPdfPath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                await Task.Run(() =>
                {
                    using (Process process = Process.Start(psi))
                    {
                        process.WaitForExit();
                    }
                });

                return Ok(new { message = "✅ Printing started successfully!" });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = "❌ Error while trying to print the PDF.",
                    error = ex.Message
                });
            }
        }


        bool PrinterExists(string printerName)
        {
            foreach (string installedPrinter in PrinterSettings.InstalledPrinters)
            {
                if (installedPrinter.Equals(printerName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }

}
