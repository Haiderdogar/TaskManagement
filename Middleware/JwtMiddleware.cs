using TaskManagementAPI.Utilities;

namespace TaskManagementAPI.Middleware
{
    public class JwtMiddleware
    {
        private readonly RequestDelegate _next;

        public JwtMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, JwtHelper jwtHelper)
        {
            var token = context.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();

            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    var principal = jwtHelper.ValidateToken(token);
                    context.User = principal;
                }
                catch
                {
                    // Token validation failed, continue without setting the user
                    Console.WriteLine("JWT token validation failed");
                }
            }

            await _next(context);
        }
    }
}