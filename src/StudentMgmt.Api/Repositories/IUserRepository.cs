using StudentMgmt.Api.Models;

// ===== AUTH FILE (removable) - see README "Removing the auth endpoints" =====
namespace StudentMgmt.Api.Repositories;

/// <summary>Database work needed by registration and login.</summary>
public interface IUserRepository
{
    /// <summary>Finds a user (with role name) by email, or null if none exists.</summary>
    Task<User?> GetByEmailAsync(string email);

    /// <summary>True if a user with this email is already registered.</summary>
    Task<bool> EmailExistsAsync(string email);

    /// <summary>Inserts the user (RoleName is converted to RoleId) and returns the new Id.</summary>
    Task<int> CreateAsync(User user);
}
