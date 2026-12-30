namespace RTS.Sim
{
    public enum UnitType : byte
    {
        Spearmen,
        Swordsmen,
        Archers,
        Cavalry,
        Builders,
    }

    /// <summary>How a squad behaves when it has no order.</summary>
    public enum Stance : byte
    {
        /// <summary>Engages enemies near its post and returns there.</summary>
        Defend,
        /// <summary>Like Defend, but sees and follows much further.</summary>
        Aggressive,
        /// <summary>Never leaves its post.</summary>
        Hold,
    }
}
