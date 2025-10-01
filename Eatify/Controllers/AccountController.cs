using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Eatify.Models;
using Eatify.ViewModels;
using Eatify.DAL.Interfaces;

namespace Eatify.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountDAL _accountDAL;

        public AccountController(IAccountDAL accountDAL)
        {
            _accountDAL = accountDAL ?? throw new ArgumentNullException(nameof(accountDAL));
        }

        private void SetUserViewData()
        {
            ViewData["UserId"] = HttpContext.Session.GetInt32("UserId")?.ToString();
            ViewData["UserType"] = HttpContext.Session.GetString("UserType");
            ViewData["IsLoggedIn"] = HttpContext.Session.GetString("IsLoggedIn") == "true";
        }

        public IActionResult Login()
        {
            SetUserViewData();
            if (HttpContext.Session.GetInt32("UserId") != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            SetUserViewData();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            Person user = await Person.GetUserAsync(model.Email, model.Password, _accountDAL);

            if (user != null)
            {
                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("IsLoggedIn", "true");

                if (user is Client)
                {
                    HttpContext.Session.SetString("UserType", "Client");
                }
                else if (user is RestaurantOwner)
                {
                    HttpContext.Session.SetString("UserType", "RestaurantOwner");
                }

                string userType = HttpContext.Session.GetString("UserType");
                if (userType == "RestaurantOwner")
                {
                    return RedirectToAction("Dashboard", "Restaurant");
                }
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Email ou mot de passe invalide.");
            return View(model);
        }

        public IActionResult Register()
        {
            SetUserViewData();
            ViewData["ActiveForm"] = "Client";
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterClient(RegisterViewModel model)
        {
            SetUserViewData();
            ViewData["ActiveForm"] = "Client";

            if (!ModelState.IsValid || !model.IsValid(ModelState, model.Client?.Password))
                return View("Register", model);

            model.Client ??= new Client();

            var result = await Client.RegisterAsync(model.Client, _accountDAL);
            if (result.Success)
            {
                TempData["SuccessMessage"] = "Votre compte a été créé avec succès. Vous pouvez maintenant vous connecter.";
                return RedirectToAction("Login");
            }

            ViewData["ErrorMessage"] = result.ErrorMessage;
            return View("Register", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterRestaurantOwner(RegisterViewModel model)
        {
            SetUserViewData();
            ViewData["ActiveForm"] = "RestaurantOwner";

            if (!ModelState.IsValid || !model.IsValid(ModelState, model.RestaurantOwner?.Password))
                return View("Register", model);

            model.RestaurantOwner ??= new RestaurantOwner();

            var result = await RestaurantOwner.RegisterAsync(model.RestaurantOwner, _accountDAL);
            if (result.Success)
            {
                TempData["SuccessMessage"] = "Votre compte a été créé avec succès. Vous pouvez maintenant vous connecter.";
                return RedirectToAction("Login");
            }

            ViewData["ErrorMessage"] = result.ErrorMessage;
            return View("Register", model);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}