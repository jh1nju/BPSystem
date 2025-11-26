using BPSystem.Data;
using BPSystem.Data.Configurations;
using BPSystem.Models;
using BPSystem.Services.Payment;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddDbContext<BillsPaymentDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<AppUser, IdentityRole>()
    .AddEntityFrameworkStores<BillsPaymentDBContext>()
    .AddDefaultUI()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<PaymentGatewayResolver>();

//stripe configuration
builder.Services.Configure<StripeOptions>(builder.Configuration.GetSection("Stripe"));
builder.Services.AddScoped<IPaymentGateway, StripePaymentGateway>();
Stripe.StripeConfiguration.ApiKey = builder.Configuration["Stripe:SecretKey"];

//paypal configuration
builder.Services.Configure<BPSystem.Data.Configurations.PayPalOptions>(builder.Configuration.GetSection("PayPal"));
builder.Services.AddHttpClient("PayPal", c =>
{
    c.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
});
builder.Services.AddScoped<IPaymentGateway, PayPalPaymentGateway>();
builder.Services.AddScoped<BPSystem.Services.Payment.PayPalPaymentGateway>();
builder.Services.AddHttpClient<PayPalAccessTokenService>();
builder.Services.AddHttpClient<BPSystem.Services.Payment.PayPalClient>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<PayPalAccessTokenService>();


//google authentication
var configuration = builder.Configuration;
builder.Services.AddAuthentication().AddGoogle(googleOption =>
{
    googleOption.ClientId = configuration["Authentication:Google:ClientID"];
    googleOption.ClientSecret = configuration["Authentication:Google:ClientSecret"];

    googleOption.ClaimActions.MapJsonKey(ClaimTypes.GivenName, "given_name"); //adding first name and last name when logging in with google
    googleOption.ClaimActions.MapJsonKey(ClaimTypes.Surname, "family_name");
});

builder.Services.AddControllersWithViews();

builder.Services.AddRazorPages();

var app = builder.Build();



app.UseAuthentication();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
