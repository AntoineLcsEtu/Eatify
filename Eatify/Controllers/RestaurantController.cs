using Eatify.DAL.Interfaces;
using Eatify.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net.NetworkInformation;
using System.Reflection.Metadata;

namespace Eatify.Controllers
{
    public class RestaurantController : Controller
    {
        private readonly IRestaurantDAL _restaurantDAL;
        private readonly IMealDAL _mealDAL;
        private readonly IOrderDAL _orderDAL;

        public RestaurantController(IRestaurantDAL restaurantDAL, IMealDAL mealDAL, IOrderDAL orderDAL)
        {
            _restaurantDAL = restaurantDAL ?? throw new ArgumentNullException(nameof(restaurantDAL));
            _mealDAL = mealDAL;
            _orderDAL = orderDAL;
        }

        public async Task<IActionResult> Dashboard()
        {
            var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn");
            var userType = HttpContext.Session.GetString("UserType");
            var userId = HttpContext.Session.GetInt32("UserId");

            ViewData["UserId"] = userId?.ToString();
            ViewData["UserType"] = userType;
            ViewData["IsLoggedIn"] = isLoggedIn == "true";

            if (isLoggedIn != "true" || userType != "RestaurantOwner")
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var owner = new RestaurantOwner { Id = userId.Value };
            var restaurant = await owner.GetRestaurantAsync(_restaurantDAL);

            if (restaurant == null)
            {
                ViewBag.NoRestaurant = true;
                return View();
            }

            ViewBag.Restaurant = restaurant;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ViewMenu()
        {
            var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn");
            var userType = HttpContext.Session.GetString("UserType");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (isLoggedIn != "true" || userType != "RestaurantOwner")
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var owner = new RestaurantOwner { Id = userId.Value };

            var (restaurant, dishes, menus) = await owner.GetRestaurantWithMenuAsync(_restaurantDAL, _mealDAL);

            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Aucun restaurant associé.";
                return RedirectToAction("Dashboard");
            }

            ViewBag.Dishes = dishes;
            ViewBag.Menus = menus;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> CreateRestaurant()
        {
            var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn");
            var userType = HttpContext.Session.GetString("UserType");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (isLoggedIn != "true" || userType != "RestaurantOwner")
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var owner = new RestaurantOwner { Id = userId.Value };
            var existingRestaurant = await owner.GetExistingRestaurantAsync(_restaurantDAL);

            if (existingRestaurant != null)
            {
                TempData["ErrorMessage"] = "Vous avez déjà un restaurant associé.";
                return RedirectToAction("Dashboard");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRestaurant(Restaurant restaurant)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userType = HttpContext.Session.GetString("UserType");

            if (userId == null || userType != "RestaurantOwner")
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(restaurant);
            }

            var owner = new RestaurantOwner { Id = userId.Value };
            var (success, errorMessage) = await owner.CreateRestaurantAsync(restaurant, _restaurantDAL);

            if (success)
            {
                TempData["SuccessMessage"] = "Restaurant créé avec succès.";
                return RedirectToAction("Dashboard");
            }
            else
            {
                ModelState.AddModelError("", errorMessage ?? "Erreur lors de la création du restaurant.");
                return View(restaurant);
            }
        }

        [HttpGet]
        public async Task<IActionResult> ViewOrders()
        {
            var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn");
            var userType = HttpContext.Session.GetString("UserType");
            var userId = HttpContext.Session.GetInt32("UserId");

            ViewData["UserId"] = userId?.ToString();
            ViewData["UserType"] = userType;
            ViewData["IsLoggedIn"] = isLoggedIn == "true";

            if (isLoggedIn != "true" || userType != "RestaurantOwner")
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var owner = new RestaurantOwner { Id = userId.Value };
            var restaurant = await owner.GetRestaurantAsync(_restaurantDAL);

            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Aucun restaurant associé.";
                return RedirectToAction("Dashboard");
            }

            var orders = await restaurant.GetOrdersAsync(_orderDAL);

            ViewBag.Orders = orders;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatusEnum status)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                var userType = HttpContext.Session.GetString("UserType");

                if (userId == null || userType != "RestaurantOwner")
                {
                    return Json(new { success = false, message = "Accès non autorisé." });
                }

                var owner = new RestaurantOwner { Id = userId.Value };
                var restaurant = await owner.GetRestaurantAsync(_restaurantDAL);

                if (restaurant == null)
                {
                    return Json(new { success = false, message = "Aucun restaurant associé." });
                }

                var orders = await Order.GetOrdersByRestaurantIdAsync(_orderDAL, restaurant.Id);
                var order = orders.FirstOrDefault(o => o.Id == id);

                if (order == null)
                {
                    return Json(new { success = false, message = "Commande introuvable." });
                }

                if (order.Status == OrderStatusEnum.Delivered)
                {
                    return Json(new { success = false, message = "La commande est déjà livrée et ne peut pas être modifiée." });
                }

                if (!Enum.IsDefined(typeof(OrderStatusEnum), status))
                {
                    return Json(new { success = false, message = "Statut invalide." });
                }

                var result = await Order.UpdateOrderStatusAsync(_orderDAL, id, status);
                if (result.Success)
                {
                    return Json(new { success = true });
                }
                else
                {
                    return Json(new { success = false, message = result.ErrorMessage });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Erreur serveur : {ex.Message}" });
            }
        }
    }
}