using Eatify.DAL.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace Eatify.Models
{
    public enum DishesTypeEnum
    {
        Starter,
        Main,
        Dessert
    }

    public class Dish : Meal
    {
        private DishesTypeEnum type;
        private readonly List<Menu> menus = new List<Menu>();

        [Required(ErrorMessage = "Le type de plat est requis.")]
        [Display(Name = "Type de plat")]
        public DishesTypeEnum Type
        {
            get => type;
            set
            {
                if (!Enum.IsDefined(typeof(DishesTypeEnum), value))
                    throw new ArgumentException("Type is not valid.");
                type = value;
            }
        }

        public IReadOnlyList<Menu> Menus => menus.AsReadOnly();

        public Dish() : base()
        {
            Type = DishesTypeEnum.Main;
        }

        public Dish(int id, int restaurantId, string name, decimal price, DishesTypeEnum type) : base(id, restaurantId, name, price)
        {
            Type = type;
        }

        public void AddMenu(Menu menu)
        {
            if (menu == null)
                throw new ArgumentNullException(nameof(menu));
            if (RestaurantId != 0 && menu.RestaurantId != 0 && menu.RestaurantId != RestaurantId)
                throw new ArgumentException("Le menu doit appartenir au même restaurant que le plat.");
            if (!menus.Contains(menu))
            {
                menus.Add(menu);
                if (!menu.Dishes.Contains(this))
                {
                    menu.AddDish(this); 
                }
            }
        }

        public void RemoveMenu(Menu menu)
        {
            if (menu != null && menus.Contains(menu))
            {
                menus.Remove(menu);
                if (menu.Dishes.Contains(this))
                {
                    menu.RemoveDish(this); 
                }
            }
        }

        public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(IMealDAL mealDAL)
        {
            try
            {
                await mealDAL.UpdateDishAsync(this);
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la modification : {ex.Message}");
            }
        }

        public static async Task<List<Dish>> GetDishesByRestaurantIdAsync(int restaurantId, IMealDAL mealDAL)
        {
            if (restaurantId <= 0)
                throw new ArgumentException("L'identifiant du restaurant est invalide.", nameof(restaurantId));

            var dishes = await mealDAL.GetDishesByRestaurantIdAsync(restaurantId);
            return dishes.ToList();
        }

        public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(IMealDAL mealDAL, int restaurantId)
        {
            try
            {
                await mealDAL.DeleteDishAsync(restaurantId, this.Id);
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la suppression du plat : {ex.Message}");
            }
        }

        public static async Task<(bool Success, string? ErrorMessage)> CreateDishAsync(Dish dish, IRestaurantDAL restaurantDAL, IMealDAL mealDAL, int userId)
        {
            try
            {
                if (dish == null)
                    return (false, "Le plat fourni est nul.");

                var restaurant = await restaurantDAL.GetRestaurantByOwnerIdAsync(userId);
                if (restaurant == null)
                    return (false, "Aucun restaurant associé à ce compte.");

                dish.RestaurantId = restaurant.Id;

                await mealDAL.CreateDishAsync(restaurant.Id, dish);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la création du plat : {ex.Message}");
            }
        }
    }
}