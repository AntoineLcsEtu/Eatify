using Eatify.Models;
using System.Threading.Tasks;

namespace Eatify.DAL.Interfaces
{
    public interface IMealDAL
    {
        Task CreateDishAsync(int restaurantId, Dish dish);
        Task CreateMenuAsync(int restaurantId, Menu menu, int[] selectedDishIds);
        Task<IEnumerable<Dish>> GetDishesByRestaurantIdAsync(int restaurantId);
        Task<IEnumerable<Menu>> GetMenusByRestaurantIdAsync(int restaurantId);
        Task UpdateDishAsync(Dish dish);
        Task UpdateMenuAsync(int restaurantId, Menu menu, int[] selectedDishIds);
        Task DeleteDishAsync(int restaurantId, int dishId);
        Task DeleteMenuAsync(int restaurantId, int menuId);

        Task<Menu> GetMenuByIdAsync(int menuId);
        Task<Restaurant> GetRestaurantAsync(int restaurantId);
        Task<Meal> GetMealByIdAsync(int mealId);
        Task<Dish> GetDishByIdAsync(int dishId);

    }
}