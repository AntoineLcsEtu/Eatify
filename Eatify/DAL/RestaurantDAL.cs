using Eatify.DAL.Interfaces;
using Eatify.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Threading.Tasks;

namespace Eatify.DAL
{
    public class RestaurantDAL : IRestaurantDAL
    {
        private readonly string _connectionString;

        public RestaurantDAL(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public async Task<Restaurant> CreateRestaurantAsync(Restaurant restaurant)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var command = new SqlCommand(
                            @"INSERT INTO [dbo].[Restaurant] (Name, PhoneNumber, StreetName, StreetNumber, PostalCode, City, Country, OwnerId)
                              OUTPUT INSERTED.Id
                              VALUES (@Name, @PhoneNumber, @StreetName, @StreetNumber, @PostalCode, @City, @Country, @OwnerId)",
                            connection, transaction);
                        command.Parameters.AddWithValue("@Name", restaurant.Name ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@PhoneNumber", restaurant.PhoneNumber ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@StreetName", restaurant.StreetName ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@StreetNumber", restaurant.StreetNumber ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@PostalCode", restaurant.PostalCode ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@City", restaurant.City ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@Country", restaurant.Country ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@OwnerId", restaurant.OwnerId);

                        int id = (int)await command.ExecuteScalarAsync();
                        restaurant.Id = id;

                        var insertServiceCommand = new SqlCommand(
                            @"INSERT INTO [dbo].[Service] (StartTime, EndTime, RestaurantId)
                              VALUES (@StartTime, @EndTime, @RestaurantId)",
                            connection, transaction);

                        insertServiceCommand.Parameters.Clear();
                        insertServiceCommand.Parameters.AddWithValue("@StartTime", new TimeSpan(12, 0, 0));
                        insertServiceCommand.Parameters.AddWithValue("@EndTime", new TimeSpan(14, 0, 0));
                        insertServiceCommand.Parameters.AddWithValue("@RestaurantId", id);
                        await insertServiceCommand.ExecuteNonQueryAsync();

                        insertServiceCommand.Parameters.Clear();
                        insertServiceCommand.Parameters.AddWithValue("@StartTime", new TimeSpan(18, 0, 0));
                        insertServiceCommand.Parameters.AddWithValue("@EndTime", new TimeSpan(22, 0, 0));
                        insertServiceCommand.Parameters.AddWithValue("@RestaurantId", id);
                        await insertServiceCommand.ExecuteNonQueryAsync();

                        transaction.Commit();
                        return restaurant;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new Exception("Erreur lors de la création du restaurant ou des services associés : " + ex.Message, ex);
                    }
                }
            }
        }

        public async Task<IEnumerable<Restaurant>> GetAllRestaurantsWithServicesAsync()
        {
            var restaurants = new List<Restaurant>();
            var restaurantDict = new Dictionary<int, Restaurant>();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT r.Id, r.Name, r.PhoneNumber, r.StreetName, r.StreetNumber, r.PostalCode, r.City, r.Country, r.OwnerId,
                             s.Id AS ServiceId, s.StartTime, s.EndTime
                      FROM [dbo].[Restaurant] r
                      LEFT JOIN [dbo].[Service] s ON r.Id = s.RestaurantId",
                    connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int restaurantId = reader.GetInt32(reader.GetOrdinal("Id"));
                        if (!restaurantDict.ContainsKey(restaurantId))
                        {
                            var restaurant = new Restaurant
                            {
                                Id = restaurantId,
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                PhoneNumber = reader.GetString(reader.GetOrdinal("PhoneNumber")),
                                StreetName = reader.GetString(reader.GetOrdinal("StreetName")),
                                StreetNumber = reader.GetString(reader.GetOrdinal("StreetNumber")),
                                PostalCode = reader.GetString(reader.GetOrdinal("PostalCode")),
                                City = reader.GetString(reader.GetOrdinal("City")),
                                Country = reader.GetString(reader.GetOrdinal("Country")),
                                OwnerId = reader.GetInt32(reader.GetOrdinal("OwnerId")),
                                LunchService = null,
                                DinnerService = null
                            };
                            restaurantDict[restaurantId] = restaurant;
                            restaurants.Add(restaurant);
                        }

                        if (!reader.IsDBNull(reader.GetOrdinal("ServiceId")))
                        {
                            var service = new Service
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("ServiceId")),
                                StartTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("StartTime"))),
                                EndTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("EndTime"))),
                                Restaurant = restaurantDict[restaurantId]
                            };
                            service.Validate();

                            if (service.StartTime >= new TimeOnly(11, 0) && service.EndTime <= new TimeOnly(15, 0))
                            {
                                restaurantDict[restaurantId].LunchService = service;
                            }
                            else if (service.StartTime >= new TimeOnly(18, 0) && service.EndTime <= new TimeOnly(22, 0))
                            {
                                restaurantDict[restaurantId].DinnerService = service;
                            }
                        }
                    }
                }
            }
            return restaurants;
        }


        public async Task<Restaurant> GetRestaurantByOwnerIdAsync(int ownerId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT Id, Name, PhoneNumber, StreetName, StreetNumber, PostalCode, City, Country, OwnerId
                      FROM [dbo].[Restaurant]
                      WHERE OwnerId = @OwnerId",
                    connection);
                command.Parameters.AddWithValue("@OwnerId", ownerId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        return new Restaurant
                        {
                            Id = reader.GetInt32("Id"),
                            Name = reader.GetString("Name"),
                            PhoneNumber = reader.GetString("PhoneNumber"),
                            StreetName = reader.GetString("StreetName"),
                            StreetNumber = reader.GetString("StreetNumber"),
                            PostalCode = reader.GetString("PostalCode"),
                            City = reader.GetString("City"),
                            Country = reader.GetString("Country"),
                            OwnerId = reader.GetInt32("OwnerId")
                        };
                    }
                    return null;
                }
            }
        }

        public async Task<IEnumerable<Service>> GetServicesByRestaurantIdAsync(int restaurantId)
        {
            var services = new List<Service>();
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT Id, RestaurantId, StartTime, EndTime
              FROM [dbo].[Service]
              WHERE RestaurantId = @RestaurantId",
                    connection);
                command.Parameters.AddWithValue("@RestaurantId", restaurantId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var restaurant = new Restaurant { Id = reader.GetInt32(1) };
                        var service = new Service(restaurant,
                            TimeOnly.FromTimeSpan(reader.GetTimeSpan(2)), 
                            TimeOnly.FromTimeSpan(reader.GetTimeSpan(3))); 
                        service.Id = reader.GetInt32(0); 
                        services.Add(service);
                    }
                }
            }
            return services;
        }

        public async Task UpdateRestaurantServicesAsync(int restaurantId, Service newLunchService, Service newDinnerService)
        {
            newLunchService.Validate();
            newDinnerService.Validate();

            newLunchService.Restaurant = new Restaurant { Id = restaurantId };
            newDinnerService.Restaurant = new Restaurant { Id = restaurantId };

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var selectCommand = new SqlCommand(
                            @"SELECT Id, StartTime, EndTime FROM [dbo].[Service] WHERE RestaurantId = @RestaurantId",
                            connection, transaction);
                        selectCommand.Parameters.Add("@RestaurantId", SqlDbType.Int).Value = restaurantId;

                        var existingServices = new Dictionary<int, Service>();

                        using (var reader = await selectCommand.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                int id = reader.GetInt32(0);
                                TimeSpan startTime = reader.GetTimeSpan(1);
                                TimeSpan endTime = reader.GetTimeSpan(2);
                                existingServices.Add(id, new Service
                                {
                                    Id = id,
                                    StartTime = TimeOnly.FromTimeSpan(startTime),
                                    EndTime = TimeOnly.FromTimeSpan(endTime),
                                    Restaurant = new Restaurant { Id = restaurantId }
                                });
                            }
                        }

                        Service? lunchService = null;
                        Service? dinnerService = null;

                        foreach (var service in existingServices.Values)
                        {
                            if (service.StartTime >= new TimeOnly(11, 0) && service.EndTime <= new TimeOnly(15, 0))
                                lunchService = service;
                            else if (service.StartTime >= new TimeOnly(18, 0) && service.EndTime <= new TimeOnly(22, 0))
                                dinnerService = service;
                        }

                        if (lunchService != null)
                        {
                            var updateLunchCmd = new SqlCommand(
                                @"UPDATE [dbo].[Service]
                          SET StartTime = @StartTime, EndTime = @EndTime
                          WHERE Id = @Id",
                                connection, transaction);
                            updateLunchCmd.Parameters.Add("@StartTime", SqlDbType.Time).Value = newLunchService.StartTime.ToTimeSpan();
                            updateLunchCmd.Parameters.Add("@EndTime", SqlDbType.Time).Value = newLunchService.EndTime.ToTimeSpan();
                            updateLunchCmd.Parameters.Add("@Id", SqlDbType.Int).Value = lunchService.Id;
                            await updateLunchCmd.ExecuteNonQueryAsync();
                        }
                        else
                        {
                            var insertLunchCmd = new SqlCommand(
                                @"INSERT INTO [dbo].[Service] (StartTime, EndTime, RestaurantId) VALUES (@StartTime, @EndTime, @RestaurantId)",
                                connection, transaction);
                            insertLunchCmd.Parameters.Add("@StartTime", SqlDbType.Time).Value = newLunchService.StartTime.ToTimeSpan();
                            insertLunchCmd.Parameters.Add("@EndTime", SqlDbType.Time).Value = newLunchService.EndTime.ToTimeSpan();
                            insertLunchCmd.Parameters.Add("@RestaurantId", SqlDbType.Int).Value = restaurantId;
                            await insertLunchCmd.ExecuteNonQueryAsync();
                        }

                        if (dinnerService != null)
                        {
                            var updateDinnerCmd = new SqlCommand(
                                @"UPDATE [dbo].[Service]
                          SET StartTime = @StartTime, EndTime = @EndTime
                          WHERE Id = @Id",
                                connection, transaction);
                            updateDinnerCmd.Parameters.Add("@StartTime", SqlDbType.Time).Value = newDinnerService.StartTime.ToTimeSpan();
                            updateDinnerCmd.Parameters.Add("@EndTime", SqlDbType.Time).Value = newDinnerService.EndTime.ToTimeSpan();
                            updateDinnerCmd.Parameters.Add("@Id", SqlDbType.Int).Value = dinnerService.Id;
                            await updateDinnerCmd.ExecuteNonQueryAsync();
                        }
                        else
                        {
                            var insertDinnerCmd = new SqlCommand(
                                @"INSERT INTO [dbo].[Service] (StartTime, EndTime, RestaurantId) VALUES (@StartTime, @EndTime, @RestaurantId)",
                                connection, transaction);
                            insertDinnerCmd.Parameters.Add("@StartTime", SqlDbType.Time).Value = newDinnerService.StartTime.ToTimeSpan();
                            insertDinnerCmd.Parameters.Add("@EndTime", SqlDbType.Time).Value = newDinnerService.EndTime.ToTimeSpan();
                            insertDinnerCmd.Parameters.Add("@RestaurantId", SqlDbType.Int).Value = restaurantId;
                            await insertDinnerCmd.ExecuteNonQueryAsync();
                        }

                        await transaction.CommitAsync();
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        throw new Exception("Erreur lors de la mise à jour des services du restaurant : " + ex.Message, ex);
                    }
                }
            }
        }



        public async Task<Restaurant> GetRestaurantByIdAsync(int restaurantId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT Id, Name, PhoneNumber, StreetName, StreetNumber, PostalCode, City, Country, OwnerId
                    FROM [dbo].[Restaurant]
                    WHERE Id = @RestaurantId",
                    connection);
                command.Parameters.AddWithValue("@RestaurantId", restaurantId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        return new Restaurant
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            Name = reader.GetString(reader.GetOrdinal("Name")),
                            PhoneNumber = reader.GetString(reader.GetOrdinal("PhoneNumber")),
                            StreetName = reader.GetString(reader.GetOrdinal("StreetName")),
                            StreetNumber = reader.GetString(reader.GetOrdinal("StreetNumber")),
                            PostalCode = reader.GetString(reader.GetOrdinal("PostalCode")),
                            City = reader.GetString(reader.GetOrdinal("City")),
                            Country = reader.GetString(reader.GetOrdinal("Country")),
                            OwnerId = reader.GetInt32(reader.GetOrdinal("OwnerId"))
                        };
                    }
                    return null;
                }
            }
        }



        public async Task<Service> GetServiceByIdAsync(int serviceId)
        {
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
                        return new Service
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            StartTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("StartTime"))),
                            EndTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan(reader.GetOrdinal("EndTime"))),
                            Restaurant = new Restaurant { Id = reader.GetInt32(reader.GetOrdinal("RestaurantId")) }
                        };
                    }
                    return null;
                }
            }
        }

    }
}