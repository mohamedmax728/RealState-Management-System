namespace RMS.Utility.Models
{
    public class AuthConfig
    {
        public string? AccessTokenSecret { get; set; }
        public string? ForgotPasswordSecret { get; set; }
        public string? TokenSchema { get; set; }
        public string? AesSecret { get; set; }
        public double AccesTokenExpirationMinutes { get; set; }
        public string? Issuer { get; set; }
        public string? Audience { get; set; }
        public string? RefreshTokenSecret { get; set; }
        public double RefreshTokenExpirationMinutes { get; set; }
        public double ForgotPasswordExpirationMinutes { get; set; }
    }
}
