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
            Assert.True(registry.TryGet("chicken", out var chicken));
            Assert.True(registry.TryGet("duck", out var duck));
            Assert.Equal(21L * 24, AvianIncubationDurationResolver.ResolveHours(chicken));
            Assert.Equal(28L * 24, AvianIncubationDurationResolver.ResolveHours(duck));
        }

        [Fact]
        public void MuscovyVariantOverridesGeneralDuckDuration()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateReferenceSeededRegistry();
            Assert.True(registry.TryGet("duck", out var duck));
            Assert.Equal(35L * 24, AvianIncubationDurationResolver.ResolveHours(duck, "muscovy"));
        }

        [Fact]
        public void RejectsMammalProfilesAndUnknownVariants()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateReferenceSeededRegistry();
            Assert.True(registry.TryGet("cattle", out var cattle));
            Assert.True(registry.TryGet("duck", out var duck));
            Assert.True(registry.TryGet("chicken", out var chicken));
            Assert.Throws<InvalidOperationException>(() => AvianIncubationDurationResolver.ResolveHours(cattle));
            Assert.Throws<ArgumentException>(() => AvianIncubationDurationResolver.ResolveHours(duck, "unknown"));
            Assert.Throws<InvalidOperationException>(() => AvianIncubationDurationResolver.ResolveHours(chicken, "muscovy"));
        }
    }
}
