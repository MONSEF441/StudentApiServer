using StudentApi.Data;
using System;
using System.Security.Cryptography;
using System.Text;

namespace StudentAPIBusinessLayer
{
    public record TokenRotationResult(bool Success, int StudentID, string? NewRefreshToken, string Reason);

    public static class TokenHelper
    {
        public static string GenerateRefreshToken()
        {
            var bytes = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        public static string HashToken(string rawToken)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
            return Convert.ToHexString(bytes);
        }
    }

    public class clsRefreshToken
    {
        public static string CreateForStudent(int studentID, int validDays = 7)
        {
            string rawToken = TokenHelper.GenerateRefreshToken();
            string tokenHash = TokenHelper.HashToken(rawToken);
            DateTime now = DateTime.UtcNow;

            clsRefreshTokenData.AddRefreshToken(studentID, tokenHash, now.AddDays(validDays), now);
            return rawToken;
        }

        public static TokenRotationResult Rotate(string incomingRawToken, int validDays = 7)
        {
            if (string.IsNullOrWhiteSpace(incomingRawToken))
                return new TokenRotationResult(false, 0, null, "Refresh token is required");

            string incomingHash = TokenHelper.HashToken(incomingRawToken);
            clsRefreshTokenDTO? storedToken = clsRefreshTokenData.GetByTokenHash(incomingHash);

            if (storedToken == null)
                return new TokenRotationResult(false, 0, null, "Invalid refresh token");

            // Reuse detection: revoke all active tokens for this student if a revoked token is used again
            if (storedToken.RevokedAt != null)
            {
                clsRefreshTokenData.RevokeAllForStudent(storedToken.StudentID);
                return new TokenRotationResult(false, storedToken.StudentID, null, "Refresh token reuse detected; all sessions revoked");
            }

            if (storedToken.ExpiresAt <= DateTime.UtcNow)
            {
                clsRefreshTokenData.RevokeToken(storedToken.RefreshTokenID);
                return new TokenRotationResult(false, storedToken.StudentID, null, "Refresh token expired");
            }

            string newRawToken = TokenHelper.GenerateRefreshToken();
            string newHash = TokenHelper.HashToken(newRawToken);
            DateTime now = DateTime.UtcNow;

            bool rotated = clsRefreshTokenData.RotateRefreshToken(
                storedToken.RefreshTokenID,
                storedToken.StudentID,
                newHash,
                now.AddDays(validDays),
                now);

            if (!rotated)
                return new TokenRotationResult(false, storedToken.StudentID, null, "Unable to rotate refresh token");

            return new TokenRotationResult(true, storedToken.StudentID, newRawToken, "Rotated");
        }

        public static bool Revoke(string incomingRawToken)
        {
            if (string.IsNullOrWhiteSpace(incomingRawToken))
                return false;

            string incomingHash = TokenHelper.HashToken(incomingRawToken);
            clsRefreshTokenDTO? storedToken = clsRefreshTokenData.GetByTokenHash(incomingHash);

            if (storedToken == null || storedToken.RevokedAt != null)
                return false;

            return clsRefreshTokenData.RevokeToken(storedToken.RefreshTokenID);
        }
    }
}