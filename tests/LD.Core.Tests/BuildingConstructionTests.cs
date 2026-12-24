using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class BuildingConstructionTests
    {
        private static HousingRequirementProfile Requirements() =>
            new HousingRequirementProfile("cattle", 10, 50, 1, 50, true, 30,
                "Test housing standard", "https://example.org/housing-standard",
                "Test University", "Test cattle population", BiologicalEvidenceGrade.PeerReviewed);

        private static BuildingBlueprint Blueprint(ConstructionMode mode = ConstructionMode.Freeform,
            double ventilation = 60, bool dryBedding = true, double shade = 40) =>
            new BuildingBlueprint(Guid.NewGuid(), "Cattle Barn", "cattle", mode,
                100, 500, 10, ventilation, dryBedding, shade, 12,
                new[]
                {
                    new ConstructionMaterialLine("steel", 100, 20),
                    new ConstructionMaterialLine("roofing", 50, 10)
                },
                new[] { new ConstructionLaborLine("builder", 10, 50) },
                0.2m, 500m);

        [Fact]
        public void HousingComplianceCalculatesCapacityFromAreaFeederWaterAndDesignLimit()
        {
            var blueprint = Blueprint();
            var result = new HousingComplianceEngine().Assess(blueprint, Requirements());

            Assert.True(result.IsCompliant);
            Assert.Equal(10, result.MaximumSafeCapacity);
        }

        [Fact]
        public void HousingCapacityIsCappedBeforeConvertingVeryLargeMeasurementsToInteger()
        {
            var blueprint = new BuildingBlueprint(Guid.NewGuid(), "Oversized Cattle Barn", "cattle",
                ConstructionMode.Freeform, double.MaxValue, double.MaxValue, int.MaxValue,
                60, true, 40, 12, new[]
                {
                    new ConstructionMaterialLine("steel", 100, 20)
                }, new[]
                {
                    new ConstructionLaborLine("builder", 1, 50)
                });
            var result = new HousingComplianceEngine().Assess(blueprint, Requirements());

            Assert.True(result.IsCompliant);
            Assert.Equal(12, result.MaximumSafeCapacity);
        }

        [Fact]
        public void HousingComplianceRejectsMissingWelfareRequirements()
        {
            var blueprint = Blueprint(ventilation: 20, dryBedding: false, shade: 10);
            var result = new HousingComplianceEngine().Assess(blueprint, Requirements());

            Assert.False(result.IsCompliant);
            Assert.Contains(result.Issues, x => x.Contains("Ventilation"));
            Assert.Contains(result.Issues, x => x.Contains("bedding"));
            Assert.Contains(result.Issues, x => x.Contains("Shade"));
        }

        [Fact]
        public void ConstructionEstimateIncludesMaterialsLaborComplexityAndDesignFee()
        {
            var estimate = new BuildingCostEstimator().Estimate(Blueprint());

            Assert.Equal(2500m, estimate.MaterialCost);
            Assert.Equal(500m, estimate.LaborCost);
            Assert.Equal(600m, estimate.ComplexitySurcharge);
            Assert.Equal(500m, estimate.DesignFee);
            Assert.Equal(4100m, estimate.TotalCost);
        }

        [Fact]
        public void BuildingConstructionChargesFarmLedgerOnlyAfterCompliancePasses()
        {
            var ledger = new FarmFinanceLedger("IDR", 10000m, default);
            var service = new BuildingConstructionService();

            var facility = service.Build(Blueprint(ConstructionMode.ModifiedTemplate),
                Requirements(), ledger, new SimulationTime(24), "build-cattle-barn-001");

            Assert.Equal(4100m, facility.Cost.TotalCost);
            Assert.Equal(10, facility.MaximumSafeCapacity);
            Assert.Equal(ConstructionMode.ModifiedTemplate, facility.Blueprint.Mode);
            Assert.Equal(new SimulationTime(24), facility.BuiltAt);
            Assert.Equal(5900m, ledger.Balance);
            Assert.Equal(FinanceTransactionType.Construction, ledger.Transactions[1].Type);

            var invalid = Blueprint(ConstructionMode.Freeform, ventilation: 10);
            Assert.Throws<InvalidOperationException>(() => service.Build(invalid,
                Requirements(), ledger, new SimulationTime(48), "build-cattle-barn-002"));
            Assert.Equal(5900m, ledger.Balance);
        }


        [Fact]
        public void HousingThresholdsCannotBeRegisteredWithoutEvidenceAndPopulationScope()
        {
            Assert.Throws<ArgumentException>(() => new HousingRequirementProfile(
                "cattle", 10, 50, 1, 50, true, 30,
                " ", "https://example.org/housing-standard", "Test University",
                "Test cattle population", BiologicalEvidenceGrade.Preliminary));
            Assert.Throws<ArgumentException>(() => new HousingRequirementProfile(
                "cattle", 10, 50, 1, 50, true, 30,
                "Test standard", "not-a-url", "Test University",
                "Test cattle population", BiologicalEvidenceGrade.Preliminary));
        }

        [Fact]
        public void DefaultTemplateCatalogueStoresOnlyDefaultBlueprints()
        {
            var catalog = new BuildingTemplateCatalog();
            var template = Blueprint(ConstructionMode.DefaultTemplate);
            catalog.Register(template);

            Assert.True(catalog.TryGet("cattle", "Cattle Barn", out var found));
            Assert.Equal(template.BlueprintId, found.BlueprintId);
            Assert.Throws<ArgumentException>(() => catalog.Register(Blueprint(ConstructionMode.Freeform)));
        }
    }
}