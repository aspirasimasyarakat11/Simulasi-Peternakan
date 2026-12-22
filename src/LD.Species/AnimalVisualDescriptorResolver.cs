using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>Resolves source-backed breed descriptors for a renderer without fabricating missing details.</summary>
    public sealed class AnimalVisualDescriptorResolver
    {
        private readonly LivestockBreedCatalog _breeds;
        private readonly BreedVisualCatalog _visuals;

        public AnimalVisualDescriptorResolver(LivestockBreedCatalog breeds, BreedVisualCatalog visuals)
        {
            _breeds = breeds ?? throw new ArgumentNullException(nameof(breeds));
            _visuals = visuals ?? throw new ArgumentNullException(nameof(visuals));
        }

        public BreedVisualProfile Resolve(AnimalIdentity animal)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (!_breeds.TryGet(animal.SpeciesCode, animal.BreedId, out _))
                throw new InvalidOperationException("Animal breed is not registered in the active breed catalogue.");
            return _visuals.TryGet(animal.SpeciesCode, animal.BreedId, out var visual)
                ? visual
                : null;
        }
    }
}