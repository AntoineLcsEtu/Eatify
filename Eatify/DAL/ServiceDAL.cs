using Eatify.DAL.Interfaces;
using Eatify.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Eatify.DAL
{
    public class ServiceDAL : IServiceDAL
    {
        private readonly string _connectionString;
        private readonly IRestaurantDAL _restaurantDAL;

        public ServiceDAL(string connectionString, IRestaurantDAL restaurantDAL)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _restaurantDAL = restaurantDAL ?? throw new ArgumentNullException(nameof(restaurantDAL));
        }

        public async Task<Service> GetServiceAsync(int serviceId)
        {
            if (serviceId <= 0)
                throw new ArgumentException("L'ID du service doit être supérieur à 0.", nameof(serviceId));

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT Id, StartTime, EndTime, RestaurantId
                      FROM [dbo].[Service]
                      WHERE Id = @ServiceId",
                    connection);
                command.Parameters.AddWithValue("@ServiceId", serviceId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        int restaurantId = reader.GetInt32(reader.GetOrdinal("RestaurantId"));
                        var restaurant = await _restaurantDAL.GetRestaurantByIdAsync(restaurantId);
                        if (restaurant == null)
                            throw new InvalidOperationException($"Aucun restaurant trouvé pour l'ID {restaurantId}.");

                        return new Service
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            StartTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("StartTime"))),
                            EndTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("EndTime"))),
                            Restaurant = restaurant
                        };
                    }
                    return null;
                }
            }
        }

        public async Task<List<Service>> GetServicesByRestaurantIdAsync(int restaurantId)
        {
            if (restaurantId <= 0)
                throw new ArgumentException("L'ID du restaurant doit être supérieur à 0.", nameof(restaurantId));

            var services = new List<Service>();
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT Id, StartTime, EndTime, RestaurantId
                      FROM [dbo].[Service]
                      WHERE RestaurantId = @RestaurantId",
                    connection);
                command.Parameters.AddWithValue("@RestaurantId", restaurantId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        services.Add(new Service
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            StartTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("StartTime"))),
                            EndTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("EndTime"))),
                            Restaurant = new Restaurant { Id = restaurantId }
                        });
                    }
                }
            }
            return services;
        }

        public async Task<(bool Success, string? ErrorMessage)> UpdateRestaurantServicesAsync(int restaurantId, Service newLunchService, Service newDinnerService)
        {
            if (restaurantId <= 0)
                return (false, "L'ID du restaurant doit être supérieur à 0.");
            if (newLunchService == null || newDinnerService == null)
                return (false, "Les services midi et soir doivent être fournis.");
            if (newLunchService.Restaurant == null || newDinnerService.Restaurant == null)
                return (false, "Les services doivent être associés à un restaurant valide.");

            bool isValidLunch = newLunchService.StartTime >= new TimeOnly(11, 0) && newLunchService.EndTime <= new TimeOnly(15, 0) && newLunchService.StartTime < newLunchService.EndTime;
            bool isValidDinner = newDinnerService.StartTime >= new TimeOnly(18, 0) && newDinnerService.EndTime <= new TimeOnly(22, 0) && newDinnerService.StartTime < newDinnerService.EndTime;

            if (!isValidLunch || !isValidDinner)
                return (false, "Les services doivent respecter les plages horaires : déjeuner (11:00-15:00), dîner (18:00-22:00).");

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var existingServices = await GetServicesByRestaurantIdAsync(restaurantId);
                        Service existingLunchService = existingServices.Find(s => s.StartTime >= new TimeOnly(11, 0) && s.EndTime <= new TimeOnly(15, 0));
                        Service existingDinnerService = existingServices.Find(s => s.StartTime >= new TimeOnly(18, 0) && s.EndTime <= new TimeOnly(22, 0));

                        if (existingLunchService != null)
                        {
                            var updateCommand = new SqlCommand(
                                @"UPDATE [dbo].[Service]
                                  SET StartTime = @StartTime, EndTime = @EndTime
                                  WHERE Id = @ServiceId",
                                connection, transaction);
                            updateCommand.Parameters.AddWithValue("@ServiceId", existingLunchService.Id);
                            updateCommand.Parameters.AddWithValue("@StartTime", newLunchService.StartTime.ToTimeSpan());
                            updateCommand.Parameters.AddWithValue("@EndTime", newLunchService.EndTime.ToTimeSpan());
                            await updateCommand.ExecuteNonQueryAsync();
                        }
                        else
                        {
                            var insertCommand = new SqlCommand(
                                @"INSERT INTO [dbo].[Service] (StartTime, EndTime, RestaurantId)
                                  VALUES (@StartTime, @EndTime, @RestaurantId)",
                                connection, transaction);
                            insertCommand.Parameters.AddWithValue("@StartTime", newLunchService.StartTime.ToTimeSpan());
                            insertCommand.Parameters.AddWithValue("@EndTime", newLunchService.EndTime.ToTimeSpan());
                            insertCommand.Parameters.AddWithValue("@RestaurantId", restaurantId);
                            await insertCommand.ExecuteNonQueryAsync();
                        }

                        if (existingDinnerService != null)
                        {
                            var updateCommand = new SqlCommand(
                                @"UPDATE [dbo].[Service]
                                  SET StartTime = @StartTime, EndTime = @EndTime
                                  WHERE Id = @ServiceId",
                                connection, transaction);
                            updateCommand.Parameters.AddWithValue("@ServiceId", existingDinnerService.Id);
                            updateCommand.Parameters.AddWithValue("@StartTime", newDinnerService.StartTime.ToTimeSpan());
                            updateCommand.Parameters.AddWithValue("@EndTime", newDinnerService.EndTime.ToTimeSpan());
                            await updateCommand.ExecuteNonQueryAsync();
                        }
                        else
                        {
                            var insertCommand = new SqlCommand(
                                @"INSERT INTO [dbo].[Service] (StartTime, EndTime, RestaurantId)
                                  VALUES (@StartTime, @EndTime, @RestaurantId)",
                                connection, transaction);
                            insertCommand.Parameters.AddWithValue("@StartTime", newDinnerService.StartTime.ToTimeSpan());
                            insertCommand.Parameters.AddWithValue("@EndTime", newDinnerService.EndTime.ToTimeSpan());
                            insertCommand.Parameters.AddWithValue("@RestaurantId", restaurantId);
                            await insertCommand.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();
                        return (true, null);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return (false, $"Erreur lors de la mise à jour des services du restaurant : {ex.Message}");
                    }
                }
            }
        }

        public async Task UpdateServiceAsync(Service service)
        {
            if (service == null)
                throw new ArgumentNullException(nameof(service), "Le service ne peut pas être nul.");
            if (service.Id <= 0)
                throw new ArgumentException("L'ID du service doit être supérieur à 0.", nameof(service.Id));
            if (service.Restaurant == null || service.Restaurant.Id <= 0)
                throw new ArgumentException("Le service doit être associé à un restaurant valide.", nameof(service.Restaurant));

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"UPDATE [dbo].[Service]
                      SET StartTime = @StartTime, EndTime = @EndTime, RestaurantId = @RestaurantId
                      WHERE Id = @ServiceId",
                    connection);
                command.Parameters.AddWithValue("@ServiceId", service.Id);
                command.Parameters.AddWithValue("@StartTime", service.StartTime.ToTimeSpan());
                command.Parameters.AddWithValue("@EndTime", service.EndTime.ToTimeSpan());
                command.Parameters.AddWithValue("@RestaurantId", service.Restaurant.Id);

                await command.ExecuteNonQueryAsync();
            }
        }
    }
}