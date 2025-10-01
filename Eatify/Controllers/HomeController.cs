using Eatify.DAL.Interfaces;
using Eatify.Models;
using Eatify.Utilities;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Eatify.Controllers
{
    public class HomeController : Controller
    {
        private readonly IRestaurantDAL _restaurantDAL;
        private readonly IMealDAL _mealDAL;
        private readonly IOrderDAL _orderDAL;
        private readonly IAccountDAL _accountDAL;

        public HomeController(IRestaurantDAL restaurantDAL, IMealDAL mealDAL, IOrderDAL orderDAL, IAccountDAL accountDAL)
        {
            _restaurantDAL = restaurantDAL;
            _mealDAL = mealDAL;
            _orderDAL = orderDAL;
            _accountDAL = accountDAL;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["UserId"] = HttpContext.Session.GetInt32("UserId")?.ToString();
            ViewData["UserType"] = HttpContext.Session.GetString("UserType");
            ViewData["IsLoggedIn"] = HttpContext.Session.GetString("IsLoggedIn") == "true";

            var restaurants = await Restaurant.GetAllRestaurantsWithServicesAsync(_restaurantDAL);
            return View(restaurants);
        }

        public async Task<IActionResult> Details(int id)
        {
            ViewData["UserId"] = HttpContext.Session.GetInt32("UserId")?.ToString();
            ViewData["UserType"] = HttpContext.Session.GetString("UserType");
            ViewData["IsLoggedIn"] = HttpContext.Session.GetString("IsLoggedIn") == "true";

            var restaurant = await Restaurant.GetAllRestaurantsWithServicesAsync(_restaurantDAL);
            var selectedRestaurant = restaurant.FirstOrDefault(r => r.Id == id);
            if (selectedRestaurant == null)
            {
                return NotFound();
            }
            return View(selectedRestaurant);
        }

        public async Task<IActionResult> ViewMenu(int restaurantId)
        {
            var restaurant = (await Restaurant.GetAllRestaurantsWithServicesAsync(_restaurantDAL)).FirstOrDefault(r => r.Id == restaurantId);
            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("Index");
            }

            var dishes = await Dish.GetDishesByRestaurantIdAsync(restaurantId,_mealDAL);
            var menus = await Menu.GetMenusByRestaurantIdAsync(restaurantId,_mealDAL);

            var cart = SessionHelper.GetCart(HttpContext.Session);
            var cartItems = new Dictionary<Meal, int>();
            foreach (var item in cart.Items)
            {
                var meal = await Meal.GetMealByIdAsync(_mealDAL, item.Key); 
                if (meal != null)
                {
                    cartItems.Add(meal, item.Value);
                }
            }

            ViewBag.Restaurant = restaurant;
            ViewBag.Dishes = dishes;
            ViewBag.Menus = menus;
            ViewBag.CartItems = cartItems;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int mealId, string mealType, int quantity, int restaurantId)
        {
            if (quantity < 1)
            {
                TempData["ErrorMessage"] = "La quantité doit être supérieure à 0.";
                return RedirectToAction("ViewMenu", new { restaurantId });
            }

            var meal = await Meal.GetMealByIdAsync(_mealDAL, mealId); 
            if (meal == null)
            {
                TempData["ErrorMessage"] = "Plat ou menu introuvable.";
                return RedirectToAction("ViewMenu", new { restaurantId });
            }

            if (meal.RestaurantId != restaurantId)
            {
                TempData["ErrorMessage"] = "Le plat ou menu n'appartient pas à ce restaurant.";
                return RedirectToAction("ViewMenu", new { restaurantId });
            }

            var cart = SessionHelper.GetCart(HttpContext.Session);

            if (cart.Items.Any())
            { 
                var firstMealId = cart.Items.Keys.First();
                var firstMeal = await Meal.GetMealByIdAsync(_mealDAL, firstMealId); 
                if (firstMeal != null && firstMeal.RestaurantId != restaurantId)
                {
                    cart.Clear();
                    SessionHelper.SetCart(HttpContext.Session, cart);
                    TempData["WarningMessage"] = "Le panier a été vidé car vous avez ajouté un item d'un autre restaurant.";
                }
            }

            cart.AddItem(mealId, quantity);
            SessionHelper.SetCart(HttpContext.Session, cart);

            TempData["SuccessMessage"] = $"{meal.Name} ajouté au panier.";
            return RedirectToAction("ViewMenu", new { restaurantId });
        }

    }
}