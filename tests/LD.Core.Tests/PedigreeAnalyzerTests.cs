using System.Collections.Generic;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class PedigreeAnalyzerTests
    {
        private static AnimalIdentity Animal(AnimalSex sex, long birthHour, AnimalId? dam = null, AnimalId? sire = null)
        {
            return new AnimalIdentity(AnimalId.NewId(), "cattle", "breed", "farm", sex,
                new SimulationTime(birthHour), dam, sire);
        }

        [Fact]
        public void CalculatesHalfSiblingRelationshipAsPointTwoFive()
        {
            var dam = Animal(AnimalSex.Female, 0);
            var sireA = Animal(AnimalSex.Male, 0);
            var sireB = Animal(AnimalSex.Male, 0);
            var childA = Animal(AnimalSex.Female, 24, dam.Id, sireA.Id);
            var childB = Animal(AnimalSex.Male, 48, dam.Id, sireB.Id);

            var result = new PedigreeAnalyzer().Analyze(new[] { dam, sireA, sireB, childA, childB });

            Assert.Equal(0.25, result.GetRelationshipCoefficient(childA.Id, childB.Id), 6);
        }

        [Fact]
        public void CalculatesOffspringInbreedingFromHalfSiblingParents()
        {
            var commonDam = Animal(AnimalSex.Female, 0);
            var sireA = Animal(AnimalSex.Male, 0);
            var sireB = Animal(AnimalSex.Male, 0);
            var halfSiblingA = Animal(AnimalSex.Female, 24, commonDam.Id, sireA.Id);
            var halfSiblingB = Animal(AnimalSex.Male, 48, commonDam.Id, sireB.Id);
            var offspring = Animal(AnimalSex.Female, 72, halfSiblingA.Id, halfSiblingB.Id);

            var result = new PedigreeAnalyzer().Analyze(new[]
                { commonDam, sireA, sireB, halfSiblingA, halfSiblingB, offspring });

            Assert.Equal(0.125, result.GetInbreedingCoefficient(offspring.Id), 6);
        }

        [Fact]
        public void RejectsParentBornAtSameTimeAsOffspring()
        {
            var parent = Animal(AnimalSex.Female, 10);
            var child = Animal(AnimalSex.Male, 10, parent.Id);
            Assert.Throws<System.InvalidOperationException>(() =>
                new PedigreeAnalyzer().Analyze(new[] { parent, child }));
        }
    }
}
