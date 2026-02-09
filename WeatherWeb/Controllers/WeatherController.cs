using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using System.Net.Http;

namespace WeatherWeb.Controllers
{
    public class WeatherController : Controller
    {
        private readonly IConfiguration _config;
        private readonly HttpClient _http;

        public WeatherController(IConfiguration config)
        {
            _config = config;
            // HttpClient'ı burada oluşturuyoruz ama ideal olan IHttpClientFactory'dir.
            _http = new HttpClient();
        }

        [HttpGet]
        public IActionResult Index() => View();

        [HttpPost]
        public async Task<IActionResult> Index(string city)
        {
            if (string.IsNullOrWhiteSpace(city))
            {
                ViewBag.Error = "Lütfen bir şehir adı girin!";
                return View();
            }

            try
            {
                string apiKey = _config["WeatherApi:ApiKey"];

                // 1. Günlük Veri (Asenkron)
                string url = $"https://api.openweathermap.org/data/2.5/weather?q={city}&appid={apiKey}&units=metric&lang=tr";
                var response = await _http.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.Error = "Şehir bulunamadı!";
                    return View();
                }

                var json = await response.Content.ReadAsStringAsync();
                JObject data = JObject.Parse(json);

                // Null Kontrollü Atamalar (Sarı uyarıları çözer)
                ViewBag.CityName = data["name"]?.ToString();
                ViewBag.Temp = Math.Round((double)(data["main"]?["temp"] ?? 0)) + " °C";
                ViewBag.Desc = data["weather"]?[0]?["description"]?.ToString();
                ViewBag.Humidity = "%" + data["main"]?["humidity"];
                ViewBag.Icon = data["weather"]?[0]?["icon"]?.ToString();

                // 2. Tahmin Verisi (WebClient yerine HttpClient kullanarak SYSLIB0014 hatasını çözeriz)
                string forecastUrl = $"https://api.openweathermap.org/data/2.5/forecast?q={city}&appid={apiKey}&units=metric&lang=tr";
                var forecastJson = await _http.GetStringAsync(forecastUrl);
                JObject forecastData = JObject.Parse(forecastJson);

                var dailyList = new List<dynamic>();
                var forecastItems = forecastData["list"];

                if (forecastItems != null)
                {
                    foreach (var item in forecastItems)
                    {
                        string dateText = item["dt_txt"]?.ToString() ?? "";
                        if (dateText.Contains("12:00:00"))
                        {
                            dailyList.Add(new
                            {
                                Date = DateTime.Parse(dateText).ToString("dd MMM"),
                                Temp = Math.Round((double)(item["main"]?["temp"] ?? 0)) + " °C",
                                Desc = item["weather"]?[0]?["description"]?.ToString(),
                                Icon = item["weather"]?[0]?["icon"]?.ToString()
                            });
                        }
                    }
                }

                ViewBag.Forecast = dailyList;
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Bir hata oluştu: " + ex.Message;
            }

            return View();
        }
    }
}