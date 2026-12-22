using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalLifecycleTests
    {
        [Fact]
        public void MissingAnimalCanBeRestored()
        {
            var lifecycle = new AnimalLifecycle();
            lifecycle.MarkMissing();
            Assert.Equal(AnimalLifecycleStatus.Missing, lifecycle.Status);
            lifecycle.RestoreFromMissing();
            Assert.Equal(AnimalLifecycleStatus.Alive, lifecycle.Status);
        }

        [Fact]
        public void SoldAnimalCannotBeMarkedDeceasedAgain()
        {
            var lifecycle = new AnimalLifecycle();
            lifecycle.MarkSold();
            Assert.Throws<InvalidOperationException>(() => lifecycle.MarkDeceased());
        }

        [Fact]
        public void DeceasedAnimalCannotReturnToAlive()
        {
            var lifecycle = new AnimalLifecycle();
            lifecycle.MarkDeceased();
            Assert.Throws<InvalidOperationException>(() => lifecycle.RestoreFromMissing());
        }
    }
}
