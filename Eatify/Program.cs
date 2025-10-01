using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Eatify.DAL;
using Eatify.DAL.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var connectionString = builder.Configuration.GetConnectionString("local");
if (string.IsNullOrEmpty(connectionString))
{
    throw new InvalidOperationException("La chaîne de connexion 'local' n'est pas définie dans appsettings.json.");
}
builder.Services.AddSingleton(connectionString);
builder.Services.AddTransient<IAccountDAL, AccountDAL>();
builder.Services.AddTransient<IRestaurantDAL, RestaurantDAL>();
builder.Services.AddTransient<IMealDAL, MealDAL>();
builder.Services.AddTransient<IOrderDAL, OrderDAL>();
builder.Services.AddTransient<IServiceDAL, ServiceDAL>();


var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();