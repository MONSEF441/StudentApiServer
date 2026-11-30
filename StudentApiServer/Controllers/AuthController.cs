using Microsoft.AspNetCore.Mvc;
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
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            var studentDto = Student.GetAllStudents()
                .FirstOrDefault(s => s.Email == request.Email);

            if (studentDto == null)
                return Unauthorized("Invalid credentials");

            // Load the BLL Student object via Student.Find
            Student? student = Student.Find(studentDto.StudentID);

            if (student == null)
                return Unauthorized("Invalid credentials");

            bool isValidPassword =
                BCrypt.Net.BCrypt.Verify(request.Password, student.PasswordHash);

            if (!isValidPassword)
                return Unauthorized("Invalid credentials");

            string accessToken = GenerateJwtToken(student);
            string refreshToken = clsRefreshToken.CreateForStudent(student.StudentID);

            return Ok(new TokenResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken
            });
        }

        [HttpPost("refresh")]
        public IActionResult Refresh([FromBody] RefreshRequest request)
        {
            var rotation = clsRefreshToken.Rotate(request.RefreshToken);

            if (!rotation.Success || rotation.NewRefreshToken == null)
                return Unauthorized(rotation.Reason);

            // Uses your existing Student.Find(int studentID) in BLL
            Student? student = Student.Find(rotation.StudentID);

            if (student == null)
                return Unauthorized("Student not found");

            string newAccessToken = GenerateJwtToken(student);

            return Ok(new TokenResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = rotation.NewRefreshToken
            });
        }

        [HttpPost("logout")]
        public IActionResult Logout([FromBody] LogoutRequest request)
        {
            clsRefreshToken.Revoke(request.RefreshToken);
            return Ok("Logged out successfully");
        }

        private static string GenerateJwtToken(Student student)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, student.StudentID.ToString()),
                new Claim(ClaimTypes.Email, student.Email),
                new Claim(ClaimTypes.Role, student.Role.Trim())
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("THIS_IS_A_VERY_SECRET_KEY_123456"));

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