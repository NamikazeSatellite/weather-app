using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WeatherApp
{
    public partial class WeatherForm : Form
    {
        // config
        private const string bookmarksFile = "city_bookmarks.json";
        private readonly HttpClient client = new HttpClient();

        // ui controls
        private System.ComponentModel.IContainer components = null;
        private TextBox txtSearch;
        private Button btnSearch, btnBookmark;
        private ListBox lstBookmarks;
        private Label lblCity, lblTemp, lblCondition, lblWind, lblSun;
        private PictureBox pbCurrentIcon;
        private FlowLayoutPanel forecastPanel;

        public WeatherForm()
        {
            InitializeCustomUI();
            LoadBookmarks();
            client.DefaultRequestHeaders.Add("User-Agent", "C# Weather App");
        }

        private void InitializeCustomUI()
        {
            this.components = new System.ComponentModel.Container();
            this.Text = "Open-Meteo Weather";
            this.Size = new Size(950, 650);
            this.Font = new Font("Segoe UI", 10);
            this.BackColor = Color.WhiteSmoke;

            // search Area
            txtSearch = new TextBox { Location = new Point(20, 20), Size = new Size(200, 30), PlaceholderText = "Enter City (e.g. London)" };
            btnSearch = new Button { Location = new Point(230, 19), Size = new Size(80, 29), Text = "Search", BackColor = Color.DodgerBlue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnBookmark = new Button { Location = new Point(320, 19), Size = new Size(80, 29), Text = "Save", BackColor = Color.SeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };

            // sidebar
            var lblSaved = new Label { Text = "Saved Cities:", Location = new Point(20, 70), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            lstBookmarks = new ListBox { Location = new Point(20, 95), Size = new Size(150, 480) };

            // weather panel
            var pnlCurrent = new Panel { Location = new Point(200, 70), Size = new Size(700, 220), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            lblCity = new Label { Location = new Point(20, 20), AutoSize = true, Font = new Font("Segoe UI", 24, FontStyle.Bold), Text = "Enter a city..." };
            lblTemp = new Label { Location = new Point(20, 70), AutoSize = true, Font = new Font("Segoe UI", 40, FontStyle.Bold), ForeColor = Color.DodgerBlue, Text = "--°C" };
            pbCurrentIcon = new PictureBox { Location = new Point(220, 50), Size = new Size(120, 120), SizeMode = PictureBoxSizeMode.Zoom };
            lblCondition = new Label { Location = new Point(360, 70), AutoSize = true, Font = new Font("Segoe UI", 16), Text = "--" };
            lblWind = new Label { Location = new Point(360, 110), AutoSize = true, Text = "Wind: -- km/h" };
            lblSun = new Label { Location = new Point(360, 140), AutoSize = true, Text = "Sunrise: --  |  Sunset: --" };

            pnlCurrent.Controls.AddRange(new Control[] { lblCity, lblTemp, pbCurrentIcon, lblCondition, lblWind, lblSun });

            // forecast area
            var lblForecastTitle = new Label { Text = "7-Day Forecast", Location = new Point(200, 310), AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold) };
            forecastPanel = new FlowLayoutPanel { Location = new Point(200, 340), Size = new Size(710, 200), AutoScroll = true, WrapContents = false };

            // controls
            this.Controls.AddRange(new Control[] { txtSearch, btnSearch, btnBookmark, lblSaved, lstBookmarks, pnlCurrent, lblForecastTitle, forecastPanel });

            // event something
            btnSearch.Click += async (s, e) => await SearchAndFetch(txtSearch.Text);
            btnBookmark.Click += (s, e) => SaveBookmark(txtSearch.Text);
            lstBookmarks.DoubleClick += async (s, e) => { if (lstBookmarks.SelectedItem != null) await SearchAndFetch(lstBookmarks.SelectedItem.ToString()); };

            //enter to search
            txtSearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SearchAndFetch(txtSearch.Text); } };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        // weather and geocode
        private async Task SearchAndFetch(string cityName)
        {
            if (string.IsNullOrWhiteSpace(cityName)) return;

            try
            {
                // call
                string geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(cityName)}&count=1&language=en&format=json";

                string geoJson = await client.GetStringAsync(geoUrl);

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var geoData = JsonSerializer.Deserialize<GeoResult>(geoJson, options);

                if (geoData?.results == null || geoData.results.Count == 0)
                {
                    MessageBox.Show($"City '{cityName}' not found.");
                    return;
                }

                var location = geoData.results[0];

                // format coordinate
                string lat = location.latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string lon = location.longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);

                // weather url
                string weatherUrl = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current_weather=true&daily=weathercode,temperature_2m_max,temperature_2m_min,sunrise,sunset&timezone=auto";


                string weatherJson = await client.GetStringAsync(weatherUrl);
                var weatherData = JsonSerializer.Deserialize<MeteoResponse>(weatherJson, options);

                if (weatherData != null)
                {
                    UpdateUI(location.name, location.country, weatherData);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error details: {ex.Message}");
            }
        }

        // updating current ui with new data or something
        private void UpdateUI(string city, string country, MeteoResponse data)
        {
            lblCity.Text = $"{city}, {country}";
            lblTemp.Text = $"{data.current_weather.temperature}°C";
            lblWind.Text = $"Wind: {data.current_weather.windspeed} km/h";

            var codeInfo = GetWeatherInfo(data.current_weather.weathercode);
            lblCondition.Text = codeInfo.Description;
            pbCurrentIcon.ImageLocation = codeInfo.IconUrl;

            if (data.daily.sunrise.Count > 0)
            {
                DateTime sunrise = DateTime.Parse(data.daily.sunrise[0]);
                DateTime sunset = DateTime.Parse(data.daily.sunset[0]);
                lblSun.Text = $"Sunrise: {sunrise:HH:mm}  |  Sunset: {sunset:HH:mm}";
            }

            forecastPanel.Controls.Clear();

            for (int i = 1; i < data.daily.time.Count; i++)
            {
                var dayInfo = new DailyCardData
                {
                    Date = DateTime.Parse(data.daily.time[i]),
                    MaxTemp = data.daily.temperature_2m_max[i],
                    MinTemp = data.daily.temperature_2m_min[i],
                    Code = data.daily.weathercode[i]
                };
                forecastPanel.Controls.Add(CreateForecastCard(dayInfo));
            }
        }

        private Panel CreateForecastCard(DailyCardData data)
        {
            Panel card = new Panel { Size = new Size(130, 160), BackColor = Color.White, Margin = new Padding(5) };

            Label lblDay = new Label { Text = data.Date.ToString("ddd MM/dd"), Location = new Point(10, 10), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };

            var info = GetWeatherInfo(data.Code);
            PictureBox pb = new PictureBox { Size = new Size(50, 50), Location = new Point(40, 35), SizeMode = PictureBoxSizeMode.Zoom, ImageLocation = info.IconUrl };

            Label lblHigh = new Label { Text = $"{data.MaxTemp}°", Location = new Point(25, 90), AutoSize = true, ForeColor = Color.Red, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Label lblLow = new Label { Text = $"{data.MinTemp}°", Location = new Point(75, 90), AutoSize = true, ForeColor = Color.Blue, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            Label lblDesc = new Label { Text = info.Description, Location = new Point(5, 115), Size = new Size(120, 40), TextAlign = ContentAlignment.TopCenter, Font = new Font("Segoe UI", 8) };

            card.Controls.AddRange(new Control[] { lblDay, pb, lblHigh, lblLow, lblDesc });
            return card;
        }

        // converting weather codes
        private (string Description, string IconUrl) GetWeatherInfo(int code)
        {
            string iconBase = "https://cdn.weatherapi.com/weather/64x64";

            switch (code)
            {
                case 0: return ("Clear Sky", $"{iconBase}/day/113.png");
                case 1:
                case 2:
                case 3: return ("Partly Cloudy", $"{iconBase}/day/116.png");
                case 45:
                case 48: return ("Foggy", $"{iconBase}/day/143.png");
                case 51:
                case 53:
                case 55: return ("Drizzle", $"{iconBase}/day/266.png");
                case 61:
                case 63:
                case 65: return ("Rain", $"{iconBase}/day/308.png");
                case 71:
                case 73:
                case 75: return ("Snow", $"{iconBase}/day/338.png");
                case 80:
                case 81:
                case 82: return ("Heavy Rain", $"{iconBase}/day/359.png");
                case 95:
                case 96:
                case 99: return ("Thunderstorm", $"{iconBase}/day/389.png");
                default: return ("Overcast", $"{iconBase}/day/122.png");
            }
        }

        // saving cities
        private void SaveBookmark(string city)
        {
            if (string.IsNullOrWhiteSpace(city)) return;
            var bookmarks = LoadBookmarksList();
            city = char.ToUpper(city[0]) + city.Substring(1).ToLower();

            if (!bookmarks.Contains(city))
            {
                bookmarks.Add(city);
                File.WriteAllText(bookmarksFile, JsonSerializer.Serialize(bookmarks));
                LoadBookmarks();
            }
        }

        /// <summary>
        /// SHOULD delete cities but app wont launch for some reason when i try to add it so this is obsolete
        /// </summary>
        //private void RemoveBookmark()
        //{
        //    // check if something is selected
        //    if (lstBookmarks.SelectedItem != null)
        //    {
        //        string cityToRemove = lstBookmarks.SelectedItem.ToString();

        //        // loadl 
        //        var bookmarks = LoadBookmarksList();

        //        if (bookmarks.Contains(cityToRemove))
        //        {
        //           
        //            bookmarks.Remove(cityToRemove);

        //            
        //            File.WriteAllText(bookmarksFile, JsonSerializer.Serialize(bookmarks));

        //            // Refresh the ListBox display
        //            LoadBookmarks();

        //            MessageBox.Show($"{cityToRemove} has been removed from your bookmarks.", "Success");
        //        }
        //    }
        //    else
        //    {
        //        MessageBox.Show("Please select a city from the list to remove it.", "Selection Required");
        //    }
        //}

        private void LoadBookmarks() => lstBookmarks.DataSource = LoadBookmarksList();

        private List<string> LoadBookmarksList()
        {
            if (!File.Exists(bookmarksFile)) return new List<string>();
            try { return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(bookmarksFile)); }
            catch { return new List<string>(); }
        }
//data classes
        public class GeoResult { public List<GeoLocation> results { get; set; } }
        public class GeoLocation { public string name { get; set; } public string country { get; set; } public double latitude { get; set; } public double longitude { get; set; } }

        public class MeteoResponse
        {
            public CurrentWeather current_weather { get; set; }
            public DailyWeather daily { get; set; }
        }
        public class CurrentWeather
        {
            public double temperature { get; set; }
            public double windspeed { get; set; }
            public int weathercode { get; set; }
        }
        public class DailyWeather
        {
            public List<string> time { get; set; }
            public List<int> weathercode { get; set; }
            public List<double> temperature_2m_max { get; set; }
            public List<double> temperature_2m_min { get; set; }
            public List<string> sunrise { get; set; }
            public List<string> sunset { get; set; }
        }
        public class DailyCardData { public DateTime Date; public double MaxTemp; public double MinTemp; public int Code; }
    }
}