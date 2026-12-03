using BookStoreApp.Models;

namespace BookStoreApp.Repositories
{
    public interface IOrderRepository
    {
        Task<List<CartItem>> GetCartItemsAsync(string userId);
        Task AddToCartAsync(string userId, int bookId);
        Task UpdateQuantityAsync(int cartItemId, int change);
        Task RemoveFromCartAsync(int cartItemId);
        Task<int> GetCartCountAsync(string userId);
        Task<Order> PlaceOrderAsync(string userId, string customerName, string address, string phone);
        Task<List<Order>> GetUserOrdersAsync(string userId);
        Task<List<Order>> GetAllOrdersAsync();
        Task UpdateOrderStatusAsync(int orderId, string status);
    }
}