using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace PrintAgentAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PrintController : ControllerBase
    {
        public class PrintRequest
        {
            public string Data { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> Print([FromBody] PrintRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request?.Data))
                    return BadRequest("Request body is empty or invalid.");

                var parts = request.Data.Split('|');
                if (parts.Length != 2)
                    return BadRequest("Invalid format. Use 'base64Data|printerName'.");

                string base64Data = parts[0];
                string printerName = parts[1];

                byte[] pdfBytes;
                try
                {
                    pdfBytes = Convert.FromBase64String(base64Data);
                }
                catch
                {
                    return BadRequest("Invalid Base64 data.");
                }

                string tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
                await System.IO.File.WriteAllBytesAsync(tempFilePath, pdfBytes);

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = @"C:\Program Files\SumatraPDF\SumatraPDF.exe",
                    Arguments = $"-print-to \"{printerName}\" \"{tempFilePath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                try
                {
                    await Task.Run(() =>
                    {
                        using (Process process = Process.Start(psi))
                        {
                            process.WaitForExit();
                        }
                    });

                }
                catch (Exception)
                {

                    return BadRequest("some error!");
                }

                try { System.IO.File.Delete(tempFilePath); } catch { }

                return Ok("✅ Printing started successfully!");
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
    }
}
