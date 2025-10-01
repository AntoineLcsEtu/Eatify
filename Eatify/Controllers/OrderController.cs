using Eatify.DAL.Interfaces;
using Eatify.Models;
using Eatify.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Eatify.Controllers
{
    public class OrderController : Controller
    {
        private readonly IRestaurantDAL _restaurantDAL;
        private readonly IMealDAL _mealDAL;
        private readonly IOrderDAL _orderDAL;
        private readonly IAccountDAL _accountDAL;

        public OrderController(IRestaurantDAL restaurantDAL, IMealDAL mealDAL, IOrderDAL orderDAL, IAccountDAL accountDAL)
        {
            _restaurantDAL = restaurantDAL ?? throw new ArgumentNullException(nameof(restaurantDAL));
            _mealDAL = mealDAL ?? throw new ArgumentNullException(nameof(mealDAL));
            _orderDAL = orderDAL ?? throw new ArgumentNullException(nameof(orderDAL));
            _accountDAL = accountDAL ?? throw new ArgumentNullException(nameof(accountDAL));
        }

        

        [HttpGet]
        public async Task<IActionResult> Checkout(int restaurantId)
        {
            if (HttpContext.Session.GetString("IsLoggedIn") != "true" || HttpContext.Session.GetString("UserType") != "Client")
            {
                TempData["ErrorMessage"] = "Vous devez être connecté en tant que client pour passer une commande.";
                return RedirectToAction("Login", "Account");
            }

            var cart = SessionHelper.GetCart(HttpContext.Session);
            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Votre panier est vide.";
                return RedirectToAction("ViewMenu", "Home", new { restaurantId });
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Login", "Account");
            }

            var client = await Client.GetClientAsync(userId.Value, _accountDAL);
            var restaurant = (await Restaurant.GetAllRestaurantsWithServicesAsync(_restaurantDAL)).FirstOrDefault(r => r.Id == restaurantId);

            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant introuvable.";
                return RedirectToAction("ViewMenu", "Home", new { restaurantId });
            }

            var now = DateTime.Now;
            var availableServices = new List<Service>();

            if (restaurant.LunchService != null)
            {
                var lunchStart = restaurant.LunchService.StartTime;
                var lunchDateTime = new DateTime(now.Year, now.Month, now.Day, lunchStart.Hour, lunchStart.Minute, 0);
                if (now <= lunchDateTime.AddHours(-2))
                {
                    availableServices.Add(restaurant.LunchService);
                }
            }

            if (restaurant.DinnerService != null)
            {
                var dinnerStart = restaurant.DinnerService.StartTime;
                var dinnerDateTime = new DateTime(now.Year, now.Month, now.Day, dinnerStart.Hour, dinnerStart.Minute, 0);
                if (now <= dinnerDateTime.AddHours(-2))
                {
                    availableServices.Add(restaurant.DinnerService);
                }
            }

            if (!availableServices.Any())
            {
                TempData["ErrorMessage"] = "Aucun service disponible pour commande aujourd'hui (doit être au plus tard 2 heures avant le début du service).";
                return RedirectToAction("ViewMenu", "Home", new { restaurantId });
            }

            var cartItems = new Dictionary<Meal, int>();
            foreach (var item in cart.Items)
            {
                var meal = await Meal.GetMealByIdAsync(_mealDAL,item.Key);
                if (meal != null && meal.RestaurantId == restaurantId)
                {
                    cartItems.Add(meal, item.Value);
                }
            }

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Aucun repas valide dans le panier pour ce restaurant.";
                return RedirectToAction("ViewMenu", "Home", new { restaurantId });
            }

            ViewBag.Restaurant = restaurant;
            ViewBag.Client = client;
            ViewBag.CartItems = cartItems;
            ViewBag.AvailableServices = availableServices;
            ViewBag.CanDeliver = client.PostalCode == restaurant.PostalCode;

            return View(cartItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(int restaurantId, int serviceId, bool delivery)
        {
            if (HttpContext.Session.GetString("IsLoggedIn") != "true" || HttpContext.Session.GetString("UserType") != "Client")
            {
                TempData["ErrorMessage"] = "Vous devez être connecté en tant que client pour passer une commande.";
                return RedirectToAction("Login", "Account");
            }

            var cart = SessionHelper.GetCart(HttpContext.Session);
            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Votre panier est vide.";
                return RedirectToAction("ViewMenu", "Home", new { restaurantId });
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Login", "Account");
            }

            var client = await Client.GetClientAsync(userId.Value, _accountDAL);
            var restaurant = (await Restaurant.GetAllRestaurantsWithServicesAsync(_restaurantDAL)).FirstOrDefault(r => r.Id == restaurantId);
            var service = restaurant?.LunchService?.Id == serviceId ? restaurant.LunchService : restaurant?.DinnerService?.Id == serviceId ? restaurant.DinnerService : null;

            if (restaurant == null || service == null)
            {
                TempData["ErrorMessage"] = "Restaurant ou service introuvable.";
                return RedirectToAction("ViewMenu", "Home", new { restaurantId });
            }

            var now = DateTime.Now;
            var serviceStart = new DateTime(now.Year, now.Month, now.Day, service.StartTime.Hour, service.StartTime.Minute, 0);
            if (now > serviceStart.AddHours(-2))
            {
                TempData["ErrorMessage"] = "Les commandes doivent être passées au plus tard 2 heures avant le début du service.";
                return RedirectToAction("ViewMenu", "Home", new { restaurantId });
            }

            bool canDeliver = client.PostalCode == restaurant.PostalCode;
            if (delivery && !canDeliver)
            {
                TempData["ErrorMessage"] = "La livraison n'est pas disponible pour votre adresse.";
                return RedirectToAction("Checkout", new { restaurantId });
            }

            var order = new Order(0, OrderStatusEnum.InPreparation, false, now, service, restaurant, client);
            order.SetDelivery(delivery, client, restaurant);

            var mealIds = cart.Items.Keys.ToList();
            foreach (var mealId in mealIds)
            {
                var meal = await Meal.GetMealByIdAsync(_mealDAL,mealId);
                if (meal != null && meal.RestaurantId == restaurantId)
                {
                    order.AddMeal(meal, cart.Items[mealId]);
                }
            }

            var result = await Order.CreateAsync(order,_orderDAL);
            if (result.Success)
            {
                SessionHelper.ClearCart(HttpContext.Session);
                string message = delivery
                    ? "Notre livreur part dans 15 minutes pour sa tournée de livraison."
                    : "Venez chercher votre commande dans 2 heures.";
                TempData["SuccessMessage"] = $"Commande passée avec succès. {message}";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
            }

            return RedirectToAction("ViewMenu", "Home", new { restaurantId });
        }
    }
}