using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Eatify.Models;
using Eatify.DAL.Interfaces;

namespace Eatify.DAL
{
    public class OrderDAL : IOrderDAL
    {
        private readonly string _connectionString;
        private readonly IMealDAL _mealDAL;
        private readonly IAccountDAL _accountDAL;
        private readonly IRestaurantDAL _restaurantDAL;

        public OrderDAL(string connectionString, IMealDAL mealDAL, IAccountDAL accountDAL, IRestaurantDAL restaurantDAL)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _mealDAL = mealDAL ?? throw new ArgumentNullException(nameof(mealDAL));
            _accountDAL = accountDAL ?? throw new ArgumentNullException(nameof(accountDAL));
            _restaurantDAL = restaurantDAL ?? throw new ArgumentNullException(nameof(restaurantDAL));
        }

        public async Task<OperationResult> CreateOrderAsync(Order order)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            string insertOrderQuery = @"
                                INSERT INTO [Order] (Status, Delivery, Date, ServiceId, RestaurantId, ClientId, Price)
                                OUTPUT INSERTED.Id
                                VALUES (@Status, @Delivery, @Date, @ServiceId, @RestaurantId, @ClientId, @Price)";

                            int orderId = await ExecuteScalarAsync<int>(
                                insertOrderQuery,
                                new
                                {
                                    Status = (int)order.Status,
                                    order.Delivery,
                                    order.Date,
                                    ServiceId = order.Service.Id,
                                    RestaurantId = order.Restaurant.Id,
                                    ClientId = order.Client.Id,
                                    order.Price
                                },
                                transaction);

                            string insertOrderMealQuery = @"
                                INSERT INTO Order_Meal (OrderId, MealId, Quantity)
                                VALUES (@OrderId, @MealId, @Quantity)";

                            foreach (var item in order.Meals)
                            {
                                await ExecuteAsync(
                                    insertOrderMealQuery,
                                    new
                                    {
                                        OrderId = orderId,
                                        MealId = item.Key.Id,
                                        Quantity = item.Value
                                    },
                                    transaction);
                            }

                            transaction.Commit();
                            return new OperationResult { Success = true };
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            return new OperationResult { Success = false, ErrorMessage = $"Erreur lors de la création de la commande : {ex.Message}" };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, ErrorMessage = $"Erreur de connexion à la base de données : {ex.Message}" };
            }
        }

        private async Task<T> ExecuteScalarAsync<T>(string query, object parameters, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(query, transaction.Connection, transaction))
            {
                command.Parameters.AddRange(GetParameters(parameters));
                var result = await command.ExecuteScalarAsync();
                return (T)Convert.ChangeType(result, typeof(T));
            }
        }

        private async Task ExecuteAsync(string query, object parameters, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(query, transaction.Connection, transaction))
            {
                command.Parameters.AddRange(GetParameters(parameters));
                await command.ExecuteNonQueryAsync();
            }
        }

        private SqlParameter[] GetParameters(object parameters)
        {
            if (parameters == null) return Array.Empty<SqlParameter>();
            var properties = parameters.GetType().GetProperties();
            var sqlParameters = new SqlParameter[properties.Length];
            for (int i = 0; i < properties.Length; i++)
            {
                var property = properties[i];
                var value = property.GetValue(parameters);
                sqlParameters[i] = new SqlParameter($"@{property.Name}", value ?? DBNull.Value);
            }
            return sqlParameters;
        }

        public async Task<List<Order>> GetOrdersByRestaurantIdAsync(int restaurantId)
        {
            var orders = new List<Order>();
            var restaurant = await _restaurantDAL.GetRestaurantByIdAsync(restaurantId);
            if (restaurant == null)
            {
                return orders;
            }

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT Id, Status, Delivery, Date, ServiceId, ClientId, Price
                      FROM [dbo].[Order]
                      WHERE RestaurantId = @RestaurantId
                      ORDER BY Date ASC",
                    connection);
                command.Parameters.AddWithValue("@RestaurantId", restaurantId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int id = reader.GetInt32(reader.GetOrdinal("Id"));
                        byte statusByte = reader.GetByte(reader.GetOrdinal("Status"));
                        OrderStatusEnum status = (OrderStatusEnum)statusByte;
                        bool delivery = reader.GetBoolean(reader.GetOrdinal("Delivery"));
                        DateTime date = reader.GetDateTime(reader.GetOrdinal("Date"));
                        int serviceId = reader.GetInt32(reader.GetOrdinal("ServiceId"));
                        int clientId = reader.GetInt32(reader.GetOrdinal("ClientId"));
                        decimal price = reader.GetDecimal(reader.GetOrdinal("Price"));

                        var service = await _restaurantDAL.GetServiceByIdAsync(serviceId);
                        var client = await _accountDAL.GetClientAsync(clientId);

                        var order = new Order(id, status, delivery, date, service, restaurant, client);

                        var meals = await GetMealsForOrderAsync(id);
                        foreach (var kv in meals)
                        {
                            order.AddMeal(kv.Key, kv.Value);
                        }

                        orders.Add(order);
                    }
                }
            }

            return orders;
        }

        private async Task<Dictionary<Meal, int>> GetMealsForOrderAsync(int orderId)
        {
            var meals = new Dictionary<Meal, int>();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT MealId, Quantity
                      FROM [dbo].[Order_Meal]
                      WHERE OrderId = @OrderId",
                    connection);
                command.Parameters.AddWithValue("@OrderId", orderId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int mealId = reader.GetInt32(reader.GetOrdinal("MealId"));
                        int quantity = reader.GetInt32(reader.GetOrdinal("Quantity"));

                        var meal = await _mealDAL.GetMealByIdAsync(mealId);
                        if (meal != null)
                        {
                            meals[meal] = quantity;
                        }
                    }
                }
            }

            return meals;
        }

        public async Task<OperationResult> UpdateOrderStatusAsync(int orderId, OrderStatusEnum status)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var command = new SqlCommand(
                        @"UPDATE [dbo].[Order]
                          SET Status = @Status
                          WHERE Id = @OrderId",
                        connection);
                    command.Parameters.AddWithValue("@OrderId", orderId);
                    command.Parameters.AddWithValue("@Status", (int)status);

                    await command.ExecuteNonQueryAsync();
                    return new OperationResult { Success = true };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, ErrorMessage = $"Erreur lors de la mise à jour du statut de la commande : {ex.Message}" };
            }
        }
    }
}