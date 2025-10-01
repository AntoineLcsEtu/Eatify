using Eatify.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Eatify.DAL.Interfaces
{
    public interface IOrderDAL
    {
        Task<OperationResult> CreateOrderAsync(Order order);
        Task<List<Order>> GetOrdersByRestaurantIdAsync(int restaurantId);
        Task<OperationResult> UpdateOrderStatusAsync(int orderId, OrderStatusEnum status);
    }
}