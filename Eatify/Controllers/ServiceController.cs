using System;
using System.Threading.Tasks;
using Eatify.DAL.Interfaces;
using Eatify.Models;
using Microsoft.AspNetCore.Mvc;

namespace Eatify.Controllers
{
    public class ServiceController : Controller
    {
        private readonly IRestaurantDAL _restaurantDAL;

        public ServiceController(IRestaurantDAL restaurantDAL)
        {
            _restaurantDAL = restaurantDAL ?? throw new ArgumentNullException(nameof(restaurantDAL));
        }

        [HttpGet]
        public async Task<IActionResult> EditServices()
        {
            var isLoggedIn = HttpContext.Session.GetString("IsLoggedIn") == "true";
            var userType = HttpContext.Session.GetString("UserType");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!isLoggedIn || userType != "RestaurantOwner" || !userId.HasValue)
            {
                TempData["ErrorMessage"] = "Accès non autorisé ou utilisateur non identifié.";
                return RedirectToAction("Index", "Home");
            }

            var owner = new RestaurantOwner { Id = userId.Value };
            var restaurant = await owner.GetRestaurantAsync(_restaurantDAL);

            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Aucun restaurant associé à cet utilisateur.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            try
            {
                await restaurant.LoadServicesAsync(_restaurantDAL);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Erreur lors du chargement des services.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            return View(restaurant);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditServices(int Id, string lunchStartTime, string lunchEndTime, string dinnerStartTime, string dinnerEndTime)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userType = HttpContext.Session.GetString("UserType");

            if (userId == null || userType != "RestaurantOwner")
            {
                TempData["ErrorMessage"] = "Accès non autorisé.";
                return RedirectToAction("Index", "Home");
            }

            if (Id <= 0)
            {
                TempData["ErrorMessage"] = "ID du restaurant invalide.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            var owner = new RestaurantOwner { Id = userId.Value };
            var restaurant = await owner.GetRestaurantAsync(_restaurantDAL);

            if (restaurant == null || restaurant.Id != Id)
            {
                TempData["ErrorMessage"] = "Aucun restaurant associé ou ID invalide.";
                return RedirectToAction("Dashboard", "Restaurant");
            }

            if (!TimeOnly.TryParse(lunchStartTime, out var lunchStart) ||
                !TimeOnly.TryParse(lunchEndTime, out var lunchEnd) ||
                !TimeOnly.TryParse(dinnerStartTime, out var dinnerStart) ||
                !TimeOnly.TryParse(dinnerEndTime, out var dinnerEnd))
            {
                ModelState.AddModelError("", "Format d'heure invalide.");
                await restaurant.LoadServicesAsync(_restaurantDAL);
                return View(restaurant);
            }

            bool isValidLunch = lunchStart >= new TimeOnly(11, 0) && lunchEnd <= new TimeOnly(15, 0) && lunchStart < lunchEnd;
            bool isValidDinner = dinnerStart >= new TimeOnly(18, 0) && dinnerEnd <= new TimeOnly(22, 0) && dinnerStart < dinnerEnd;

            if (!isValidLunch || !isValidDinner)
            {
                ModelState.AddModelError("", "Les services doivent respecter les plages horaires : déjeuner (11:00-15:00), dîner (18:00-22:00).");
                await restaurant.LoadServicesAsync(_restaurantDAL);
                return View(restaurant);
            }

            try
            {
                var result = await restaurant.UpdateServicesAsync(_restaurantDAL, lunchStart, lunchEnd, dinnerStart, dinnerEnd);
                if (result.Success)
                {
                    TempData["SuccessMessage"] = "Services mis à jour avec succès.";
                    return RedirectToAction("Dashboard", "Restaurant");
                }
                else
                {
                    TempData["ErrorMessage"] = result.ErrorMessage;
                    await restaurant.LoadServicesAsync(_restaurantDAL);
                    return View(restaurant);
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erreur lors de la mise à jour des services : {ex.Message}";
                await restaurant.LoadServicesAsync(_restaurantDAL);
                return View(restaurant);
            }
        }
    }
}