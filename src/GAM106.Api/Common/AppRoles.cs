namespace GAM106.Api.Common;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Player = "Player";
}

public static class ItemTypes
{
    public const string Weapon = "Weapon";
    public const string Armor = "Armor";
    public const string Potion = "Potion";

    public static bool IsValid(string? type) => type is Weapon or Armor or Potion;
}
