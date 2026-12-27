namespace Matrah.Domain.Enums;

public enum TaxIdType : byte
{
    Vkn = 1,
    Tckn = 2
}

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Accountant = "Accountant";
    public const string Viewer = "Viewer";

    public static readonly string[] All = [Admin, Accountant, Viewer];
}
