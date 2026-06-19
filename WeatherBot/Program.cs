using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using WeatherBot.Data;
using WeatherBot.Models;
using WeatherBot.Services;

const string botToken = "8664852545:AAGEHAYRYK--zeJlcNRevtfZ9ni_9nQPUg0";
const string weatherApiKey = "48b82b866417421e9fb123128260906";

using var db = new AppDbContext();
await db.Database.EnsureCreatedAsync();

var bot = new TelegramBotClient(botToken);
var weatherService = new WeatherService(weatherApiKey);

var userState = new Dictionary<long, string>();
var userCity = new Dictionary<long, string>();

var mainKeyboard = new ReplyKeyboardMarkup(new[]
    {
        new[] { new KeyboardButton("🌤 Погода зараз"), new KeyboardButton("📅 Прогноз на 7 днів") },
        new[] { new KeyboardButton("🕐 Погода по годинах"), new KeyboardButton("🌅 Схід/Захід сонця") },
        new[] { new KeyboardButton("🌈 Якість повітря"), new KeyboardButton("📋 Історія запитів") },
        new[] { new KeyboardButton("🏙 Змінити місто") },
        new[] { KeyboardButton.WithRequestLocation("📍 Погода тут (геолокація)") }
    })
    { ResizeKeyboard = true };

bot.StartReceiving(
    updateHandler: async (botClient, update, ct) =>
    {
        if (update.Message is not { } message) return;

        var chatId = message.Chat.Id;
        var username = message.From?.Username ?? message.From?.FirstName ?? "невідомий";

        if (message.Location is { } loc)
        {
            var result = await weatherService.GetWeatherByCoordsAsync(loc.Latitude, loc.Longitude);
            await botClient.SendMessage(chatId, result, replyMarkup: mainKeyboard, cancellationToken: ct);
            return;
        }

        if (message.Text is not { } text) return;

        if (text == "/start")
        {
            await botClient.SendMessage(chatId,
                "👋 Привіт! Я бот погоди.\n\nОбери що хочеш дізнатись:",
                replyMarkup: mainKeyboard,
                cancellationToken: ct);
            return;
        }

        if (text == "🌤 Погода зараз")
        {
            if (userCity.TryGetValue(chatId, out var savedCity))
            {
                var result = await weatherService.GetWeatherAsync(savedCity);
                await botClient.SendMessage(chatId, result, replyMarkup: mainKeyboard, cancellationToken: ct);
            }
            else
            {
                userState[chatId] = "weather";
                await botClient.SendMessage(chatId,
                    "🏙 Введи назву міста:",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct);
            }
            return;
        }

        if (text == "📅 Прогноз на 7 днів")
        {
            if (userCity.TryGetValue(chatId, out var savedCity))
            {
                var result = await weatherService.GetForecastAsync(savedCity);
                await botClient.SendMessage(chatId, result, replyMarkup: mainKeyboard, cancellationToken: ct);
            }
            else
            {
                userState[chatId] = "forecast";
                await botClient.SendMessage(chatId,
                    "🏙 Введи назву міста для прогнозу:",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct);
            }
            return;
        }
        if (text == "🕐 Погода по годинах")
        {
            if (userCity.TryGetValue(chatId, out var savedCity))
            {
                var result = await weatherService.GetHourlyAsync(savedCity);
                await botClient.SendMessage(chatId, result, replyMarkup: mainKeyboard, cancellationToken: ct);
            }
            else
            {
                userState[chatId] = "hourly";
                await botClient.SendMessage(chatId,
                    "🏙 Введи назву міста:",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct);
            }
            return;
        }
        if (text == "🌈 Якість повітря")
        {
            if (userCity.TryGetValue(chatId, out var savedCity))
            {
                var result = await weatherService.GetAirQualityAsync(savedCity);
                await botClient.SendMessage(chatId, result, replyMarkup: mainKeyboard, cancellationToken: ct);
            }
            else
            {
                userState[chatId] = "airquality";
                await botClient.SendMessage(chatId,
                    "🏙 Введи назву міста:",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct);
            }
            return;
        }
        if (text == "🌅 Схід/Захід сонця")
        {
            if (userCity.TryGetValue(chatId, out var savedCity))
            {
                var result = await weatherService.GetAstroAsync(savedCity);
                await botClient.SendMessage(chatId, result, replyMarkup: mainKeyboard, cancellationToken: ct);
            }
            else
            {
                userState[chatId] = "astro";
                await botClient.SendMessage(chatId,
                    "🏙 Введи назву міста:",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct);
            }
            return;
        }

        if (text == "🏙 Змінити місто")
        {
            userCity.Remove(chatId);
            userState[chatId] = "weather";
            await botClient.SendMessage(chatId,
                "🏙 Введи нову назву міста:",
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: ct);
            return;
        }
        if (text == "📋 Історія запитів")
        {
            var history = db.WeatherRequests
                .Where(r => r.Username == username)
                .OrderByDescending(r => r.RequestedAt)
                .Take(5)
                .ToList();

            if (!history.Any())
            {
                await botClient.SendMessage(chatId,
                    "📋 Історія порожня.",
                    replyMarkup: mainKeyboard,
                    cancellationToken: ct);
                return;
            }

            var historyText = "📋 Твої останні запити:\n\n" +
                string.Join("\n", history.Select(r =>
                    $"• {r.City} — {r.RequestedAt:dd.MM.yyyy HH:mm}"));

            await botClient.SendMessage(chatId, historyText,
                replyMarkup: mainKeyboard,
                cancellationToken: ct);
            return;
        }

        if (userState.TryGetValue(chatId, out var state))
        {
            string result = state switch
            {
                "forecast" => await weatherService.GetForecastAsync(text),
                "astro" => await weatherService.GetAstroAsync(text),
                "hourly" => await weatherService.GetHourlyAsync(text),
                "airquality" => await weatherService.GetAirQualityAsync(text),
                _ => await weatherService.GetWeatherAsync(text)
            };

            if (!result.StartsWith("❌"))
            {
                userCity[chatId] = text;

                db.WeatherRequests.Add(new WeatherRequest
                {
                    Username = username,
                    City = text,
                    RequestedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync(ct);
            }

            userState.Remove(chatId);

            await botClient.SendMessage(chatId, result,
                replyMarkup: mainKeyboard,
                cancellationToken: ct);
            return;
        }
        

        await botClient.SendMessage(chatId,
            "Натисни /start або обери дію з меню 👇",
            replyMarkup: mainKeyboard,
            cancellationToken: ct);
    },
    errorHandler: (botClient, ex, ct) =>
    {
        Console.WriteLine($"Помилка: {ex.Message}");
        return Task.CompletedTask;
    }
);

Console.WriteLine("Бот запущено. Натисни Enter для зупинки.");
Console.ReadLine();