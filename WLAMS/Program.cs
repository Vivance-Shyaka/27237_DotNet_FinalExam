using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. MVC (Controllers + Razor Views). Every POST form is checked with an anti-forgery token.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// 2. Database connection: the connection string is read from appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3. Login with a cookie. Not logged in -> /Account/Login, wrong role -> /Account/AccessDenied
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();   // NFR-2: data sent over HTTPS
app.UseStaticFiles();        // css, js, bootstrap
app.UseRouting();
app.UseAuthentication();     // who are you?
app.UseAuthorization();      // what may you do?

// Default route: /Controller/Action/Id
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
