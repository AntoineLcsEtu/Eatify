using Microsoft.Data.SqlClient;
using System;
using System.Threading.Tasks;
using Eatify.DAL.Interfaces;
using Eatify.Models;

namespace Eatify.DAL
{
    public class MealDAL : IMealDAL
    {
        private readonly string _connectionString;
        private readonly IRestaurantDAL _restaurantDAL;

        public MealDAL(string connectionString, IRestaurantDAL restaurantDAL)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _restaurantDAL = restaurantDAL;
        }

        public async Task CreateDishAsync(int restaurantId, Dish dish)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var insertMealCommand = new SqlCommand(
                            @"INSERT INTO [dbo].[Meal] (RestaurantId, Name, Price)
                              OUTPUT INSERTED.Id
                              VALUES (@RestaurantId, @Name, @Price)",
                            connection, transaction);

                        insertMealCommand.Parameters.AddWithValue("@RestaurantId", restaurantId);
                        insertMealCommand.Parameters.AddWithValue("@Name", dish.Name ??
                            throw new ArgumentNullException(nameof(dish.Name), "Le nom du plat est requis."));
                        insertMealCommand.Parameters.AddWithValue("@Price", dish.Price);

                        int mealId = (int)await insertMealCommand.ExecuteScalarAsync();
                        dish.Id = mealId;

                        if (!Enum.IsDefined(typeof(DishesTypeEnum), dish.Type))
                            throw new ArgumentException("Le type du plat est invalide.", nameof(dish.Type));

                        var insertDishCommand = new SqlCommand(
                            @"INSERT INTO [dbo].[Dish] (Id, Type)
                              VALUES (@Id, @Type)",
                            connection, transaction);

                        insertDishCommand.Parameters.AddWithValue("@Id", mealId);
                        insertDishCommand.Parameters.AddWithValue("@Type", dish.Type.ToString());

                        await insertDishCommand.ExecuteNonQueryAsync();

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<IEnumerable<Dish>> GetDishesByRestaurantIdAsync(int restaurantId)
        {
            var dishes = new List<Dish>();
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT d.Id, m.Name, m.Price, d.Type
                      FROM [dbo].[Dish] d
                      INNER JOIN [dbo].[Meal] m ON d.Id = m.Id
                      WHERE m.RestaurantId = @RestaurantId",
                    connection);

                command.Parameters.AddWithValue("@RestaurantId", restaurantId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        dishes.Add(new Dish
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Price = reader.GetDecimal(2),
                            Type = Enum.Parse<DishesTypeEnum>(reader.GetString(3))
                        });
                    }
                }
            }
            return dishes;
        }

        public async Task CreateMenuAsync(int restaurantId, Menu menu, int[] selectedDishIds)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var insertMealCommand = new SqlCommand(
                            @"INSERT INTO [dbo].[Meal] (RestaurantId, Name, Price)
                      OUTPUT INSERTED.Id
                      VALUES (@RestaurantId, @Name, @Price)",
                            connection, transaction);

                        insertMealCommand.Parameters.AddWithValue("@RestaurantId", restaurantId);
                        insertMealCommand.Parameters.AddWithValue("@Name", menu.Name ?? throw new ArgumentNullException(nameof(menu.Name)));
                        insertMealCommand.Parameters.AddWithValue("@Price", menu.Price);

                        int mealId = (int)await insertMealCommand.ExecuteScalarAsync();
                        menu.Id = mealId;

                        var insertMenuCommand = new SqlCommand(
                            @"INSERT INTO [dbo].[Menu] (Id) VALUES (@Id)",
                            connection, transaction);

                        insertMenuCommand.Parameters.AddWithValue("@Id", mealId);
                        await insertMenuCommand.ExecuteNonQueryAsync();

                        foreach (var dishId in selectedDishIds)
                        {
                            var insertLinkCommand = new SqlCommand(
                                @"INSERT INTO [dbo].[Menu_Dishes] (MenuId, DishId)
                          VALUES (@MenuId, @DishId)",
                                connection, transaction);

                            insertLinkCommand.Parameters.AddWithValue("@MenuId", mealId);
                            insertLinkCommand.Parameters.AddWithValue("@DishId", dishId);

                            await insertLinkCommand.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<IEnumerable<Menu>> GetMenusByRestaurantIdAsync(int restaurantId)
        {
            var menus = new List<Menu>();
            var menuDishes = new Dictionary<int, List<Dish>>();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var menuCommand = new SqlCommand(
                    @"SELECT mn.Id, me.Name, me.Price
                      FROM [dbo].[Menu] mn
                      INNER JOIN [dbo].[Meal] me ON mn.Id = me.Id
                      WHERE me.RestaurantId = @RestaurantId",
                    connection);
                menuCommand.Parameters.AddWithValue("@RestaurantId", restaurantId);

                using (var reader = await menuCommand.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        menus.Add(new Menu
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Price = reader.GetDecimal(2),
                            RestaurantId = restaurantId
                        });
                    }
                }

                if (menus.Count == 0) return menus;

                var dishCommand = new SqlCommand(
                    @"SELECT md.MenuId, d.Id, me.Name, me.Price, d.Type
                      FROM [dbo].[Menu_Dishes] md
                      INNER JOIN [dbo].[Dish] d ON md.DishId = d.Id
                      INNER JOIN [dbo].[Meal] me ON d.Id = me.Id
                      WHERE md.MenuId IN (" + string.Join(",", menus.Select(m => m.Id)) + ")",
                    connection);

                using (var reader = await dishCommand.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int menuId = reader.GetInt32(0);
                        if (!menuDishes.ContainsKey(menuId))
                            menuDishes[menuId] = new List<Dish>();

                        menuDishes[menuId].Add(new Dish
                        {
                            Id = reader.GetInt32(1),
                            Name = reader.GetString(2),
                            Price = reader.GetDecimal(3),
                            Type = Enum.Parse<DishesTypeEnum>(reader.GetString(4))
                        });
                    }
                }
            }

            foreach (var menu in menus)
            {
                if (menuDishes.TryGetValue(menu.Id, out var dishesList))
                {
                    foreach (var d in dishesList)
                    {
                        menu.AddDish(d);
                    }
                }
            }

            return menus;
        }


        public async Task UpdateDishAsync(Dish dish)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var updateMealCommand = new SqlCommand(
                            @"UPDATE [dbo].[Meal]
                      SET Name = @Name, Price = @Price
                      WHERE Id = @Id",
                            connection, transaction);

                        updateMealCommand.Parameters.AddWithValue("@Id", dish.Id);
                        updateMealCommand.Parameters.AddWithValue("@Name", dish.Name);
                        updateMealCommand.Parameters.AddWithValue("@Price", dish.Price);

                        await updateMealCommand.ExecuteNonQueryAsync();

                        var updateDishCommand = new SqlCommand(
                            @"UPDATE [dbo].[Dish]
                      SET Type = @Type
                      WHERE Id = @Id",
                            connection, transaction);

                        updateDishCommand.Parameters.AddWithValue("@Id", dish.Id);
                        updateDishCommand.Parameters.AddWithValue("@Type", dish.Type.ToString());

                        await updateDishCommand.ExecuteNonQueryAsync();

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task UpdateMenuAsync(int restaurantId, Menu menu, int[] selectedDishIds)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var updateMealCommand = new SqlCommand(
                            @"UPDATE [dbo].[Meal]
                      SET Name = @Name, Price = @Price
                      WHERE Id = @Id AND RestaurantId = @RestaurantId",
                            connection, transaction);

                        updateMealCommand.Parameters.AddWithValue("@Id", menu.Id);
                        updateMealCommand.Parameters.AddWithValue("@Name", menu.Name);
                        updateMealCommand.Parameters.AddWithValue("@Price", menu.Price);
                        updateMealCommand.Parameters.AddWithValue("@RestaurantId", restaurantId);

                        await updateMealCommand.ExecuteNonQueryAsync();

                        var deleteLinksCommand = new SqlCommand(
                            @"DELETE FROM [dbo].[Menu_Dishes] WHERE MenuId = @MenuId",
                            connection, transaction);

                        deleteLinksCommand.Parameters.AddWithValue("@MenuId", menu.Id);
                        await deleteLinksCommand.ExecuteNonQueryAsync();

                        foreach (var dishId in selectedDishIds)
                        {
                            var insertLinkCommand = new SqlCommand(
                                @"INSERT INTO [dbo].[Menu_Dishes] (MenuId, DishId) VALUES (@MenuId, @DishId)",
                                connection, transaction);

                            insertLinkCommand.Parameters.AddWithValue("@MenuId", menu.Id);
                            insertLinkCommand.Parameters.AddWithValue("@DishId", dishId);

                            await insertLinkCommand.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task DeleteDishAsync(int restaurantId, int dishId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var deleteOrderMealsCommand = new SqlCommand(
                            @"DELETE FROM [dbo].[Order_Meal] WHERE MealId = @DishId",
                            connection, transaction);
                        deleteOrderMealsCommand.Parameters.AddWithValue("@DishId", dishId);
                        await deleteOrderMealsCommand.ExecuteNonQueryAsync();

                        var deleteMenuDishesCommand = new SqlCommand(
                            @"DELETE FROM [dbo].[Menu_Dishes] WHERE DishId = @DishId",
                            connection, transaction);
                        deleteMenuDishesCommand.Parameters.AddWithValue("@DishId", dishId);
                        await deleteMenuDishesCommand.ExecuteNonQueryAsync();

                        var deleteDishCommand = new SqlCommand(
                            @"DELETE FROM [dbo].[Dish] WHERE Id = @DishId",
                            connection, transaction);
                        deleteDishCommand.Parameters.AddWithValue("@DishId", dishId);
                        await deleteDishCommand.ExecuteNonQueryAsync();

                        var deleteMealCommand = new SqlCommand(
                            @"DELETE FROM [dbo].[Meal] WHERE Id = @DishId",
                            connection, transaction);
                        deleteMealCommand.Parameters.AddWithValue("@DishId", dishId);
                        await deleteMealCommand.ExecuteNonQueryAsync();

                        transaction.Commit();
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task DeleteMenuAsync(int restaurantId, int menuId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var deleteMenuDishes = new SqlCommand(
                            @"DELETE FROM [dbo].[Menu_Dishes] WHERE MenuId = @MenuId",
                            connection, transaction);

                        deleteMenuDishes.Parameters.AddWithValue("@MenuId", menuId);
                        await deleteMenuDishes.ExecuteNonQueryAsync();

                        var deleteMenuCmd = new SqlCommand(
                            @"DELETE FROM [dbo].[Meal]
                      WHERE Id = @MenuId AND RestaurantId = @RestaurantId ",
                            connection, transaction);

                        deleteMenuCmd.Parameters.AddWithValue("@MenuId", menuId);
                        deleteMenuCmd.Parameters.AddWithValue("@RestaurantId", restaurantId);

                        var affectedRows = await deleteMenuCmd.ExecuteNonQueryAsync();

                        if (affectedRows == 0)
                            throw new Exception("Menu introuvable ou accès refusé.");

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<Menu> GetMenuByIdAsync(int menuId)
        {
            Menu menu = null;
            var dishes = new List<Dish>();

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var menuCommand = new SqlCommand(
                    @"SELECT mn.Id, me.Name, me.Price, me.RestaurantId
                      FROM [dbo].[Menu] mn
                      INNER JOIN [dbo].[Meal] me ON mn.Id = me.Id
                      WHERE mn.Id = @MenuId",
                    connection);
                menuCommand.Parameters.AddWithValue("@MenuId", menuId);

                using (var reader = await menuCommand.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        menu = new Menu
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Price = reader.GetDecimal(2),
                            RestaurantId = reader.GetInt32(3)
                        };
                    }
                }

                if (menu == null) return null;

                var dishCommand = new SqlCommand(
                    @"SELECT d.Id, me.Name, me.Price, d.Type
                      FROM [dbo].[Menu_Dishes] md
                      INNER JOIN [dbo].[Dish] d ON md.DishId = d.Id
                      INNER JOIN [dbo].[Meal] me ON d.Id = me.Id
                      WHERE md.MenuId = @MenuId",
                    connection);
                dishCommand.Parameters.AddWithValue("@MenuId", menuId);

                using (var reader = await dishCommand.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        dishes.Add(new Dish
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Price = reader.GetDecimal(2),
                            Type = Enum.Parse<DishesTypeEnum>(reader.GetString(3))
                        });
                    }
                }

                foreach (var dish in dishes)
                {
                    menu.AddDish(dish);
                }
            }

            return menu;
        }

        public async Task<Restaurant> GetRestaurantAsync(int restaurantId)
        {
            return await _restaurantDAL.GetRestaurantByIdAsync(restaurantId);
        }

        public async Task<Meal> GetMealByIdAsync(int mealId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT m.Id, m.Name, m.Price, m.RestaurantId, d.Type AS DishType, mn.Id AS MenuId
                      FROM [dbo].[Meal] m
                      LEFT JOIN [dbo].[Dish] d ON m.Id = d.Id
                      LEFT JOIN [dbo].[Menu] mn ON m.Id = mn.Id
                      WHERE m.Id = @MealId",
                    connection);
                command.Parameters.AddWithValue("@MealId", mealId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        if (!reader.IsDBNull(reader.GetOrdinal("DishType")))
                        {
                            return new Dish
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Price = reader.GetDecimal(2),
                                RestaurantId = reader.GetInt32(3),
                                Type = Enum.Parse<DishesTypeEnum>(reader.GetString(4))
                            };
                        }
                        else if (!reader.IsDBNull(reader.GetOrdinal("MenuId")))
                        {
                            var menu = new Menu
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Price = reader.GetDecimal(2),
                                RestaurantId = reader.GetInt32(3)
                            };
                            await reader.CloseAsync(); 

                            var dishCommand = new SqlCommand(
                                @"SELECT d.Id, me.Name, me.Price, d.Type
                                  FROM [dbo].[Menu_Dishes] md
                                  INNER JOIN [dbo].[Dish] d ON md.DishId = d.Id
                                  INNER JOIN [dbo].[Meal] me ON d.Id = me.Id
                                  WHERE md.MenuId = @MenuId",
                                connection);
                            dishCommand.Parameters.AddWithValue("@MenuId", menu.Id);

                            using (var dishReader = await dishCommand.ExecuteReaderAsync())
                            {
                                while (await dishReader.ReadAsync())
                                {
                                    menu.AddDish(new Dish
                                    {
                                        Id = dishReader.GetInt32(0),
                                        Name = dishReader.GetString(1),
                                        Price = dishReader.GetDecimal(2),
                                        Type = Enum.Parse<DishesTypeEnum>(dishReader.GetString(3))
                                    });
                                }
                            }

                            return menu;
                        }
                    }
                }

                return null;
            }
        }

        public async Task<Dish> GetDishByIdAsync(int dishId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(
                    @"SELECT d.Id, m.Name, m.Price, d.Type, m.RestaurantId
                   FROM [dbo].[Dish] d
                   INNER JOIN [dbo].[Meal] m ON d.Id = m.Id
                   WHERE d.Id = @DishId",
                    connection);

                command.Parameters.AddWithValue("@DishId", dishId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        return new Dish
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Price = reader.GetDecimal(2),
                            Type = Enum.Parse<DishesTypeEnum>(reader.GetString(3)),
                            RestaurantId = reader.GetInt32(4)
                        };
                    }
                    return null;
                }
            }
        }
    }
}