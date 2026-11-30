using Microsoft.Data.SqlClient;
using System;
using System.Data;

namespace StudentApi.Data
{
    public class clsRefreshTokenDTO
    {
        public int RefreshTokenID { get; set; }
        public int StudentID { get; set; }
        public string TokenHash { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public string? ReplacedByTokenHash { get; set; }
    }

    public static class clsRefreshTokenData
    {
        private static readonly string _connectionString =
            "Server=.;Database=dbStudents;Trusted_Connection=True;TrustServerCertificate=True;";

        public static int AddRefreshToken(int studentID, string tokenHash, DateTime expiresAt, DateTime createdAt)
        {
            int newID = -1;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand("SP_AddRefreshToken", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@StudentID", studentID);
                command.Parameters.AddWithValue("@TokenHash", tokenHash);
                command.Parameters.AddWithValue("@ExpiresAt", expiresAt);
                command.Parameters.AddWithValue("@CreatedAt", createdAt);

                SqlParameter outputParam = new SqlParameter("@NewRefreshTokenID", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(outputParam);

                connection.Open();
                command.ExecuteNonQuery();

                if (outputParam.Value != DBNull.Value)
                    newID = (int)outputParam.Value;
            }

            return newID;
        }

        public static clsRefreshTokenDTO? GetByTokenHash(string tokenHash)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand("SP_GetRefreshTokenByHash", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@TokenHash", tokenHash);

                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new clsRefreshTokenDTO
                        {
                            RefreshTokenID = Convert.ToInt32(reader["RefreshTokenID"]),
                            StudentID = Convert.ToInt32(reader["StudentID"]),
                            TokenHash = reader["TokenHash"]?.ToString() ?? string.Empty,
                            ExpiresAt = Convert.ToDateTime(reader["ExpiresAt"]),
                            CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                            RevokedAt = reader["RevokedAt"] == DBNull.Value ? null : Convert.ToDateTime(reader["RevokedAt"]),
                            ReplacedByTokenHash = reader["ReplacedByTokenHash"] == DBNull.Value ? null : reader["ReplacedByTokenHash"].ToString()
                        };
                    }
                }
            }

            return null;
        }

        public static bool RotateRefreshToken(int oldTokenID, int studentID, string newTokenHash, DateTime expiresAt, DateTime createdAt)
        {
            bool isRotated = false;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand("SP_RotateRefreshToken", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@OldTokenID", oldTokenID);
                command.Parameters.AddWithValue("@StudentID", studentID);
                command.Parameters.AddWithValue("@NewTokenHash", newTokenHash);
                command.Parameters.AddWithValue("@ExpiresAt", expiresAt);
                command.Parameters.AddWithValue("@CreatedAt", createdAt);

                SqlParameter outputParam = new SqlParameter("@IsRotated", SqlDbType.Bit)
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(outputParam);

                connection.Open();
                command.ExecuteNonQuery();

                if (outputParam.Value != DBNull.Value)
                    isRotated = (bool)outputParam.Value;
            }

            return isRotated;
        }

        public static bool RevokeToken(int refreshTokenID)
        {
            int rowsAffected = 0;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand("SP_RevokeRefreshToken", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@RefreshTokenID", refreshTokenID);

                connection.Open();
                rowsAffected = command.ExecuteNonQuery();
            }

            return rowsAffected > 0;
        }

        public static bool RevokeAllForStudent(int studentID)
        {
            int rowsAffected = 0;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand("SP_RevokeAllRefreshTokensForStudent", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@StudentID", studentID);

                connection.Open();
                rowsAffected = command.ExecuteNonQuery();
            }

            return rowsAffected > 0;
        }
    }
}