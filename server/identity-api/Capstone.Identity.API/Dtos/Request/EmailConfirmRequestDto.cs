using System.ComponentModel.DataAnnotations;

namespace Capstone.Identity.API.Dtos.Request
{
    public class EmailConfirmRequestDto
    {
        [Required]
        public Guid? AppUserId { get; set; }
        [Required]
        public string Token { get; set; }
    }
}
