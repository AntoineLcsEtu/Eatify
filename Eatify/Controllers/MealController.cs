using Microsoft.AspNetCore.Mvc;
using Eatify.DAL.Interfaces;
using Eatify.Models;
using System.Threading.Tasks;

namespace Eatify.Controllers
{
    public class MealController : Controller
    {
        private readonly IMealDAL _mealDAL;
        private readonly IRestaurantDAL _restaurantDAL;

        public MealController(IMealDAL mealDAL, IRestaurantDAL restaurantDAL)
        {
            _mealDAL = mealDAL ?? throw new ArgumentNullException(nameof(mealDAL));
            _restaurantDAL = restaurantDAL ?? throw new ArgumentNullException(nameof(restaurantDAL));
        }

        [HttpGet]
        public IActionResult CreateDish()
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            return View(new Dish());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDish(Dish dish)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(dish);
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var (success, errorMessage) = await Dish.CreateDishAsync(dish, _restaurantDAL, _mealDAL, userId.Value);
            if (!success)
            {
                TempData["ErrorMessage"] = errorMessage;
                return View(dish);
            }

            TempData["SuccessMessage"] = "Plat créé avec succès.";
            return RedirectToAction("Dashboard", "Restaurant");
        }

        [HttpGet]
        public async Task<IActionResult> CreateMenu()
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var restaurant = await Restaurant.GetRestaurantByOwnerIdAsync(userId.Value, _restaurantDAL);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            ViewBag.Dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL);

            return View(new Menu());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMenu(Menu menu, int[] selectedDishes)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var restaurant = await Restaurant.GetRestaurantByOwnerIdAsync(userId.Value, _restaurantDAL);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL); 
                return View(menu);
            }

            var (success, errorMessage) = await Menu.CreateMenuAsync(menu, selectedDishes, _restaurantDAL, _mealDAL, userId.Value);
            if (!success)
            {
                ModelState.AddModelError("", errorMessage ?? "Erreur lors de la création du menu.");
                ViewBag.Dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL);  
                return View(menu);
            }

            TempData["SuccessMessage"] = "Menu créé avec succès.";
            return RedirectToAction("Dashboard", "Restaurant");
        }

        [HttpGet]
        public async Task<IActionResult> EditDish(int id)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var restaurant = await Restaurant.GetRestaurantByOwnerIdAsync(userId.Value, _restaurantDAL);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            var dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL);
            var dish = dishes.FirstOrDefault(d => d.Id == id);
            if (dish == null)
            {
                TempData["ErrorMessage"] = "Plat introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            return View(dish);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDish(Dish dish)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(dish);
            }

            var (success, errorMessage) = await dish.UpdateAsync(_mealDAL);
            if (!success)
            {
                TempData["ErrorMessage"] = errorMessage;
                return View(dish);
            }

            TempData["SuccessMessage"] = "Plat modifié avec succès.";
            return RedirectToAction("Dashboard", "Restaurant");
        }

        [HttpGet]
        public async Task<IActionResult> EditMenu(int id)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var restaurant = await Restaurant.GetRestaurantByOwnerIdAsync(userId.Value, _restaurantDAL);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            var menus = await Menu.GetMenusByRestaurantIdAsync(restaurant.Id, _mealDAL);
            var menu = menus.FirstOrDefault(m => m.Id == id);
            if (menu == null)
            {
                TempData["ErrorMessage"] = "Menu introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            ViewBag.Dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL);
            ViewBag.SelectedDishes = menu.Dishes.Select(d => d.Id).ToArray();

            return View(menu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMenu(Menu menu, int[] selectedDishes)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var restaurant = await Restaurant.GetRestaurantByOwnerIdAsync(userId.Value, _restaurantDAL);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL);
                ViewBag.SelectedDishes = selectedDishes;
                return View(menu);
            }

            var (success, errorMessage) = await menu.UpdateAsync(_mealDAL, restaurant.Id, selectedDishes);
            if (!success)
            {
                TempData["ErrorMessage"] = errorMessage;
                ViewBag.Dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL);
                ViewBag.SelectedDishes = selectedDishes;
                return View(menu);
            }

            TempData["SuccessMessage"] = "Menu modifié avec succès.";
            return RedirectToAction("Dashboard", "Restaurant");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDish(int id)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var restaurant = await Restaurant.GetRestaurantByOwnerIdAsync(userId.Value, _restaurantDAL);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            var dishes = await Dish.GetDishesByRestaurantIdAsync(restaurant.Id, _mealDAL);
            var dish = dishes.FirstOrDefault(d => d.Id == id);
            if (dish == null)
            {
                TempData["ErrorMessage"] = "Plat introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            var (success, errorMessage) = await dish.DeleteAsync(_mealDAL, restaurant.Id);

            if (success)
                TempData["SuccessMessage"] = "Plat supprimé avec succès.";
            else
                TempData["ErrorMessage"] = errorMessage;

            return RedirectToAction("Dashboard", "Restaurant");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMenu(int id)
        {
            if (!HttpContext.Session.GetString("IsLoggedIn").Equals("true") ||
                !HttpContext.Session.GetString("UserType").Equals("RestaurantOwner"))
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var restaurant = await Restaurant.GetRestaurantByOwnerIdAsync(userId.Value, _restaurantDAL);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            var menus = await Menu.GetMenusByRestaurantIdAsync(restaurant.Id, _mealDAL);
            var menu = menus.FirstOrDefault(m => m.Id == id);
            if (menu == null)
            {
                TempData["ErrorMessage"] = "Menu introuvable.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            var (success, errorMessage) = await menu.DeleteAsync(_mealDAL, restaurant.Id);

            if (success)
                TempData["SuccessMessage"] = "Menu supprimé avec succès.";
            else
                TempData["ErrorMessage"] = errorMessage;

            return RedirectToAction("Dashboard", "Restaurant");
        }
    }
}
