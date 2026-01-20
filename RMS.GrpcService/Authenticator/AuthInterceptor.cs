using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.IdentityModel.Tokens;
using NLog;
using RMS.Utility.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace RMS.GrpcService.Authenticator
{
    public class AuthInterceptor : Interceptor
    {
        private readonly AuthConfig _authConfig;
        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

        public AuthInterceptor(AuthConfig authConfig)
        {
            this._authConfig = authConfig;
        }
        public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>
            (TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
        {
            //_logger.Debug($"Biometric Report from Webhook : BiometricWebhookResult = {JsonConvert.SerializeObject(request)}");
            //_logger.Debug($"{Environment.NewLine}GRPC Request{Environment.NewLine}Method: {context.Method}{Environment.NewLine}Data: {JsonConvert.SerializeObject(request, Formatting.Indented)}");

            var userContext = context.GetHttpContext().User;
            string userName = userContext.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrEmpty(userName))
            {
                string? tokenStr = context.GetHttpContext().Request?.Headers["Authorization"];
                if (!string.IsNullOrEmpty(tokenStr) && !string.IsNullOrEmpty(_authConfig.TokenSchema) && !string.IsNullOrEmpty(_authConfig.AccessTokenSecret))
                {
                    if (tokenStr.StartsWith(_authConfig.TokenSchema))
                    {
                        tokenStr = tokenStr.Split(' ')[1];
                    }

                    try
                    {
                        SecurityToken token;
                        ClaimsPrincipal claims = new JwtSecurityTokenHandler().ValidateToken(tokenStr, new TokenValidationParameters
                        {
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_authConfig.AccessTokenSecret)),
                            ValidIssuer = _authConfig.Issuer,
                            ValidateIssuer = false,
                            ValidAudience = _authConfig.Audience,
                            ValidateAudience = false,
                            ClockSkew = TimeSpan.Zero

                        }, out token);
                        context.GetHttpContext().User = claims;
                    }
                    catch (RpcException ex)
                    {

                        throw;
                    }

                }
            }

            //var response = await base.UnaryServerHandler(request, context, continuation);
            //_logger.Debug($"{Environment.NewLine}GRPC Response{Environment.NewLine}Method: {context.Method}{Environment.NewLine}Data: {JsonConvert.SerializeObject(response, Formatting.Indented)}");
            //return response;

            return await continuation(request, context);
        }
    }
}


#region JwtTokenValidator
// JWT Token Validation
//var tokenHandler = new JwtSecurityTokenHandler();
//tokenHandler.ValidateToken(tokenStr, new TokenValidationParameters
//{
//    ValidateIssuerSigningKey = true,
//    IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_authConfig.AccessTokenSecret)),
//    ValidIssuer = _authConfig.Issuer,
//    ValidateIssuer = false,
//    ValidAudience = _authConfig.Audience,
//    ValidateAudience = false,
//    ClockSkew = TimeSpan.Zero
//}, out SecurityToken validatedToken);

//var jwtToken = (JwtSecurityToken)validatedToken;
#endregion
