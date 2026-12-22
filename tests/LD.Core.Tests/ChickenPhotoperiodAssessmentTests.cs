using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class ChickenPhotoperiodAssessmentTests
    {
        [Theory]
        [InlineData(10, ChickenPhotoperiodStatus.BelowReference)]
        [InlineData(12, ChickenPhotoperiodStatus.WithinReference)]
        [InlineData(13, ChickenPhotoperiodStatus.WithinReference)]
        [InlineData(14, ChickenPhotoperiodStatus.WithinReference)]
        [InlineData(16, ChickenPhotoperiodStatus.AboveReference)]
        public void AssessesLayerPhotoperiodAgainstSourcedReference(
            double lightHours, ChickenPhotoperiodStatus expected)
        {
            var assessment = new ChickenPhotoperiodAssessmentEngine().Assess(
                lightHours, ChickenBiologyProfileFactory.Create());

            Assert.Equal(expected, assessment.Status);
            Assert.Equal(12, assessment.ReferenceMinimumHours);
            Assert.Equal(14, assessment.ReferenceMaximumHours);
        }
    }
}