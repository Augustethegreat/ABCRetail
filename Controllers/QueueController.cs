using ABCRetail.Models;
using ABCRetail.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.Controllers
{
    public class QueueController : Controller
    {
        private readonly AzureStorageService _storage;

        public QueueController(AzureStorageService storage)
        {
            _storage = storage;
        }

        public async Task<IActionResult> Index()
        {
            var messages = await _storage.PeekOrderMessagesAsync();
            var count = await _storage.GetQueueLengthAsync();
            ViewBag.QueueCount = count;
            return View(messages);
        }

        [HttpGet]
        public IActionResult SendMessage() => View(new OrderMessage());

        [HttpPost]
        public async Task<IActionResult> SendMessage(OrderMessage order)
        {
            var message = $"Processing order | OrderID: {order.OrderId} | Customer: {order.CustomerName} | Product: {order.ProductName} | Qty: {order.Quantity} | Image: {order.ImageName} | Status: {order.Status}";
            await _storage.SendOrderMessageAsync(message);
            await _storage.WriteLogAsync($"Order queued: {order.OrderId} for {order.CustomerName}");
            TempData["Success"] = $"Order '{order.OrderId}' queued for processing.";
            return RedirectToAction("Index");
        }
    }
}