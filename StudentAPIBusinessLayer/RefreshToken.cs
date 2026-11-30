using StudentApi.Data;
using System;
using System.Security.Cryptography;
using System.Text;

namespace StudentApi.Models
{
    public record TokenRotationResult(bool Success, int StudentID, string? NewRefreshToken, string Reason);
    public class RefreshToken
    {
        public static string CreateForStudent(int studentID, int validDays = 7)
        {
            string rawToken = TokenHelper.GenerateRefreshToken();
            string tokenHash = TokenHelper.HashToken(rawToken);
            DateTime now = DateTime.UtcNow;

            Data.clsRefreshTokenData.AddRefreshToken(studentID, tokenHash, now.AddDays(validDays), now);
            return rawToken;
        }

        public static TokenRotationResult Rotate(string incomingRawToken, int validDays = 7)
        {
            if (string.IsNullOrWhiteSpace(incomingRawToken))
                return new TokenRotationResult(false, 0, null, "Refresh token is required");

            string incomingHash = TokenHelper.HashToken(incomingRawToken);
            clsRefreshTokenDTO? storedToken = Data.clsRefreshTokenData.GetByTokenHash(incomingHash);

            if (storedToken == null)
                return new TokenRotationResult(false, 0, null, "Invalid refresh token");

            // Reuse detection: revoke all sessions if an already-revoked token is presented
            if (storedToken.RevokedAt != null)
            {
                Data.clsRefreshTokenData.RevokeAllForStudent(storedToken.StudentID);
                return new TokenRotationResult(false, storedToken.StudentID, null, "Refresh token reuse detected; all sessions revoked");
            }

            if (storedToken.ExpiresAt <= DateTime.UtcNow)
            {
                Data.clsRefreshTokenData.RevokeToken(storedToken.RefreshTokenID);
                return new TokenRotationResult(false, storedToken.StudentID, null, "Refresh token expired");
            }

            string newRawToken = TokenHelper.GenerateRefreshToken();
            string newHash = TokenHelper.HashToken(newRawToken);
            DateTime now = DateTime.UtcNow;

            bool rotated = Data.clsRefreshTokenData.RotateRefreshToken(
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
            clsRefreshTokenDTO? storedToken = Data.clsRefreshTokenData.GetByTokenHash(incomingHash);

            if (storedToken == null || storedToken.RevokedAt != null)
                return false;

            return Data.clsRefreshTokenData.RevokeToken(storedToken.RefreshTokenID);
        }
    }
}