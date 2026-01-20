using Grpc.Core;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace RMS.GrpcService.Authenticator
{
	public static class JwtAuthenticationManager
	{
		#region App Stuff
		public static AppAuthenticationResponse AppAuthenticate(AuthenticationRequest authReq)
		{
			try
			{
				List<Claim> claims = new List<Claim>()
				{
					 new Claim("id", authReq.Id),
					 new Claim("username",  authReq.UserName),
					 new Claim("residenceId",authReq.ResidenceId),
                     //new Claim(ClaimTypes.Role, authReq.Role) // Single Role
                };

				if (authReq.Role != null)
				{
					foreach (var item in authReq.Role)
					{
						string role = item.ToString();
						claims.Add(new Claim(ClaimTypes.Role, role));
					}
				}



				var token = GenerateToken(authReq.AccessTokenSecret, authReq.AesSecret, authReq.Issuer, authReq.Audience, authReq.AccesTokenExpirationMinutes, claims);
				var refreshToken = GenerateToken(authReq.RefreshTokenSecret, authReq.AesSecret, authReq.Issuer, authReq.Audience, authReq.RefreshTokenExpirationMinutes, null);

				return new AppAuthenticationResponse
				{
					AccessToken = token,
					RefreshToken = refreshToken,
					Error = new() { Message = $"Success", Code = (int)HttpStatusCode.OK, IsOk = true }
				};
			}
			catch (RpcException ex)
			{
				return new AppAuthenticationResponse
				{
					Error = new() { Message = ex.Message, Code = (int)HttpStatusCode.InternalServerError, IsOk = false }
				};
			}
		}
		#endregion

		#region Authenticate
		public static AuthenticationResponse Authenticate(AuthenticationRequest authReq)
		{
			try
			{
				List<Claim> claims = new List<Claim>()
				{
					 new Claim("id", Encrypt(authReq.AesSecret, authReq.Id)),
					 new Claim("username", Encrypt(authReq.AesSecret, authReq.UserName)),
					 new Claim("residenceId", Encrypt(authReq.AesSecret, authReq.ResidenceId)),
					 new Claim("residenceName", Encrypt(authReq.AesSecret, authReq.ResidenceName)),

                     //new Claim(ClaimTypes.Role, authReq.Role) // Single Role
                };

				if (authReq.Role != null)
				{
					foreach (var item in authReq.Role)
					{
						string role = item.ToString();
						claims.Add(new Claim(ClaimTypes.Role, role));
					}
				}



				var token = GenerateToken(authReq.AccessTokenSecret, authReq.AesSecret, authReq.Issuer, authReq.Audience, authReq.AccesTokenExpirationMinutes, claims);
				var refreshToken = GenerateToken(authReq.RefreshTokenSecret, authReq.AesSecret, authReq.Issuer, authReq.Audience, authReq.RefreshTokenExpirationMinutes, null);

				return new AuthenticationResponse
				{
					AccessToken = token,
					RefreshToken = refreshToken,
					Error = new() { Message = $"Success", Code = (int)HttpStatusCode.OK, IsOk = true }
				};
			}
			catch (RpcException ex)
			{
				return new AuthenticationResponse
				{
					Error = new() { Message = ex.Message, Code = (int)HttpStatusCode.InternalServerError, IsOk = false }
				};
			}
		}
		#endregion

		#region ResetPasswordToken
		public static ForgotPasswordResponse ResetPassword(ForgotPasswordRequest authReq)
		{
			try
			{
				List<Claim> claims = new List<Claim>()
				{
					 new Claim("id", Encrypt(authReq.AesSecret, authReq.Id)),
					 new Claim("email", Encrypt(authReq.AesSecret, authReq.Email))
				};

				var token = GenerateToken(authReq.ForgotPasswordSecret, authReq.AesSecret, authReq.Issuer, authReq.Audience, authReq.ForgotPasswordExpirationMinutes, claims);

				return new ForgotPasswordResponse
				{
					AccessToken = token,
					Error = new() { Message = $"A link to reset your password has been sent to your email address.", Code = (int)HttpStatusCode.OK, IsOk = true }
				};
			}
			catch (RpcException ex)
			{
				return new ForgotPasswordResponse
				{
					Error = new() { Message = ex.Message, Code = (int)HttpStatusCode.InternalServerError, IsOk = false }
				};
			}
		}
		#endregion

		#region Generate Token
		private static string GenerateToken(string secretKey, string aesSecret, string issuer, string audience, double expirationMinutes, List<Claim>? claims)
		{
			SecurityKey key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey));
			SigningCredentials credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature);
			JwtSecurityToken token = new JwtSecurityToken(
				Encrypt(aesSecret, issuer),
				Encrypt(aesSecret, audience),
				claims,
				DateTime.Now,
				DateTime.Now.AddMinutes(expirationMinutes),
				credentials);
			return new JwtSecurityTokenHandler().WriteToken(token);
		}
		#endregion

		#region RefreshToken Validate
		public static AuthenticationResponse RefreshToken(AuthenticationRequest authReq)
		{
			TokenValidationParameters validationParameters = new TokenValidationParameters()
			{
				IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(authReq.RefreshTokenSecret)),
				ValidIssuer = authReq.Issuer,
				ValidAudience = authReq.Audience,
				ValidateIssuerSigningKey = true,
				ValidateIssuer = false,
				ValidateAudience = false,
				ClockSkew = TimeSpan.Zero
			};

			JwtSecurityTokenHandler tokenHandler = new JwtSecurityTokenHandler();
			try
			{
				tokenHandler.ValidateToken(authReq.RefreshToken, validationParameters, out SecurityToken validatedToken);
				return new AuthenticationResponse
				{
					Error = new() { Message = "Success", Code = (int)HttpStatusCode.OK, IsOk = true }
				};
			}
			catch (RpcException ex)
			{
				return new AuthenticationResponse
				{
					Error = new() { Message = ex.Message, Code = (int)HttpStatusCode.InternalServerError, IsOk = false }
				};
			}

		}
		#endregion

		#region AesEncrypt
		public static string Encrypt(string key, string value)
		{
			var keyBytes = Encoding.UTF8.GetBytes(Convert.ToBase64String(Encoding.UTF8.GetBytes(key)).Substring(0, 32));
			var ivBytes = new byte[16];
			var valBytes = Encoding.UTF8.GetBytes(value);

			using (var rng = RandomNumberGenerator.Create())
			{
				const string randomChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
				rng.GetBytes(ivBytes);
				for (int i = 0; i < ivBytes.Length; i++)
				{
					ivBytes[i] = Encoding.UTF8.GetBytes(randomChars, ivBytes[i] % randomChars.Length, 1)[0];
				}
			}

			using (Aes aes = Aes.Create())
			{
				aes.KeySize = 256;
				aes.Mode = CipherMode.CBC;

				using (var encryptor = aes.CreateEncryptor(keyBytes, ivBytes))
				{
					using (var stream = new MemoryStream())
					{
						using (var crypto = new CryptoStream(stream, encryptor, CryptoStreamMode.Write))
						{
							crypto.Write(valBytes);
							crypto.FlushFinalBlock();
							crypto.Flush();
							stream.Flush();

							var iv = Encoding.UTF8.GetString(ivBytes);
							var cryptText = Convert.ToBase64String(stream.GetBuffer(), 0, (int)stream.Length);

							var encrypted = $"{cryptText}::{iv}";
							var encryptedUtf8 = Encoding.UTF8.GetBytes(encrypted);
							var encryptedBase64 = Convert.ToBase64String(encryptedUtf8);

							return encryptedBase64;
						}
					}
				}
			}
		}
		#endregion
	}
}
