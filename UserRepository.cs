using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace Expense_Tracker.Models
{
    public class UserRepository
    {
        public User Authenticate(string email, string password)
        {
            string query = "SELECT UserId, FullName, Email, Password, MonthlyIncome, Role, CreatedAt FROM dbo.Users WHERE Email = @Email AND Password = @Password";
            SqlParameter[] prms = {
                new SqlParameter("@Email", SqlDbType.NVarChar) { Value = email },
                new SqlParameter("@Password", SqlDbType.NVarChar) { Value = password }
            };

            DataTable dt = DbHelper.ExecuteQuery(query, prms);
            if (dt.Rows.Count > 0)
            {
                return MapUser(dt.Rows[0]);
            }
            return null;
        }

        public bool EmailExists(string email)
        {
            string query = "SELECT COUNT(1) FROM dbo.Users WHERE Email = @Email";
            SqlParameter[] prms = {
                new SqlParameter("@Email", SqlDbType.NVarChar) { Value = email }
            };
            int count = Convert.ToInt32(DbHelper.ExecuteScalar(query, prms));
            return count > 0;
        }

        public int Register(User user)
        {
            string query = @"INSERT INTO dbo.Users (FullName, Email, Password, MonthlyIncome, Role) 
                             VALUES (@FullName, @Email, @Password, @MonthlyIncome, @Role);
                             SELECT SCOPE_IDENTITY();";
            SqlParameter[] prms = {
                new SqlParameter("@FullName", SqlDbType.NVarChar) { Value = user.FullName },
                new SqlParameter("@Email", SqlDbType.NVarChar) { Value = user.Email },
                new SqlParameter("@Password", SqlDbType.NVarChar) { Value = user.Password },
                new SqlParameter("@MonthlyIncome", SqlDbType.Decimal) { Value = user.MonthlyIncome },
                new SqlParameter("@Role", SqlDbType.NVarChar) { Value = string.IsNullOrEmpty(user.Role) ? "Client" : user.Role }
            };

            object result = DbHelper.ExecuteScalar(query, prms);
            return Convert.ToInt32(result);
        }

        public User GetById(int userId)
        {
            string query = "SELECT UserId, FullName, Email, Password, MonthlyIncome, Role, CreatedAt FROM dbo.Users WHERE UserId = @UserId";
            SqlParameter[] prms = {
                new SqlParameter("@UserId", SqlDbType.Int) { Value = userId }
            };

            DataTable dt = DbHelper.ExecuteQuery(query, prms);
            if (dt.Rows.Count > 0)
            {
                return MapUser(dt.Rows[0]);
            }
            return null;
        }

        public bool UpdateIncome(int userId, decimal income)
        {
            string query = "UPDATE dbo.Users SET MonthlyIncome = @Income WHERE UserId = @UserId";
            SqlParameter[] prms = {
                new SqlParameter("@Income", SqlDbType.Decimal) { Value = income },
                new SqlParameter("@UserId", SqlDbType.Int) { Value = userId }
            };
            return DbHelper.ExecuteNonQuery(query, prms) > 0;
        }

        public List<User> GetAllUsersWithMetrics()
        {
            List<User> list = new List<User>();
            string query = @"SELECT u.UserId, u.FullName, u.Email, u.MonthlyIncome, u.Role, u.CreatedAt,
                                    COUNT(e.ExpenseId) AS TotalExpenseRecords,
                                    ISNULL(SUM(e.Amount), 0) AS TotalSpentAmount
                             FROM dbo.Users u
                             LEFT JOIN dbo.Expenses e ON u.UserId = e.UserId
                             GROUP BY u.UserId, u.FullName, u.Email, u.MonthlyIncome, u.Role, u.CreatedAt
                             ORDER BY u.CreatedAt DESC";

            DataTable dt = DbHelper.ExecuteQuery(query);
            foreach (DataRow row in dt.Rows)
            {
                User u = MapUser(row);
                u.TotalExpenseRecords = Convert.ToInt32(row["TotalExpenseRecords"]);
                u.TotalSpentAmount = Convert.ToDecimal(row["TotalSpentAmount"]);
                list.Add(u);
            }
            return list;
        }

        public bool UpdateUserRole(int userId, string role)
        {
            string query = "UPDATE dbo.Users SET Role = @Role WHERE UserId = @UserId";
            SqlParameter[] prms = {
                new SqlParameter("@Role", SqlDbType.NVarChar) { Value = role },
                new SqlParameter("@UserId", SqlDbType.Int) { Value = userId }
            };
            return DbHelper.ExecuteNonQuery(query, prms) > 0;
        }

        public bool DeleteUser(int userId)
        {
            string query = "DELETE FROM dbo.Users WHERE UserId = @UserId";
            SqlParameter[] prms = {
                new SqlParameter("@UserId", SqlDbType.Int) { Value = userId }
            };
            return DbHelper.ExecuteNonQuery(query, prms) > 0;
        }

        private User MapUser(DataRow row)
        {
            return new User
            {
                UserId = Convert.ToInt32(row["UserId"]),
                FullName = row["FullName"].ToString(),
                Email = row["Email"].ToString(),
                Password = row.Table.Columns.Contains("Password") ? row["Password"].ToString() : null,
                MonthlyIncome = row["MonthlyIncome"] != DBNull.Value ? Convert.ToDecimal(row["MonthlyIncome"]) : 0,
                Role = row.Table.Columns.Contains("Role") && row["Role"] != DBNull.Value ? row["Role"].ToString() : "Client",
                CreatedAt = Convert.ToDateTime(row["CreatedAt"])
            };
        }
    }
}
