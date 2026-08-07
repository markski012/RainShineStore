namespace RainShineStore.Contract.Identity;

public record RegisterRequest(string Email, string Password, string? FirstName, string? LastName);

public record UpdateProfileRequest(string? FirstName, string? LastName, string? Avatar, DateTime? DateOfBirth, string? PhoneNumber);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record DeleteAccountRequest(string CurrentPassword);

public record CreateAdminUserRequest(string Email, string Password, string FullName, string Role);

public record AdminUserRecord(string Id, string Email, string FullName, string Role, bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt);

public record AllUserRecord(string Id, string Email, string FullName, string CurrentRole, bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt);

public record AdminUpdateUserRequest(string? FirstName, string? LastName, string? Email);

public record ChangeRoleRequest(string Role);

public record UserProfileResponse(
    string Id,
    string? UserName,
    string? Email,
    string? FirstName,
    string? LastName,
    string? Avatar,
    DateTime? DateOfBirth,
    string? Realm,
    string? PhoneNumber,
    bool TwoFactorEnabled,
    bool EmailConfirmed,
    string[] Roles,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    bool IsActive);
