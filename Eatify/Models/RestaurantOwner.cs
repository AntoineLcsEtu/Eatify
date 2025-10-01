using Eatify.DAL.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace Eatify.Models
{
    public class RestaurantOwner : Person 
    {
        private string afsca;

        public RestaurantOwner(int id, string firstName, string lastName, string password, string email)
            : base(id, firstName, lastName, password, email)
        {
        }

        public RestaurantOwner() : base(0, "", "", "", "")
        {
        }

        public string AFSCA
        {
            get => afsca;
            set => afsca = value;
        }

        public int? RestaurantId { get; set; }

        public async Task<Restaurant?> GetRestaurantAsync(IRestaurantDAL restaurantDAL)
        {
            if (this.Id == 0)
                return null;
            if (restaurantDAL == null)
                throw new ArgumentNullException(nameof(restaurantDAL), "L'accès à la base de données est requis.");

            var restaurant = await restaurantDAL.GetRestaurantByOwnerIdAsync(this.Id);
            if (restaurant != null)
            {
                this.RestaurantId = restaurant.Id;
            }
            else
            {
                this.RestaurantId = null;
            }
            return restaurant;
        }

        public async Task<(Restaurant? restaurant, List<Dish> dishes, List<Menu> menus)> GetRestaurantWithMenuAsync(
            IRestaurantDAL restaurantDAL,
            IMealDAL mealDAL)
        {
            if (Id == 0)
                return (null, new List<Dish>(), new List<Menu>());
            if (restaurantDAL == null)
                throw new ArgumentNullException(nameof(restaurantDAL), "L'accès à la base de données des restaurants est requis.");
            if (mealDAL == null)
                throw new ArgumentNullException(nameof(mealDAL), "L'accès à la base de données des plats/menus est requis.");

            var restaurant = await restaurantDAL.GetRestaurantByOwnerIdAsync(Id);
            if (restaurant == null)
                return (null, new List<Dish>(), new List<Menu>());

            var dishes = (await mealDAL.GetDishesByRestaurantIdAsync(restaurant.Id)).ToList();
            var menus = (await mealDAL.GetMenusByRestaurantIdAsync(restaurant.Id)).ToList();

            return (restaurant, dishes, menus);
        }

        public async Task<Restaurant?> GetExistingRestaurantAsync(IRestaurantDAL restaurantDAL)
        {
            if (Id == 0)
                return null;
            if (restaurantDAL == null)
                throw new ArgumentNullException(nameof(restaurantDAL), "L'accès à la base de données est requis.");

            return await restaurantDAL.GetRestaurantByOwnerIdAsync(Id);
        }

        public async Task<(bool success, string? errorMessage)> CreateRestaurantAsync(Restaurant restaurant, IRestaurantDAL restaurantDAL)
        {
            if (Id == 0)
                return (false, "Utilisateur non identifié.");
            if (restaurant == null)
                return (false, "Le restaurant fourni est nul.");
            if (restaurantDAL == null)
                return (false, "L'accès à la base de données est requis.");

            var existingRestaurant = await restaurantDAL.GetRestaurantByOwnerIdAsync(Id);
            if (existingRestaurant != null)
                return (false, "Vous avez déjà un restaurant associé.");

            restaurant.OwnerId = Id;

            try
            {
                await restaurantDAL.CreateRestaurantAsync(restaurant);
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la création du restaurant : {ex.Message}");
            }
        }

        public static async Task<(bool Success, string? ErrorMessage)> RegisterAsync(RestaurantOwner owner, IAccountDAL accountDAL)
        {
            if (owner == null)
                return (false, "Le restaurateur fourni est nul.");
            if (accountDAL == null)
                return (false, "L'accès à la base de données est requis.");
            if (string.IsNullOrWhiteSpace(owner.Email) || string.IsNullOrWhiteSpace(owner.Password))
                return (false, "L'email et le mot de passe sont requis.");

            var result = await accountDAL.CreateRestaurantOwnerAsync(owner);
            return (result.Success, result.ErrorMessage);
        }
    }
}