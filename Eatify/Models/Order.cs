using Eatify.DAL.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Eatify.Models
{
    public enum OrderStatusEnum
    {
        [Display(Name = "En préparation")]
        InPreparation = 0,
        [Display(Name = "Prête")]
        Ready = 1,
        [Display(Name = "Livrée")]
        Delivered = 2
    }

    public class Order
    {
        public int Id { get; set; }
        public OrderStatusEnum Status { get; set; }
        public bool Delivery { get; set; }
        public DateTime Date { get; set; }
        public Service Service { get; set; }
        public Restaurant Restaurant { get; set; }
        public Client Client { get; set; }
        public Dictionary<Meal, int> Meals { get; set; }
        public decimal Price { get; private set; }

        public Order(int id, OrderStatusEnum status, bool delivery, DateTime date, Service service, Restaurant restaurant, Client client)
        {
            Id = id;
            Status = status;
            Delivery = delivery;
            Date = date;
            Service = service;
            Restaurant = restaurant;
            Client = client;
            Meals = new Dictionary<Meal, int>();

            UpdatePrice(); 
        }

        public Order(int id, OrderStatusEnum status, bool delivery, DateTime date, Service service, Restaurant restaurant, Client client, decimal price)
        : this(id, status, delivery, date, service, restaurant, client)
        {
            Price = price; 
        }

        public void AddMeal(Meal meal, int quantity)
        {
            if (Meals.ContainsKey(meal))
                Meals[meal] += quantity;
            else
                Meals.Add(meal, quantity);

            UpdatePrice();
        }

        public decimal GetTotalPrice()
        {
            decimal totalPrice = Meals.Sum(m => m.Key.Price * m.Value);
            if (Delivery)
                totalPrice += 5;
            return totalPrice;
        }

        public void SetDelivery(bool delivery, Client client, Restaurant restaurant, decimal deliveryFee = 5.00m)
        {
            if (delivery && client.PostalCode != restaurant.PostalCode)
                throw new ArgumentException("Delivery is only available for clients in the same postal code as the restaurant.");

            if (Delivery && !delivery)
                Price -= deliveryFee;
            else if (!Delivery && delivery)
                Price += deliveryFee;

            Delivery = delivery;
        }
        public static async Task<OperationResult> CreateAsync(Order order, IOrderDAL orderDAL)
        {
            if (order == null)
                return new OperationResult { Success = false, ErrorMessage = "Commande invalide." };

            return await orderDAL.CreateOrderAsync(order);
        }
        public static async Task<OperationResult> UpdateOrderStatusAsync(IOrderDAL orderDAL, int orderId, OrderStatusEnum status)
        {
            return await orderDAL.UpdateOrderStatusAsync(orderId, status);
        }

        public static async Task<List<Order>> GetOrdersByRestaurantIdAsync(IOrderDAL orderDAL, int restaurantId)
        {
            return await orderDAL.GetOrdersByRestaurantIdAsync(restaurantId);
        }

        private void UpdatePrice()
        {
            Price = Meals.Sum(m => m.Key.Price * m.Value);
            if (Delivery)
                Price += 5;
        }
    }
}
