namespace LivestockDynasty.Species
{
    public enum SpeciesCode { Cattle = 1, Chicken = 2, Goat = 3, Sheep = 4, Pig = 5, Duck = 6, Horse = 7 }

    public static class SpeciesCodeExtensions
    {
        public static string ToCode(this SpeciesCode species)
        {
            switch (species)
            {
                case SpeciesCode.Cattle: return "cattle";
                case SpeciesCode.Chicken: return "chicken";
                case SpeciesCode.Goat: return "goat";
                case SpeciesCode.Sheep: return "sheep";
                case SpeciesCode.Pig: return "pig";
                case SpeciesCode.Duck: return "duck";
                case SpeciesCode.Horse: return "horse";
                default: throw new System.ArgumentOutOfRangeException(nameof(species), species, "Unknown species.");
            }
        }
    }
}
