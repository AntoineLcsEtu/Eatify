using Eatify.DAL.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Eatify.Models
{
    public class Restaurant
    {
        private int id;
        private string name;
        private string streetName;
        private string streetNumber;
        private string city;
        private string country;
        private string postalCode;
        private string phoneNumber;
        private List<Meal> meals;

        public int Id
        {
            get => id;
            set => id = value;
        }

        [Required(ErrorMessage = "L'identifiant du propriétaire est requis.")]
        public int OwnerId { get; set; }

        [Required(ErrorMessage = "Le nom du restaurant est requis.")]
        [Display(Name = "Nom du restaurant")]
        public string Name
        {
            get => name;
            set => name = value;
        }

        [Required(ErrorMessage = "Le nom de la rue est requis.")]
        [Display(Name = "Nom de la rue")]
        [RegularExpression(@"^[a-zA-ZÀ-ÖØ-öø-ÿ\s']+$", ErrorMessage = "Le nom de la rue ne peut contenir que des lettres, des espaces et des apostrophes.")]
        public string StreetName
        {
            get => streetName;
            set => streetName = value;
        }

        [Required(ErrorMessage = "Le numéro de la rue est requis.")]
        [Display(Name = "Numéro de la rue")]
        [RegularExpression(@"^\d+$", ErrorMessage = "Le numéro de la rue ne peut contenir que des chiffres.")]
        public string StreetNumber
        {
            get => streetNumber;
            set => streetNumber = value;
        }


        [Required(ErrorMessage = "La ville est requise.")]
        [Display(Name = "Ville")]
        [RegularExpression(@"^[a-zA-ZÀ-ÖØ-öø-ÿ\s']+$", ErrorMessage = "La ville ne peut contenir que des lettres, des espaces et des apostrophes.")]
        public string City
        {
            get => city;
            set => city = value;
        }

        [Required(ErrorMessage = "Le pays est requis.")]
        [Display(Name = "Pays")]
        [RegularExpression(@"^[a-zA-ZÀ-ÖØ-öø-ÿ\s']+$", ErrorMessage = "Le pays ne peut contenir que des lettres, des espaces et des apostrophes.")]
        public string Country
        {
            get => country;
            set => country = value;
        }

        [Required(ErrorMessage = "Le code postal est requis.")]
        [Display(Name = "Code postal")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Le code postal doit être un nombre à 4 chiffres.")]
        public string PostalCode
        {
            get => postalCode;
            set => postalCode = value;
        }

        [Required(ErrorMessage = "Le numéro de téléphone est requis.")]
        [DataType(DataType.PhoneNumber)]
        [Display(Name = "Numéro de téléphone")]
        public string PhoneNumber
        {
            get => phoneNumber;
            set => phoneNumber = value;
        }

        public Service? LunchService { get; set; }

        public Service? DinnerService { get; set; }

        public List<Meal> Meals
        {
            get => meals;
            set => meals = value ?? new List<Meal>();
        }

        public string Address() => $"{StreetNumber} {StreetName}, {PostalCode} {City}, {Country}";

        public Restaurant(int id, string name, string phoneNumber, string streetName, string streetNumber, string postalCode, string city, string country, int ownerId)
        {
            Id = id;
            Name = name;
            PhoneNumber = phoneNumber;
            StreetName = streetName;
            StreetNumber = streetNumber;
            PostalCode = postalCode;
            City = city;
            Country = country;
            OwnerId = ownerId;
            Meals = new List<Meal>();
        }

        public Restaurant()
        {
            Name = "";
            PhoneNumber = "";
            StreetName = "";
            StreetNumber = "";
            PostalCode = "";
            City = "";
            Country = "";
            Meals = new List<Meal>();
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }

        public override string ToString()
        {
            return $"{Id} - {Name} - {PhoneNumber} - {Address()}";
        }

        public override bool Equals(object obj)
        {
            return obj?.ToString() == ToString();
        }

        public async Task LoadServicesAsync(IRestaurantDAL restaurantDAL)
        {
            var services = await restaurantDAL.GetServicesByRestaurantIdAsync(Id);

            LunchService = null;
            DinnerService = null;

            foreach (var service in services)
            {
                if (service.StartTime >= new TimeOnly(11, 0) && service.EndTime <= new TimeOnly(15, 0))
                {
                    LunchService = service;
                }
                else if (service.StartTime >= new TimeOnly(18, 0) && service.EndTime <= new TimeOnly(22, 0))
                {
                    DinnerService = service;
                }
            }
        }

        public static async Task<IEnumerable<Restaurant>> GetAllRestaurantsWithServicesAsync(IRestaurantDAL restaurantDAL)
        {
            return await restaurantDAL.GetAllRestaurantsWithServicesAsync();
        }
        
        public async Task<(bool Success, string? ErrorMessage)> UpdateServicesAsync(IRestaurantDAL restaurantDAL,
            TimeOnly lunchStart, TimeOnly lunchEnd, TimeOnly dinnerStart, TimeOnly dinnerEnd)
        {
            try
            {
                var lunchService = new Service(this, lunchStart, lunchEnd);
                var dinnerService = new Service(this, dinnerStart, dinnerEnd);

                await restaurantDAL.UpdateRestaurantServicesAsync(Id, lunchService, dinnerService);
                await LoadServicesAsync(restaurantDAL);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors de la mise à jour des services : {ex.Message}");
            }
        }

        public static async Task<Restaurant?> GetRestaurantByOwnerIdAsync(int ownerId, IRestaurantDAL restaurantDAL)
        {
            if (ownerId <= 0)
                throw new ArgumentException("L'identifiant du propriétaire est invalide.", nameof(ownerId));

            return await restaurantDAL.GetRestaurantByOwnerIdAsync(ownerId);
        }

        public async Task<List<Order>> GetOrdersAsync(IOrderDAL orderDAL)
        {
            if (Id <= 0)
                throw new InvalidOperationException("Restaurant invalide pour récupérer les commandes.");

            return await orderDAL.GetOrdersByRestaurantIdAsync(Id);
        }


    }
}