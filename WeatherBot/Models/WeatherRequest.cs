namespace WeatherBot.Models;

public class WeatherRequest
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string City { get; set; } = "";
    public DateTime RequestedAt { get; set; }
}