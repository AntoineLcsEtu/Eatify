using Eatify.DAL.Interfaces;
using System.Collections.Generic;

namespace Eatify.Models
{
    public class Menu : Meal
    {
        private readonly List<Dish>dishes = new List<Dish>();
        public IReadOnlyList<Dish> Dishes => dishes.AsReadOnly();

        public Menu() : base()
        {
        }

        public Menu(int id, int restaurantId, string name, decimal price, IEnumerable<Dish> dishes = null) : base(id, restaurantId, name, price)
        {
            if (dishes == null || !dishes.Any())
                throw new ArgumentException("Un menu doit contenir au moins un plat.");
            foreach (var dish in dishes)
            {
                AddDish(dish);
            }
        }

        public void AddDish(Dish dish)
        {
            if (dish == null)
                throw new ArgumentNullException(nameof(dish));
            if (RestaurantId != 0 && dish.RestaurantId != 0 && dish.RestaurantId != RestaurantId)
                throw new ArgumentException("Le plat doit appartenir au même restaurant que le menu.");
            if (!dishes.Contains(dish))
            {
                dishes.Add(dish);
                dish.RestaurantId = this.RestaurantId; 
                if (!dish.Menus.Contains(this))
                {
                    dish.AddMenu(this); 
                }
            }
        }

        public void RemoveDish(Dish dish)
        {
            if (dish != null && dishes.Contains(dish))
            {
                if (dishes.Count == 1)
                    throw new InvalidOperationException("Un menu doit contenir au moins un plat.");
                dishes.Remove(dish);
                if (dish.Menus.Contains(this))
                {
                    dish.RemoveMenu(this);
                }
            }
        }

        public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(
        IMealDAL mealDAL, int restaurantId, int[] selectedDishes)
        {
            try
            {
                await mealDAL.UpdateMenuAsync(restaurantId, this, selectedDishes);
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la modification : {ex.Message}");
            }
        }

        public static async Task<List<Menu>> GetMenusByRestaurantIdAsync(int restaurantId, IMealDAL mealDAL)
        {
            if (restaurantId <= 0)
                throw new ArgumentException("L'identifiant du restaurant est invalide.", nameof(restaurantId));

            var menus = await mealDAL.GetMenusByRestaurantIdAsync(restaurantId);
            return menus.ToList();
        }


        public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(IMealDAL mealDAL, int restaurantId)
        {
            try
            {
                await mealDAL.DeleteMenuAsync(restaurantId, this.Id);
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la suppression du menu : {ex.Message}");
            }
        }

        public static async Task<(bool Success, string? ErrorMessage)> CreateMenuAsync(Menu menu, int[] selectedDishIds, IRestaurantDAL restaurantDAL, IMealDAL mealDAL, int userId)
        {
            try
            {
                if (menu == null)
                    return (false, "Le menu fourni est nul.");

                if (selectedDishIds == null || selectedDishIds.Length == 0)
                    return (false, "Au moins un plat doit être sélectionné pour le menu.");

                var restaurant = await restaurantDAL.GetRestaurantByOwnerIdAsync(userId);
                if (restaurant == null)
                    return (false, "Aucun restaurant associé à ce compte.");

                menu.RestaurantId = restaurant.Id;

                await mealDAL.CreateMenuAsync(restaurant.Id, menu, selectedDishIds);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la création du menu : {ex.Message}");
            }
        }

    }
}
