using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Eatify.DAL.Interfaces;
using Eatify.Models;

namespace Eatify.DAL
{
    public class AccountDAL : IAccountDAL
    {
        private readonly string _connectionString;

        public AccountDAL(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        private string GenerateSalt()
        {
            byte[] saltBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        private string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] saltedPassword = Encoding.UTF8.GetBytes(password + salt);
                byte[] hashBytes = sha256.ComputeHash(saltedPassword);
                return Convert.ToBase64String(hashBytes);
            }
        }

        async Task<Person> IAccountDAL.GetUserAsync(string email, string password)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string query = @"
                    SELECT p.Id, p.FirstName, p.LastName, p.Email, p.Password, p.Salt,
                           ro.Id AS RestaurantOwnerId, ro.AFSCA, 
                           c.Id AS ClientId, c.StreetName, c.StreetNumber, c.City, c.Country, c.PostalCode, c.PhoneNumber
                    FROM Person p
                    LEFT JOIN RestaurantOwner ro ON p.Id = ro.Id
                    LEFT JOIN Client c ON p.Id = c.Id
                    WHERE p.Email = @Email";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Email", email);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            string storedSalt = reader.IsDBNull("Salt") ? null : reader.GetString("Salt");
                            string storedHash = reader.GetString("Password");

                            if (password != null)
                            {
                                string hashedInput = HashPassword(password, storedSalt);
                                if (hashedInput != storedHash)
                                {
                                    return null;
                                }
                            }

                            int id = reader.GetInt32("Id");
                            string firstName = reader.GetString("FirstName");
                            string lastName = reader.GetString("LastName");
                            string userEmail = reader.GetString("Email");

                            bool isRestaurantOwner = !reader.IsDBNull("RestaurantOwnerId");
                            bool isClient = !reader.IsDBNull("ClientId");

                            if (isRestaurantOwner)
                            {
                                return new RestaurantOwner
                                {
                                    Id = id,
                                    FirstName = firstName,
                                    LastName = lastName,
                                    Email = userEmail,
                                    Password = storedHash,
                                    Salt = storedSalt,
                                    AFSCA = reader.IsDBNull("AFSCA") ? null : reader.GetString("AFSCA")
                                };
                            }
                            else if (isClient)
                            {
                                return new Client
                                {
                                    Id = id,
                                    FirstName = firstName,
                                    LastName = lastName,
                                    Email = userEmail,
                                    Password = storedHash,
                                    Salt = storedSalt,
                                    StreetName = reader.GetString("StreetName"),
                                    StreetNumber = reader.GetString("StreetNumber"),
                                    City = reader.GetString("City"),
                                    Country = reader.GetString("Country"),
                                    PostalCode = reader.GetString("PostalCode"),
                                    PhoneNumber = reader.GetString("PhoneNumber")
                                };
                            }
                        }
                        return null;
                    }
                }
            }
        }

        async Task<Client> IAccountDAL.GetClientAsync(int userId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string query = @"
                    SELECT p.Id, p.FirstName, p.LastName, p.Email, p.Password, p.Salt,
                           c.StreetName, c.StreetNumber, c.City, c.Country, c.PostalCode, c.PhoneNumber
                    FROM Person p
                    JOIN Client c ON p.Id = c.Id
                    WHERE p.Id = @UserId";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new Client
                            {
                                Id = reader.GetInt32("Id"),
                                FirstName = reader.GetString("FirstName"),
                                LastName = reader.GetString("LastName"),
                                Email = reader.GetString("Email"),
                                Password = reader.GetString("Password"),
                                Salt = reader.GetString("Salt"),
                                StreetName = reader.GetString("StreetName"),
                                StreetNumber = reader.GetString("StreetNumber"),
                                City = reader.GetString("City"),
                                Country = reader.GetString("Country"),
                                PostalCode = reader.GetString("PostalCode"),
                                PhoneNumber = reader.GetString("PhoneNumber")
                            };
                        }
                        return null;
                    }
                }
            }
        }

        async Task<OperationResult> IAccountDAL.CreateClientAsync(Client client)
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
                            string checkEmailQuery = @"SELECT COUNT(*) FROM Person WHERE Email = @Email";
                            int emailCount = await ExecuteScalarAsync<int>(checkEmailQuery, new { client.Email }, transaction);
                            if (emailCount > 0)
                                return new OperationResult { Success = false, ErrorMessage = "Cet email est déjà utilisé." };

                            string salt = GenerateSalt();
                            string hashedPassword = HashPassword(client.Password, salt);

                            string insertPersonQuery = @"
                                INSERT INTO Person (FirstName, LastName, Email, Password, Salt)
                                OUTPUT INSERTED.Id
                                VALUES (@FirstName, @LastName, @Email, @Password, @Salt)";

                            int personId = await ExecuteScalarAsync<int>(
                                insertPersonQuery,
                                new
                                {
                                    client.FirstName,
                                    client.LastName,
                                    client.Email,
                                    Password = hashedPassword,
                                    Salt = salt
                                },
                                transaction);

                            string insertClientQuery = @"
                                INSERT INTO Client (Id, StreetName, StreetNumber, City, Country, PostalCode, PhoneNumber)
                                VALUES (@Id, @StreetName, @StreetNumber, @City, @Country, @PostalCode, @PhoneNumber)";

                            await ExecuteAsync(
                                insertClientQuery,
                                new
                                {
                                    Id = personId,
                                    client.StreetName,
                                    client.StreetNumber,
                                    client.City,
                                    client.Country,
                                    client.PostalCode,
                                    client.PhoneNumber
                                },
                                transaction);

                            transaction.Commit();
                            return new OperationResult { Success = true };
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            return new OperationResult { Success = false, ErrorMessage = $"Erreur lors de la création du client : {ex.Message}" };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, ErrorMessage = $"Erreur de connexion à la base de données : {ex.Message}" };
            }
        }

        async Task<OperationResult> IAccountDAL.CreateRestaurantOwnerAsync(RestaurantOwner restaurantOwner)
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
                            string checkEmailQuery = @"SELECT COUNT(*) FROM Person WHERE Email = @Email";
                            int emailCount = await ExecuteScalarAsync<int>(checkEmailQuery, new { restaurantOwner.Email }, transaction);
                            if (emailCount > 0)
                                return new OperationResult { Success = false, ErrorMessage = "Cet email est déjà utilisé." };

                            string salt = GenerateSalt();
                            string hashedPassword = HashPassword(restaurantOwner.Password, salt);

                            string insertPersonQuery = @"
                                INSERT INTO Person (FirstName, LastName, Email, Password, Salt)
                                OUTPUT INSERTED.Id
                                VALUES (@FirstName, @LastName, @Email, @Password, @Salt)";

                            int personId = await ExecuteScalarAsync<int>(
                                insertPersonQuery,
                                new
                                {
                                    restaurantOwner.FirstName,
                                    restaurantOwner.LastName,
                                    restaurantOwner.Email,
                                    Password = hashedPassword,
                                    Salt = salt
                                },
                                transaction);

                            string insertRestaurantOwnerQuery = @"
                                INSERT INTO RestaurantOwner (Id, AFSCA)
                                VALUES (@Id, @AFSCA)";

                            await ExecuteAsync(
                                insertRestaurantOwnerQuery,
                                new
                                {
                                    Id = personId,
                                    restaurantOwner.AFSCA
                                },
                                transaction);

                            transaction.Commit();
                            return new OperationResult { Success = true };
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            return new OperationResult { Success = false, ErrorMessage = $"Erreur lors de la création du restaurateur : {ex.Message}" };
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
                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException("Aucun résultat retourné par la requête.");
                return (T)Convert.ChangeType(result, typeof(T));
            }
        }

        private async Task<int> ExecuteAsync(string query, object parameters, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(query, transaction.Connection, transaction))
            {
                command.Parameters.AddRange(GetParameters(parameters));
                return await command.ExecuteNonQueryAsync();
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
    }
}