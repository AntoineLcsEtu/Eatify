using System.Threading.Tasks;
using Eatify.Models;

namespace Eatify.DAL.Interfaces
{
    public interface IAccountDAL
    {
        Task<Person> GetUserAsync(string email, string password);
        Task<Client> GetClientAsync(int userId);
        Task<OperationResult> CreateClientAsync(Client client);
        Task<OperationResult> CreateRestaurantOwnerAsync(RestaurantOwner restaurantOwner);
    }
}