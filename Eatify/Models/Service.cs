using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Eatify.DAL.Interfaces;
using System.Threading.Tasks;

namespace Eatify.Models
{
    public class Service
    {
        private int id;
        private TimeOnly startTime;
        private TimeOnly endTime;
        private List<Order> orders = new List<Order>();
        private Restaurant restaurant;

        public int Id
        {
            get => id;
            set => id = value;
        }

        [Required(ErrorMessage = "L'heure de début est requise.")]
        [DataType(DataType.Time)]
        public TimeOnly StartTime
        {
            get => startTime;
            set => startTime = value;
        }

        [Required(ErrorMessage = "L'heure de fin est requise.")]
        [DataType(DataType.Time)]
        public TimeOnly EndTime
        {
            get => endTime;
            set => endTime = value;
        }

        [Required(ErrorMessage = "Le restaurant est requis.")]
        public Restaurant Restaurant
        {
            get => restaurant;
            set => restaurant = value ?? throw new ArgumentNullException(nameof(Restaurant), "Un restaurant doit être fourni.");
        }

        public List<Order> Orders
        {
            get => orders;
            set => orders = value ?? new List<Order>();
        }

        public string FormattedStartTime => StartTime.ToString("HH:mm");
        public string FormattedEndTime => EndTime.ToString("HH:mm");

        public Service(Restaurant restaurant, TimeOnly startTime, TimeOnly endTime)
        {
            Restaurant = restaurant ?? throw new ArgumentNullException(nameof(restaurant), "Le restaurant ne peut pas être nul.");
            StartTime = startTime;
            EndTime = endTime;
            Validate();
        }

        public Service()
        {
            Restaurant = new Restaurant();
            StartTime = new TimeOnly(12, 0);
            EndTime = new TimeOnly(14, 0);
            Orders = new List<Order>();
            Validate();
        }

        public void Validate()
        {
            if (startTime >= endTime)
                throw new ArgumentException("L'heure de début doit précéder l'heure de fin.");

            bool isLunch = startTime >= new TimeOnly(11, 0) && endTime <= new TimeOnly(15, 0);
            bool isDinner = startTime >= new TimeOnly(18, 0) && endTime <= new TimeOnly(22, 0);

            if (!isLunch && !isDinner)
                throw new ArgumentException("Les services doivent être pour le déjeuner (11:00-15:00) ou le dîner (18:00-22:00).");
        }

        public override string ToString()
        {
            return $"de {FormattedStartTime} à {FormattedEndTime}";
        }

        public static async Task<Service> GetServiceAsync(int serviceId, IServiceDAL serviceDAL)
        {
            if (serviceId <= 0)
                throw new ArgumentException("L'ID du service doit être supérieur à 0.", nameof(serviceId));
            if (serviceDAL == null)
                throw new ArgumentNullException(nameof(serviceDAL), "L'accès à la base de données est requis.");

            var service = await serviceDAL.GetServiceAsync(serviceId);
            if (service == null)
                throw new InvalidOperationException($"Aucun service trouvé pour l'ID {serviceId}.");
            return service;
        }

        public static async Task<List<Service>> GetServicesByRestaurantIdAsync(int restaurantId, IServiceDAL serviceDAL)
        {
            if (restaurantId <= 0)
                throw new ArgumentException("L'ID du restaurant doit être supérieur à 0.", nameof(restaurantId));
            if (serviceDAL == null)
                throw new ArgumentNullException(nameof(serviceDAL), "L'accès à la base de données est requis.");

            return await serviceDAL.GetServicesByRestaurantIdAsync(restaurantId);
        }
    }
}