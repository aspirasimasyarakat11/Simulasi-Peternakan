namespace LivestockDynasty.Core
{
    /// <summary>Explicit lifecycle states for one laid egg; fertility is never assumed.</summary>
    public enum AvianEggStatus
    {
        Laid = 0,
        Fertilized = 1,
        Infertile = 2,
        Incubating = 3,
        Hatched = 4,
        Failed = 5
    }
}
