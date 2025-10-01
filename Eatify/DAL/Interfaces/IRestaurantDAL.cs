using System.Collections.Generic;
using System.Threading.Tasks;
using Eatify.Models;

namespace Eatify.DAL.Interfaces
{
    public interface IRestaurantDAL
    {
        Task<Restaurant> CreateRestaurantAsync(Restaurant restaurant);
        Task<Restaurant> GetRestaurantByOwnerIdAsync(int ownerId);
        Task<IEnumerable<Restaurant>> GetAllRestaurantsWithServicesAsync();
        Task<IEnumerable<Service>> GetServicesByRestaurantIdAsync(int restaurantId);
        Task UpdateRestaurantServicesAsync(int restaurantId, Service newLunchService, Service newDinnerService);

        Task<Restaurant> GetRestaurantByIdAsync(int restaurantId);
        Task<Service> GetServiceByIdAsync(int serviceId);

    }
}