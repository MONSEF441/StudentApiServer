using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using StudentApi.DTOs.Auth;
using StudentApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace StudentApi.Controllers
{
    [ApiController]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ILogger<AuthController> _logger;
        private readonly IConfiguration _configuration;

        public AuthController(ILogger<AuthController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        [HttpPost("login")]
        [EnableRateLimiting("AuthLimiter")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            var studentDto = Student.GetAllStudents()
                .FirstOrDefault(s => s.Email == request.Email);

            if (studentDto == null)
            {
                _logger.LogWarning(
                    "Failed login attempt (email not found). Email={Email}, IP={IP}",
                    request.Email,
                    ip);

                return Unauthorized("Invalid credentials");
            }

            Student? student = Student.Find(studentDto.StudentID);

            if (student == null)
            {
                _logger.LogWarning(
                    "Failed login attempt (student record not found). Email={Email}, IP={IP}",
                    request.Email,
                    ip);

                return Unauthorized("Invalid credentials");
            }

            bool isValidPassword =
                BCrypt.Net.BCrypt.Verify(request.Password, student.PasswordHash);

            if (!isValidPassword)
            {
                _logger.LogWarning(
                    "Failed login attempt (bad password). Email={Email}, IP={IP}",
                    request.Email,
                    ip);

                return Unauthorized("Invalid credentials");
            }

            string accessToken = GenerateJwtToken(student);
            string refreshToken = RefreshToken.CreateForStudent(student.StudentID);

            _logger.LogInformation(
                "Successful login. UserId={UserId}, Email={Email}, IP={IP}",
                student.StudentID,
                student.Email,
                ip);

            return Ok(new TokenResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken
            });
        }

        [HttpPost("refresh")]
        [EnableRateLimiting("AuthLimiter")]
        public IActionResult Refresh([FromBody] RefreshRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            var rotation = RefreshToken.Rotate(request.RefreshToken);

            if (!rotation.Success || rotation.NewRefreshToken == null)
            {
                // Never log request.RefreshToken! Log only StudentID (if resolved), Reason, and IP
                _logger.LogWarning(
                    "Failed refresh token attempt. StudentId={StudentId}, Reason={Reason}, IP={IP}",
                    rotation.StudentID,
                    rotation.Reason,
                    ip);

                return Unauthorized(rotation.Reason);
            }

            Student? student = Student.Find(rotation.StudentID);

            if (student == null)
            {
                _logger.LogWarning(
                    "Refresh failed (student not found). StudentId={StudentId}, IP={IP}",
                    rotation.StudentID,
                    ip);

                return Unauthorized("Student not found");
            }

            string newAccessToken = GenerateJwtToken(student);

            _logger.LogInformation(
                "Refresh succeeded. UserId={UserId}, Email={Email}, IP={IP}",
                student.StudentID,
                student.Email,
                ip);

            return Ok(new TokenResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = rotation.NewRefreshToken
            });
        }

        [HttpPost("logout")]
        public IActionResult Logout([FromBody] LogoutRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            bool revoked = RefreshToken.Revoke(request.RefreshToken);

            _logger.LogInformation(
                "Logout requested. Revoked={Revoked}, IP={IP}",
                revoked,
                ip);

            return Ok("Logged out successfully");
        }

        private string GenerateJwtToken(Student student)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, student.StudentID.ToString()),
                new Claim(ClaimTypes.Email, student.Email),
                new Claim(ClaimTypes.Role, student.Role.Trim())
            };

            var jwtSigningKey = _configuration["JwtSigningKey"]
                ?? throw new InvalidOperationException("JwtSigningKey is not configured. Add it to User Secrets or environment variables.");

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSigningKey));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: "StudentApi",
                audience: "StudentApiUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(30),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}