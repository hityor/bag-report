using bar_report_backend.Data.Entities;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        

        [HttpGet(Name = "GetWeatherForecast")]
        public IEnumerable<WeatherForecast> Get()
        {
            var employe = new Employee 
            {

            };
        }
    }
}
