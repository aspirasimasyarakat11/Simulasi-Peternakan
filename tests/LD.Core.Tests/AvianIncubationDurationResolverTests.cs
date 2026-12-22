using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AvianIncubationDurationResolverTests
    {
        [Fact]
        public void UsesSourcedChickenAndDuckReferenceDurations()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateReferenceSeededRegistry();
            Assert.Equal(21L * 24, AvianIncubationDurationResolver.ResolveHours(registry.GetRequired("chicken")));
            Assert.Equal(28L * 24, AvianIncubationDurationResolver.ResolveHours(registry.GetRequired("duck")));
        }

        [Fact]
        public void MuscovyVariantOverridesGeneralDuckDuration()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateReferenceSeededRegistry();
            Assert.Equal(35L * 24, AvianIncubationDurationResolver.ResolveHours(registry.GetRequired("duck"), "muscovy"));
        }

        [Fact]
        public void RejectsMammalProfilesAndUnknownVariants()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateReferenceSeededRegistry();
            Assert.Throws<InvalidOperationException>(() => AvianIncubationDurationResolver.ResolveHours(registry.GetRequired("cattle")));
            Assert.Throws<ArgumentException>(() => AvianIncubationDurationResolver.ResolveHours(registry.GetRequired("duck"), "unknown"));
            Assert.Throws<InvalidOperationException>(() => AvianIncubationDurationResolver.ResolveHours(registry.GetRequired("chicken"), "muscovy"));
        }
    }
}
