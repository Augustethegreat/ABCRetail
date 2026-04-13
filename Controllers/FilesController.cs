using ABCRetail.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.Controllers
{
    public class FilesController : Controller
    {
        private readonly AzureStorageService _storage;

        public FilesController(AzureStorageService storage)
        {
            _storage = storage;
        }

        public async Task<IActionResult> Index()
        {
            var logs = await _storage.GetLogFilesAsync();
            return View(logs);
        }

        [HttpPost]
        public async Task<IActionResult> WriteLog(string logMessage)
        {
            if (string.IsNullOrWhiteSpace(logMessage))
            {
                TempData["Error"] = "Log message cannot be empty.";
                return RedirectToAction("Index");
            }
            await _storage.WriteLogAsync(logMessage);
            TempData["Success"] = "Log entry written successfully.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Download(string fileName)
        {
            var (content, name) = await _storage.DownloadLogAsync(fileName);
            return File(content, "text/plain", name);
        }
    }
}