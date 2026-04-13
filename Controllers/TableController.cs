using ABCRetail.Models;
using ABCRetail.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetail.Controllers
{
    public class TableController : Controller
    {
        private readonly AzureStorageService _storage;

        public TableController(AzureStorageService storage)
        {
            _storage = storage;
        }

        public async Task<IActionResult> Customers()
        {
            var customers = await _storage.GetCustomersAsync();
            return View(customers);
        }

        [HttpGet]
        public IActionResult AddCustomer() => View(new CustomerProfile());

        [HttpPost]
        public async Task<IActionResult> AddCustomer(CustomerProfile customer)
        {
            await _storage.AddCustomerAsync(customer);
            TempData["Success"] = "Customer profile added successfully.";
            return RedirectToAction("Customers");
        }

        public async Task<IActionResult> Products()
        {
            var products = await _storage.GetProductsAsync();
            return View(products);
        }

        [HttpGet]
        public IActionResult AddProduct() => View(new ProductInfo());

        [HttpPost]
        public async Task<IActionResult> AddProduct(ProductInfo product)
        {
            await _storage.AddProductAsync(product);
            TempData["Success"] = "Product added successfully.";
            return RedirectToAction("Products");
        }
    }
}