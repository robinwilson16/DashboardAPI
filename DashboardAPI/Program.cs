using DashboardAPI.Data;
using DashboardAPI.Helpers;
using DashboardAPI.Interfaces;
using DashboardAPI.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ensure Console (and Debug) providers are present
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// add category filters for endpoint routing
builder.Logging.AddFilter("Microsoft.AspNetCore.Routing", LogLevel.Debug);
builder.Logging.AddFilter("Microsoft.AspNetCore.Routing.Matching", LogLevel.Debug);
builder.Logging.AddFilter("Microsoft.AspNetCore.Routing.EndpointMiddleware", LogLevel.Debug);

//Add Graph API
//builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
//    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"))
//        .EnableTokenAcquisitionToCallDownstreamApi()
//            .AddMicrosoftGraph(builder.Configuration.GetSection("MicrosoftGraph"))
//            .AddInMemoryTokenCaches();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Add Services Here
builder.Services.AddScoped<IAttendance, AttendanceService>();

// Database Connections
string? connectionStringMIS = DatabaseHelper.GetConnectionString("DatabaseConnectionMIS", builder.Configuration);

builder.Services.AddDbContext<MISDbContext>(options =>
    options.UseSqlServer(connectionStringMIS));

//Allow access from another URL
var origins = builder.Configuration.GetSection("APIEndpoints").Get<string[]>();


builder.Services.AddCors(options =>
    options.AddPolicy("origins",
        policy =>
        {
            policy.WithOrigins(origins ?? Array.Empty<string>())
            .AllowAnyHeader()
            .AllowAnyMethod();
        })
);

var app = builder.Build();

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.MapOpenApi();
//}

app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options
        .WithTitle("Dashboard API")
        .WithTheme(ScalarTheme.Default)
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    //.WithPreferredScheme("ApiKey")
    //.WithApiKeyAuthentication(keyOptions => keyOptions.Token = "apikey");
});

//Error Handling
if (app.Environment.IsDevelopment())
{
    //Better for displaying error messages when API called from browser
    //app.UseDeveloperExceptionPage();

    //Better for displaying error messages when API called from Scalar
    app.UseMiddleware<DashboardAPI.Middlewares.ExceptionMiddleware>();
}
else
{
    app.UseMiddleware<DashboardAPI.Middlewares.ExceptionMiddleware>();
}

app.UseHttpsRedirection();

app.UseCors("origins"); //Enable cors access using URLs above

//Add Graph API
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
