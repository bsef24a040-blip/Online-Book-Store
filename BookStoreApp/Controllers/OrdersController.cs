using BookStoreApp.Data;
using BookStoreApp.Hubs;
using BookStoreApp.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookStoreApp.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly IOrderRepository _orderRepo;
        private readonly AppDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public OrdersController(IOrderRepository orderRepo, AppDbContext context, IHubContext<NotificationHub> hubContext)
        {
            _orderRepo = orderRepo;
            _context = context;
            _hubContext = hubContext;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        // Storefront (Browse, Search + Session State Management)
        public async Task<IActionResult> Store(string? search)
        {
            var books = await _context.Books.ToListAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                HttpContext.Session.SetString("LastSearch", search);
                books = books.Where(b => b.Title.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.Search = search;
            ViewBag.LastSearch = HttpContext.Session.GetString("LastSearch");
            ViewBag.CartCount = await _orderRepo.GetCartCountAsync(GetUserId());
            return View(books);
        }

        // File Handling (Upload Book Cover Image)
        [HttpPost]
        public async Task<IActionResult> UploadBookCover(int bookId, IFormFile coverImage)
        {
            if (coverImage != null && coverImage.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                Directory.CreateDirectory(uploadsFolder);

                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(coverImage.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await coverImage.CopyToAsync(stream);
                }

                var book = await _context.Books.FindAsync(bookId);
                if (book != null)
                {
                    book.ImageUrl = "/images/" + fileName;
                    await _context.SaveChangesAsync();
                }
            }
            return RedirectToAction("Store");
        }

        // AJAX Add to Cart
        [HttpPost]
        public async Task<IActionResult> AddToCartAjax(int bookId)
        {
            var userId = GetUserId();
            await _orderRepo.AddToCartAsync(userId, bookId);
            var count = await _orderRepo.GetCartCountAsync(userId);
            return Json(new { success = true, cartCount = count });
        }

        // Shopping Cart Page
        public async Task<IActionResult> Cart()
        {
            var items = await _orderRepo.GetCartItemsAsync(GetUserId());
            return View(items);
        }

        // AJAX Update Quantity (+1 / -1)
        [HttpPost]
        public async Task<IActionResult> UpdateQuantityAjax(int cartItemId, int change)
        {
            await _orderRepo.UpdateQuantityAsync(cartItemId, change);
            return Json(new { success = true });
        }

        // AJAX Remove Item
        [HttpPost]
        public async Task<IActionResult> RemoveItemAjax(int cartItemId)
        {
            await _orderRepo.RemoveFromCartAsync(cartItemId);
            return Json(new { success = true });
        }

        // Checkout + Real-Time SignalR Notification
        [HttpPost]
        public async Task<IActionResult> Checkout(string customerName, string shippingAddress, string phone)
        {
            var userId = GetUserId();
            var cartItems = await _orderRepo.GetCartItemsAsync(userId);
            if (!cartItems.Any()) return RedirectToAction("Cart");

            await _orderRepo.PlaceOrderAsync(userId, customerName, shippingAddress, phone);
            await _hubContext.Clients.All.SendAsync("ReceiveNotification", $"New order placed by {customerName}!");

            TempData["Success"] = "Order placed successfully!";
            return RedirectToAction("MyOrders");
        }

        // User's Order History
        public async Task<IActionResult> MyOrders()
        {
            var orders = await _orderRepo.GetUserOrdersAsync(GetUserId());
            return View(orders);
        }

        // Role-Based Authorization (Admin Only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageOrders()
        {
            var orders = await _orderRepo.GetAllOrdersAsync();
            return View(orders);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int orderId, string status)
        {
            await _orderRepo.UpdateOrderStatusAsync(orderId, status);
            return RedirectToAction("ManageOrders");
        }
    }
}