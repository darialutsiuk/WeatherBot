using Microsoft.EntityFrameworkCore;
using WeatherBot.Models;

namespace WeatherBot.Data;

public class AppDbContext : DbContext
{
    public DbSet<WeatherRequest> WeatherRequests { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=weatherbot.db");
    }
}