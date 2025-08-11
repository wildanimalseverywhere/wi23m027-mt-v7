
using System.Text.Json.Serialization;
using System.Text.Json;
using wi23m027.v7.shared.Engines;

namespace wi23m027.v7.shared
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            Environment.SetEnvironmentVariable("D365_BASE_URL", builder.Configuration["D365_BASE_URL"]);
            Environment.SetEnvironmentVariable("D365_TENANT_ID", builder.Configuration["D365_TENANT_ID"]);
            Environment.SetEnvironmentVariable("D365_CLIENT_SECRET", builder.Configuration["D365_CLIENT_SECRET"]);
            Environment.SetEnvironmentVariable("D365_CLIENT_ID", builder.Configuration["D365_CLIENT_ID"]);
            Environment.SetEnvironmentVariable("AUDIT_CACHE_CONN", $"Data Source={Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data Source=cache.db")};");
            // Add services to the container.
            builder.Services.AddControllers().AddJsonOptions(o =>
            {
                o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddSingleton<IExtraktorEngine>(f => new ExtraktorEngine());

            var app = builder.Build();

            app.UseDefaultFiles();
            app.UseStaticFiles();


            app.UseSwagger();
            app.UseSwaggerUI();


            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.MapFallbackToFile("/index.html");

            app.Run();
        }
    }
}
