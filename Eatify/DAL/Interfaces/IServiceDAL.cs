using Eatify.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Eatify.DAL.Interfaces
{

    public interface IServiceDAL
    {
        Task<Service> GetServiceAsync(int serviceId);
        Task<(bool Success, string? ErrorMessage)> UpdateRestaurantServicesAsync(int restaurantId, Service newLunchService, Service newDinnerService);
        Task<List<Service>> GetServicesByRestaurantIdAsync(int restaurantId);
    }
}