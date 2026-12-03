using System.Data;
using Microsoft.Data.SqlClient;
using StudentMgmt.Api.Models;

// ===== AUTH FILE (removable) - see README "Removing the auth endpoints" =====
namespace StudentMgmt.Api.Repositories;

/// <summary>
/// ADO.NET access to the Users table. Unlike StudentRepository (stored procedures),
/// this class uses PARAMETERIZED SQL TEXT, so you can see both styles.
/// @Email etc. are placeholders: SQL Server receives the value separately from the
/// SQL text, so a malicious value like  ' OR 1=1 --  is treated as plain text.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("StudentMgmtDb")
            ?? throw new InvalidOperationException("Connection string 'StudentMgmtDb' is missing in appsettings.json.");
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        const string sql = @"
            SELECT u.Id, u.Name, u.Dob, u.Email, u.PasswordHash, r.RoleName, u.CreatedAt
            FROM dbo.Users AS u
            INNER JOIN dbo.Roles AS r ON r.Id = u.RoleId
            WHERE u.Email = @Email;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection); // CommandType.Text is the default
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = email;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null; // no row = no such user

        return new User
        {
            Id = reader.GetInt32(0),          // columns by position, in SELECT order
            Name = reader.GetString(1),
            Dob = reader.GetDateTime(2),
            Email = reader.GetString(3),
            PasswordHash = reader.GetString(4),
            RoleName = reader.GetString(5),
            CreatedAt = reader.GetDateTime(6)
        };
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.Users WHERE Email = @Email;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = email;

        await connection.OpenAsync();
        var count = Convert.ToInt32(await command.ExecuteScalarAsync()); // single value
        return count > 0;
    }

    public async Task<int> CreateAsync(User user)
    {
        // INSERT ... SELECT looks up the RoleId from the role name in one statement.
        // OUTPUT INSERTED.Id returns the identity value of the new row.
        const string sql = @"
            INSERT INTO dbo.Users (Name, Dob, Email, PasswordHash, RoleId)
            OUTPUT INSERTED.Id
            SELECT @Name, @Dob, @Email, @PasswordHash, r.Id
            FROM dbo.Roles AS r
            WHERE r.RoleName = @RoleName;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = user.Name;
        command.Parameters.Add("@Dob", SqlDbType.Date).Value = user.Dob.Date;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 255).Value = user.Email;
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 255).Value = user.PasswordHash;
        command.Parameters.Add("@RoleName", SqlDbType.NVarChar, 20).Value = user.RoleName;

        await connection.OpenAsync();
        var newId = await command.ExecuteScalarAsync();

        // null means the role name was not found in the Roles table (script not run?).
        return newId is int id
            ? id
            : throw new InvalidOperationException($"Role '{user.RoleName}' does not exist in the Roles table.");
    }
}
