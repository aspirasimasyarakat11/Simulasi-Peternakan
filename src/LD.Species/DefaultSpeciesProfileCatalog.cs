using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>Creates empty, explicitly unvalidated research profiles for the approved playable species.</summary>
    public static class DefaultSpeciesProfileCatalog
    {
        public static SpeciesBiologyProfileRegistry CreateResearchRegistry()
        {
            var registry = new SpeciesBiologyProfileRegistry();
            string[] speciesCodes = { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" };
            foreach (string code in speciesCodes)
                registry.Register(new SpeciesBiologyProfile(code, 1, "research"));
            return registry;
        }
    }
}