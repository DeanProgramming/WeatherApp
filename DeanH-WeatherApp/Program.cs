using DeanH_WeatherApp.Options;
using DeanH_WeatherApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<OpenWeatherOptions>()
    .BindConfiguration("OpenWeather")
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.ApiKey) &&
        !options.ApiKey.Trim().Equals(
            "API_KEY",
            StringComparison.OrdinalIgnoreCase),
        "Missing or invalid OpenWeather:ApiKey configuration.")
    .ValidateOnStart();

builder.Services.AddHttpClient<OpenWeatherClient>(client =>
{
    client.BaseAddress = new Uri(
        "https://api.openweathermap.org/data/2.5/");

    client.Timeout = TimeSpan.FromSeconds(10);
}).RemoveAllLoggers();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
