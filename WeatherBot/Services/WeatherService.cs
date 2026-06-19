using Newtonsoft.Json.Linq;

namespace WeatherBot.Services;

public class WeatherService
{
    private readonly string _apiKey;
    private readonly HttpClient _http = new();

    public WeatherService(string apiKey)
    {
        _apiKey = apiKey;
    }

    public async Task<string> GetWeatherAsync(string city)
    {
        var query = BuildQuery(city);

        var url = $"https://api.weatherapi.com/v1/current.json?key={_apiKey}&q={Uri.EscapeDataString(query)}&aqi=no&lang=uk";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(url);
        }
        catch (Exception ex)
        {
            return $"❌ Помилка з'єднання: {ex.Message}";
        }

        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return "❌ Місто не знайдено. Спробуй написати англійською, наприклад: Kyiv";
        }

        var data = JObject.Parse(json);
        var location = data["location"]!;
        var current = data["current"]!;

        var name = location["name"];
        var country = location["country"];
        var tempC = (double)current["temp_c"]!;
        var feelsLike = current["feelslike_c"];
        var humidity = current["humidity"];
        var description = current["condition"]!["text"];
        var windKph = current["wind_kph"];
        var uv = current["uv"];
        var visKm = current["vis_km"];

        var advice = GetClothingAdvice(tempC);

        return $"📍 {name}, {country}\n" +
               $"🌡 Температура: {tempC}°C\n" +
               $"🤔 Відчувається як: {feelsLike}°C\n" +
               $"💧 Вологість: {humidity}%\n" +
               $"☀️ UV індекс: {uv}\n" +
               $"👁 Видимість: {visKm} км\n" +
               $"☁️ {description}\n" +
               $"💨 Вітер: {windKph} км/год\n\n" +
               $"{advice}";
    }

    private string GetClothingAdvice(double temp)
    {
        if (temp >= 28) return "🥵 Дуже спекотно! Легкий одяг, вода і сонцезахист обов'язкові.";
        if (temp >= 22) return "😎 Тепло! Легкий літній одяг підійде ідеально.";
        if (temp >= 15) return "🙂 Комфортно. Легка куртка чи кардиган не зашкодять.";
        if (temp >= 8) return "🧥 Прохолодно. Вдягни куртку та закритий взуття.";
        if (temp >= 0) return "🧣 Холодно! Тепла куртка, шапка і шарф рекомендовані.";
        return "🥶 Дуже холодно! Вдягайся максимально тепло, шапка і рукавиці обов'язкові.";
    }

    private string BuildQuery(string city)
    {
        var trimmed = city.Trim();

        var ukrToEng = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Київ", "Kyiv" },
            { "Буча", "50.5450,30.2127" },
            { "Львів", "Lviv" },
            { "Одеса", "Odesa" },
            { "Харків", "Kharkiv" },
            { "Дніпро", "Dnipro" },
            { "Запоріжжя", "Zaporizhzhia" },
            { "Вінниця", "Vinnytsia" },
            { "Полтава", "Poltava" },
            { "Чернігів", "Chernihiv" },
            { "Черкаси", "Cherkasy" },
            { "Суми", "Sumy" },
            { "Житомир", "Zhytomyr" },
            { "Хмельницький", "Khmelnytskyi" },
            { "Рівне", "Rivne" },
            { "Кропивницький", "Kropyvnytskyi" },
            { "Тернопіль", "Ternopil" },
            { "Луцьк", "Lutsk" },
            { "Івано-Франківськ", "Ivano-Frankivsk" },
            { "Ужгород", "Uzhhorod" },
            { "Миколаїв", "Mykolaiv" },
            { "Херсон", "Kherson" },
            { "Чернівці", "Chernivtsi" },
            { "Ірпінь", "Irpin" },
            { "Бровари", "Brovary" },
            { "Біла Церква", "Bila Tserkva" }
        };

        if (ukrToEng.TryGetValue(trimmed, out var mapped))
            return mapped.Contains(',') && mapped.Contains('.') ? mapped : $"{mapped}, Ukraine";

        if (trimmed.Equals("Bucha", StringComparison.OrdinalIgnoreCase))
            return "50.5450,30.2127";

        if (trimmed.Contains(','))
            return trimmed;

        return $"{trimmed}, Ukraine";
    }

    public async Task<string> GetForecastAsync(string city)
    {
        var query = BuildQuery(city);

        var url = $"https://api.weatherapi.com/v1/forecast.json?key={_apiKey}&q={Uri.EscapeDataString(query)}&days=7&lang=uk";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(url);
        }
        catch (Exception ex)
        {
            return $"❌ Помилка з'єднання: {ex.Message}";
        }

        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return "❌ Місто не знайдено. Спробуй написати англійською, наприклад: Kyiv";
        }

        var data = JObject.Parse(json);
        var name = data["location"]!["name"];
        var country = data["location"]!["country"];
        var days = data["forecast"]!["forecastday"]!;

        var result = $"📅 Прогноз на 7 днів — {name}, {country}\n\n";

        foreach (var day in days)
        {
            var date = day["date"]?.ToString();
            var maxTemp = day["day"]!["maxtemp_c"];
            var minTemp = day["day"]!["mintemp_c"];
            var desc = day["day"]!["condition"]!["text"];
            result += $"📆 {date}\n🌡 {minTemp}°C — {maxTemp}°C, {desc}\n\n";
        }

        return result;
    }

    public async Task<string> GetAstroAsync(string city)
    {
        var query = BuildQuery(city);

        var url = $"https://api.weatherapi.com/v1/forecast.json?key={_apiKey}&q={Uri.EscapeDataString(query)}&days=1&lang=uk";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(url);
        }
        catch (Exception ex)
        {
            return $"❌ Помилка з'єднання: {ex.Message}";
        }

        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return "❌ Місто не знайдено. Спробуй написати англійською, наприклад: Kyiv";
        }

        var data = JObject.Parse(json);
        var name = data["location"]!["name"];
        var country = data["location"]!["country"];
        var astro = data["forecast"]!["forecastday"]![0]!["astro"]!;

        var sunrise = astro["sunrise"];
        var sunset = astro["sunset"];
        var moonPhase = astro["moon_phase"];
        var moonIllumination = astro["moon_illumination"];

        var moonPhaseUk = TranslateMoonPhase(moonPhase?.ToString() ?? "");

        return $"📍 {name}, {country}\n\n" +
               $"🌅 Схід сонця: {sunrise}\n" +
               $"🌇 Захід сонця: {sunset}\n" +
               $"🌙 Фаза місяця: {moonPhase} ({moonPhaseUk})\n" +
               $"💡 Освітленість місяця: {moonIllumination}%";
    }

    public async Task<string> GetHourlyAsync(string city)
    {
        var query = BuildQuery(city);

        var url = $"https://api.weatherapi.com/v1/forecast.json?key={_apiKey}&q={Uri.EscapeDataString(query)}&days=1&lang=uk";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(url);
        }
        catch (Exception ex)
        {
            return $"❌ Помилка з'єднання: {ex.Message}";
        }

        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return "❌ Місто не знайдено. Спробуй написати англійською, наприклад: Kyiv";
        }

        var data = JObject.Parse(json);
        var name = data["location"]!["name"];
        var country = data["location"]!["country"];
        var hours = data["forecast"]!["forecastday"]![0]!["hour"]!;

        var nowHour = DateTime.Now.Hour;

        var result = $"🕐 Погода по годинах — {name}, {country}\n\n";

        foreach (var hour in hours)
        {
            var timeStr = hour["time"]?.ToString();
            var hourNum = int.Parse(timeStr!.Split(' ')[1].Split(':')[0]);

            if (hourNum < nowHour) continue;

            var temp = hour["temp_c"];
            var desc = hour["condition"]!["text"];
            var rainChance = hour["chance_of_rain"];

            result += $"🕐 {hourNum:00}:00 — {temp}°C, {desc}";
            if (rainChance != null && (int)rainChance > 30)
                result += $" 🌧 {rainChance}%";
            result += "\n";
        }

        return result;
    }

    public async Task<string> GetWeatherByCoordsAsync(double lat, double lon)
    {
        var latStr = lat.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var lonStr = lon.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var url = $"https://api.weatherapi.com/v1/forecast.json?key={_apiKey}&q={latStr},{lonStr}&days=1&alerts=yes&lang=uk";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(url);
        }
        catch (Exception ex)
        {
            return $"❌ Помилка з'єднання: {ex.Message}";
        }

        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return "❌ Не вдалося визначити погоду за твоєю локацією.";
        }

        var data = JObject.Parse(json);
        var location = data["location"]!;
        var current = data["current"]!;

        var name = location["name"];
        var country = location["country"];
        var tempC = (double)current["temp_c"]!;
        var feelsLike = current["feelslike_c"];
        var humidity = current["humidity"];
        var description = current["condition"]!["text"];
        var windKph = current["wind_kph"];
        var uv = current["uv"];

        var advice = GetClothingAdvice(tempC);
        var alertText = GetAlertsText(data);

        return $"📍 {name}, {country} (за геолокацією)\n" +
               $"🌡 Температура: {tempC}°C\n" +
               $"🤔 Відчувається як: {feelsLike}°C\n" +
               $"💧 Вологість: {humidity}%\n" +
               $"☀️ UV індекс: {uv}\n" +
               $"☁️ {description}\n" +
               $"💨 Вітер: {windKph} км/год\n\n" +
               $"{advice}" +
               $"{alertText}";
    }
    public async Task<string> GetAirQualityAsync(string city)
    {
        var query = BuildQuery(city);

        var url = $"https://api.weatherapi.com/v1/current.json?key={_apiKey}&q={Uri.EscapeDataString(query)}&aqi=yes&lang=uk";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(url);
        }
        catch (Exception ex)
        {
            return $"❌ Помилка з'єднання: {ex.Message}";
        }

        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return "❌ Місто не знайдено. Спробуй написати англійською, наприклад: Kyiv";
        }

        var data = JObject.Parse(json);
        var name = data["location"]!["name"];
        var country = data["location"]!["country"];
        var aqi = data["current"]?["air_quality"];

        if (aqi == null)
        {
            return $"📍 {name}, {country}\n\n❌ Дані про якість повітря недоступні для цього місця.";
        }

        var pm25 = aqi["pm2_5"];
        var pm10 = aqi["pm10"];
        var o3 = aqi["o3"];
        var co = aqi["co"];

        var pm25Value = pm25 != null ? (double)pm25 : 0;
        var qualityText = GetAirQualityLevel(pm25Value);

        return $"📍 {name}, {country}\n\n" +
               $"🌈 Якість повітря: {qualityText}\n\n" +
               $"🔹 PM2.5: {pm25:0.0} μg/m³\n" +
               $"🔹 PM10: {pm10:0.0} μg/m³\n" +
               $"🔹 Озон (O3): {o3:0.0} μg/m³\n" +
               $"🔹 Монооксид вуглецю (CO): {co:0.0} μg/m³";
    }

    private string GetAirQualityLevel(double pm25)
    {
        if (pm25 <= 12) return "🟢 Добра";
        if (pm25 <= 35) return "🟡 Помірна";
        if (pm25 <= 55) return "🟠 Шкідлива для чутливих груп";
        if (pm25 <= 150) return "🔴 Шкідлива";
        return "🟣 Дуже шкідлива";
    }
    private string GetAlertsText(JObject data)
    {
        var alerts = data["alerts"]?["alert"];
        if (alerts == null || !alerts.HasValues) return "";

        var result = "\n\n⚠️ Погодні застереження:\n";
        foreach (var alert in alerts)
        {
            var headline = alert["headline"]?.ToString();
            result += $"• {headline}\n";
        }
        return result;
    }

    private string TranslateMoonPhase(string phase)
    {
        return phase switch
        {
            "New Moon" => "Новий місяць",
            "Waxing Crescent" => "Молодий місяць",
            "First Quarter" => "Перша четверть",
            "Waxing Gibbous" => "Прибуваючий місяць",
            "Full Moon" => "Повний місяць",
            "Waning Gibbous" => "Убуваючий місяць",
            "Last Quarter" => "Остання четверть",
            "Waning Crescent" => "Старий місяць",
            _ => phase
        };
    }
}