using ABCRetail.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.Controllers
{
    public class BlobController : Controller
    {
        private readonly AzureStorageService _storage;

        public BlobController(AzureStorageService storage)
        {
            _storage = storage;
        }

        public async Task<IActionResult> Index()
        {
            var blobs = await _storage.GetImagesAsync();
            return View(blobs);
        }

        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a valid file.";
                return RedirectToAction("Index");
            }
            await _storage.UploadImageAsync(file);
            await _storage.SendOrderMessageAsync($"Image uploaded: {file.FileName}");
            TempData["Success"] = $"Image '{file.FileName}' uploaded successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string blobName)
        {
            await _storage.DeleteBlobAsync(blobName);
            TempData["Success"] = "Image deleted successfully.";
            return RedirectToAction("Index");
        }
    }
}