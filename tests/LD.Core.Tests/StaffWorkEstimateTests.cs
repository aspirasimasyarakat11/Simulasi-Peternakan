using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class StaffWorkEstimateTests
    {
        [Theory]
        [InlineData(0, 0.75)]
        [InlineData(50, 1.0)]
        [InlineData(100, 1.25)]
        public void SkillMapsToSharedEfficiencyScale(double skill, double expected)
        {
            Assert.Equal(expected, StaffWorkEstimate.EfficiencyFromSkill(skill), 10);
        }

        [Fact]
        public void CalculatesPartialWorkAndUnusedHours()
        {
            var result = StaffWorkEstimate.CalculateForSkill(100, 4, 20, 50);
            Assert.Equal(80, result.CompletedWorkUnits, 10);
            Assert.Equal(20, result.RemainingWorkUnits, 10);
            Assert.Equal(4, result.HoursUsed, 10);
            Assert.Equal(0, result.HoursRemaining, 10);
            Assert.False(result.IsComplete);
        }

        [Fact]
        public void CapsWorkAtRequestedAmountAndPreservesUnusedHours()
        {
            var result = StaffWorkEstimate.CalculateForSkill(10, 4, 20, 50);
            Assert.Equal(10, result.CompletedWorkUnits, 10);
            Assert.Equal(0, result.RemainingWorkUnits, 10);
            Assert.Equal(0.5, result.HoursUsed, 10);
            Assert.Equal(3.5, result.HoursRemaining, 10);
            Assert.True(result.IsComplete);
        }

        [Fact]
        public void ZeroWorkOrZeroHoursProducesNoWork()
        {
            var noDemand = StaffWorkEstimate.Calculate(0, 8, 10, 1);
            var noTime = StaffWorkEstimate.Calculate(50, 0, 10, 1);
            Assert.True(noDemand.IsComplete);
            Assert.Equal(0, noDemand.HoursUsed);
            Assert.Equal(0, noTime.CompletedWorkUnits);
            Assert.Equal(50, noTime.RemainingWorkUnits);
        }

        [Theory]
        [InlineData(-1, 1, 1, 1)]
        [InlineData(1, -1, 1, 1)]
        [InlineData(1, 1, -1, 1)]
        [InlineData(1, 1, 1, 0)]
        [InlineData(1, 1, 1, -1)]
        [InlineData(1, 1, 1, 1.5)]
        public void RejectsInvalidInputs(double work, double hours, double rate, double multiplier)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaffWorkEstimate.Calculate(work, hours, rate, multiplier));
        }

        [Theory]
        [InlineData(-0.1)]
        [InlineData(100.1)]
        public void RejectsSkillOutsideStaffContractScale(double skill)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StaffWorkEstimate.EfficiencyFromSkill(skill));
        }

        [Fact]
        public void RejectsPositiveDemandWithZeroBaseRate()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StaffWorkEstimate.Calculate(1, 2, 0, 1));
        }
    }
}