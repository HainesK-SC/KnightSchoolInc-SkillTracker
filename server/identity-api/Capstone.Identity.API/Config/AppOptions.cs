using System.ComponentModel.DataAnnotations;

namespace Capstone.Identity.API.Config
{
    public class AppOptions
    {
        public const string SectionName = "App";
        [Required, Url]
        public string FrontendBaseUrl { get; set; } = string.Empty;
    }
}
