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
        public async Task<IActionResult> PrintAsync([FromBody] PrintRequest request)
        {
            try
            {
                var parts = request.Data.Split('|');
                if (parts.Length != 2)
                    return BadRequest("Invalid format. Use 'pdfPath|printerName'");

                string pdfPath = parts[0];
                string printer = parts[1];

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = @"C:\Program Files\SumatraPDF\SumatraPDF.exe",
                    Arguments = $"-print-to \"{printer}\" \"{pdfPath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                await Task.Run(() =>
                {
                    using (Process process = Process.Start(psi))
                    {
                        process.WaitForExit(500);
                    }
                });
                return Ok("Printing started successfully!");
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = "Error while trying to print the PDF using SumatraPDF.", error = ex.Message });
            }
        }
    }
}
