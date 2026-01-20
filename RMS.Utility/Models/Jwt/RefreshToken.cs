using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class RefreshToken
    {
        [Key]
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string? Token { get; set; }
    }
}
