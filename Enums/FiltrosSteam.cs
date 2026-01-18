namespace SteamMarketScreener.Enums
{
    public enum WeaponType
    {
        Ak47,
        M4a1s,  // M4A1-S
        M4a4,
        Awp,
        UspS,
        Glock
    }

    public enum SkinCondition
    {
        FactoryNew = 0,     // Nova de Fábrica
        MinimalWear = 1,    // Pouco Usada
        FieldTested = 2,    // Testada em Campo
        WellWorn = 3,       // Bem Desgastada
        BattleScarred = 4   // Veterana de Guerra
    }

    // --- NOVO ENUM ---
    public enum SkinQuality
    {
        Normal,
        StatTrak,
        Souvenir
    }
}