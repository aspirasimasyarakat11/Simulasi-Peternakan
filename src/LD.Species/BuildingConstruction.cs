using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum ConstructionMode
    {
        DefaultTemplate = 0,
        ModifiedTemplate = 1,
        Freeform = 2
    }

    public sealed class ConstructionMaterialLine
    {
        public string MaterialCode { get; }
        public decimal Quantity { get; }
        public decimal UnitCost { get; }
        public decimal TotalCost => checked(Quantity * UnitCost);

        public ConstructionMaterialLine(string materialCode, decimal quantity, decimal unitCost)
        {
            if (string.IsNullOrWhiteSpace(materialCode)) throw new ArgumentException("Material code is required.", nameof(materialCode));
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
            if (unitCost < 0) throw new ArgumentOutOfRangeException(nameof(unitCost));
            MaterialCode = materialCode.Trim().ToLowerInvariant();
            Quantity = quantity;
            UnitCost = unitCost;
        }
    }

    public sealed class ConstructionLaborLine
    {
        public string SkillCode { get; }
        public decimal Hours { get; }
        public decimal HourlyRate { get; }
        public decimal TotalCost => checked(Hours * HourlyRate);

        public ConstructionLaborLine(string skillCode, decimal hours, decimal hourlyRate)
        {
            if (string.IsNullOrWhiteSpace(skillCode)) throw new ArgumentException("Skill code is required.", nameof(skillCode));
            if (hours < 0 || hourlyRate < 0) throw new ArgumentOutOfRangeException(nameof(hours));
            SkillCode = skillCode.Trim().ToLowerInvariant();
            Hours = hours;
            HourlyRate = hourlyRate;
        }
    }

    public sealed class BuildingBlueprint
    {
        private readonly ConstructionMaterialLine[] _materials;
        private readonly ConstructionLaborLine[] _labor;
        public Guid BlueprintId { get; }
        public string Name { get; }
        public string SpeciesCode { get; }
        public ConstructionMode Mode { get; }
        public double UsableFloorAreaM2 { get; }
        public double FeederLengthCm { get; }
        public int WaterAccessPoints { get; }
        public double VentilationScore { get; }
        public bool HasDryBedding { get; }
        public double ShadePercent { get; }
        public int DesignCapacityLimit { get; }
        public decimal ComplexitySurchargeRate { get; }
        public decimal DesignFee { get; }
        public IReadOnlyList<ConstructionMaterialLine> Materials => Array.AsReadOnly(_materials);
        public IReadOnlyList<ConstructionLaborLine> Labor => Array.AsReadOnly(_labor);

        public BuildingBlueprint(Guid blueprintId, string name, string speciesCode,
            ConstructionMode mode, double usableFloorAreaM2, double feederLengthCm,
            int waterAccessPoints, double ventilationScore, bool hasDryBedding,
            double shadePercent, int designCapacityLimit,
            IEnumerable<ConstructionMaterialLine> materials,
            IEnumerable<ConstructionLaborLine> labor,
            decimal complexitySurchargeRate = 0, decimal designFee = 0)
        {
            if (blueprintId == Guid.Empty) throw new ArgumentException("Blueprint ID is required.", nameof(blueprintId));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Blueprint name is required.", nameof(name));
            if (!SpeciesCodeRules.IsPlayable(speciesCode)) throw new ArgumentException("Playable species code is required.", nameof(speciesCode));
            if (!Enum.IsDefined(typeof(ConstructionMode), mode)) throw new ArgumentOutOfRangeException(nameof(mode));
            ValidateFiniteNonNegative(usableFloorAreaM2, nameof(usableFloorAreaM2));
            ValidateFiniteNonNegative(feederLengthCm, nameof(feederLengthCm));
            ValidateFiniteRange(ventilationScore, 0, 100, nameof(ventilationScore));
            ValidateFiniteRange(shadePercent, 0, 100, nameof(shadePercent));
            if (waterAccessPoints < 0 || designCapacityLimit < 1)
                throw new ArgumentOutOfRangeException(nameof(waterAccessPoints));
            if (materials == null) throw new ArgumentNullException(nameof(materials));
            if (labor == null) throw new ArgumentNullException(nameof(labor));
            if (complexitySurchargeRate < 0)
                throw new ArgumentOutOfRangeException(nameof(complexitySurchargeRate));
            if (designFee < 0) throw new ArgumentOutOfRangeException(nameof(designFee));

            _materials = materials.ToArray();
            _labor = labor.ToArray();
            if (_materials.Any(x => x == null) || _labor.Any(x => x == null))
                throw new ArgumentException("Material and labor lines cannot contain null.");

            BlueprintId = blueprintId;
            Name = name.Trim();
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            Mode = mode;
            UsableFloorAreaM2 = usableFloorAreaM2;
            FeederLengthCm = feederLengthCm;
            WaterAccessPoints = waterAccessPoints;
            VentilationScore = ventilationScore;
            HasDryBedding = hasDryBedding;
            ShadePercent = shadePercent;
            DesignCapacityLimit = designCapacityLimit;
            ComplexitySurchargeRate = complexitySurchargeRate;
            DesignFee = designFee;
        }

        private static void ValidateFiniteNonNegative(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }

        private static void ValidateFiniteRange(double value, double min, double max, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < min || value > max)
                throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class HousingRequirementProfile
    {
        public string SpeciesCode { get; }
        public double MinimumUsableFloorAreaM2PerAnimal { get; }
        public double MinimumFeederLengthCmPerAnimal { get; }
        public int MinimumWaterAccessPointsPerAnimal { get; }
        public double MinimumVentilationScore { get; }
        public bool RequiresDryBedding { get; }
        public double MinimumShadePercent { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationOrBreedScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }

        public HousingRequirementProfile(string speciesCode, double minimumAreaM2,
            double minimumFeederCm, int minimumWaterPoints, double minimumVentilationScore,
            bool requiresDryBedding, double minimumShadePercent, string sourceTitle,
            string sourceUri, string sourcePublisher, string populationOrBreedScope,
            BiologicalEvidenceGrade evidenceGrade)
        {
            if (!SpeciesCodeRules.IsPlayable(speciesCode)) throw new ArgumentException("Playable species code is required.", nameof(speciesCode));
            if (double.IsNaN(minimumAreaM2) || double.IsInfinity(minimumAreaM2) || minimumAreaM2 <= 0)
                throw new ArgumentOutOfRangeException(nameof(minimumAreaM2));
            if (double.IsNaN(minimumFeederCm) || double.IsInfinity(minimumFeederCm) || minimumFeederCm < 0)
                throw new ArgumentOutOfRangeException(nameof(minimumFeederCm));
            if (minimumWaterPoints < 0) throw new ArgumentOutOfRangeException(nameof(minimumWaterPoints));
            if (double.IsNaN(minimumVentilationScore) || double.IsInfinity(minimumVentilationScore) ||
                minimumVentilationScore < 0 || minimumVentilationScore > 100)
                throw new ArgumentOutOfRangeException(nameof(minimumVentilationScore));
            if (double.IsNaN(minimumShadePercent) || double.IsInfinity(minimumShadePercent) ||
                minimumShadePercent < 0 || minimumShadePercent > 100)
                throw new ArgumentOutOfRangeException(nameof(minimumShadePercent));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                string.IsNullOrWhiteSpace(populationOrBreedScope))
                throw new ArgumentException("Housing requirement provenance and population scope are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var source) ||
                (source.Scheme != Uri.UriSchemeHttp && source.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            MinimumUsableFloorAreaM2PerAnimal = minimumAreaM2;
            MinimumFeederLengthCmPerAnimal = minimumFeederCm;
            MinimumWaterAccessPointsPerAnimal = minimumWaterPoints;
            MinimumVentilationScore = minimumVentilationScore;
            RequiresDryBedding = requiresDryBedding;
            MinimumShadePercent = minimumShadePercent;
            SourceTitle = sourceTitle.Trim();
            SourceUri = source.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            PopulationOrBreedScope = populationOrBreedScope.Trim();
            EvidenceGrade = evidenceGrade;
        }
    }

    public sealed class HousingComplianceAssessment
    {
        public bool IsCompliant { get; }
        public int MaximumSafeCapacity { get; }
        public IReadOnlyList<string> Issues { get; }

        internal HousingComplianceAssessment(bool compliant, int capacity, IEnumerable<string> issues)
        {
            IsCompliant = compliant;
            MaximumSafeCapacity = capacity;
            Issues = issues.ToArray();
        }
    }

    public sealed class HousingComplianceEngine
    {
        public HousingComplianceAssessment Assess(BuildingBlueprint blueprint,
            HousingRequirementProfile requirements)
        {
            if (blueprint == null) throw new ArgumentNullException(nameof(blueprint));
            if (requirements == null) throw new ArgumentNullException(nameof(requirements));
            if (blueprint.SpeciesCode != requirements.SpeciesCode)
                throw new InvalidOperationException("Blueprint and housing requirement species must match.");

            var issues = new List<string>();
            int byArea = CapacityFrom(blueprint.UsableFloorAreaM2,
                requirements.MinimumUsableFloorAreaM2PerAnimal, blueprint.DesignCapacityLimit);
            int byFeeder = CapacityFrom(blueprint.FeederLengthCm,
                requirements.MinimumFeederLengthCmPerAnimal, blueprint.DesignCapacityLimit);
            int byWater = requirements.MinimumWaterAccessPointsPerAnimal <= 0
                ? blueprint.DesignCapacityLimit
                : Math.Min(blueprint.DesignCapacityLimit,
                    blueprint.WaterAccessPoints / requirements.MinimumWaterAccessPointsPerAnimal);
            int capacity = Math.Min(blueprint.DesignCapacityLimit, Math.Min(byArea, Math.Min(byFeeder, byWater)));

            if (blueprint.VentilationScore < requirements.MinimumVentilationScore)
                issues.Add("Ventilation is below the species requirement.");
            if (requirements.RequiresDryBedding && !blueprint.HasDryBedding)
                issues.Add("Dry bedding is required.");
            if (blueprint.ShadePercent < requirements.MinimumShadePercent)
                issues.Add("Shade coverage is below the species requirement.");
            if (capacity < 1) issues.Add("The blueprint cannot safely house even one animal.");

            return new HousingComplianceAssessment(issues.Count == 0, Math.Max(0, capacity), issues);
        }

        private static int CapacityFrom(double available, double perAnimal, int designLimit)
        {
            if (perAnimal <= 0) return designLimit;
            double capacity = Math.Floor(available / perAnimal);
            if (capacity <= 0) return 0;
            if (capacity >= designLimit) return designLimit;
            return (int)capacity;
        }
    }

    public sealed class BuildingCostEstimate
    {
        public decimal MaterialCost { get; }
        public decimal LaborCost { get; }
        public decimal ComplexitySurcharge { get; }
        public decimal DesignFee { get; }
        public decimal TotalCost { get; }

        internal BuildingCostEstimate(decimal materials, decimal labor,
            decimal surcharge, decimal designFee)
        {
            MaterialCost = materials;
            LaborCost = labor;
            ComplexitySurcharge = surcharge;
            DesignFee = designFee;
            TotalCost = checked(checked(materials + labor) + checked(surcharge + designFee));
        }
    }

    public sealed class BuildingCostEstimator
    {
        public BuildingCostEstimate Estimate(BuildingBlueprint blueprint)
        {
            if (blueprint == null) throw new ArgumentNullException(nameof(blueprint));
            decimal materials = blueprint.Materials.Sum(x => x.TotalCost);
            decimal labor = blueprint.Labor.Sum(x => x.TotalCost);
            decimal surcharge = decimal.Round((materials + labor) * blueprint.ComplexitySurchargeRate,
                2, MidpointRounding.AwayFromZero);
            var estimate = new BuildingCostEstimate(materials, labor, surcharge, blueprint.DesignFee);
            if (estimate.TotalCost <= 0)
                throw new InvalidOperationException("A building must have a positive construction cost.");
            return estimate;
        }
    }

    public sealed class BuildingTemplateCatalog
    {
        private readonly Dictionary<string, BuildingBlueprint> _templates =
            new Dictionary<string, BuildingBlueprint>(StringComparer.OrdinalIgnoreCase);

        public void Register(BuildingBlueprint template)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            if (template.Mode != ConstructionMode.DefaultTemplate)
                throw new ArgumentException("Only default templates can be registered in the template catalogue.", nameof(template));
            if (_templates.ContainsKey(template.SpeciesCode + ":" + template.Name))
                throw new InvalidOperationException("A default template with this species and name already exists.");
            _templates.Add(template.SpeciesCode + ":" + template.Name, template);
        }

        public bool TryGet(string speciesCode, string name, out BuildingBlueprint template)
        {
            if (string.IsNullOrWhiteSpace(speciesCode) || string.IsNullOrWhiteSpace(name))
            {
                template = null;
                return false;
            }
            return _templates.TryGetValue(speciesCode.Trim() + ":" + name.Trim(), out template);
        }
    }

    public sealed class ConstructedFacility
    {
        public BuildingBlueprint Blueprint { get; }
        public SimulationTime BuiltAt { get; }
        public int MaximumSafeCapacity { get; }
        public BuildingCostEstimate Cost { get; }

        internal ConstructedFacility(BuildingBlueprint blueprint, SimulationTime builtAt,
            int maximumSafeCapacity, BuildingCostEstimate cost)
        {
            Blueprint = blueprint;
            BuiltAt = builtAt;
            MaximumSafeCapacity = maximumSafeCapacity;
            Cost = cost;
        }
    }

    public sealed class BuildingConstructionService
    {
        private readonly HousingComplianceEngine _compliance = new HousingComplianceEngine();
        private readonly BuildingCostEstimator _costs = new BuildingCostEstimator();

        public ConstructedFacility Build(BuildingBlueprint blueprint,
            HousingRequirementProfile requirements, FarmFinanceLedger farmLedger,
            SimulationTime builtAt, string referenceCode)
        {
            if (blueprint == null) throw new ArgumentNullException(nameof(blueprint));
            if (requirements == null) throw new ArgumentNullException(nameof(requirements));
            if (farmLedger == null) throw new ArgumentNullException(nameof(farmLedger));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Construction reference code is required.", nameof(referenceCode));

            var assessment = _compliance.Assess(blueprint, requirements);
            if (!assessment.IsCompliant)
                throw new InvalidOperationException("Blueprint does not meet species housing requirements: " +
                    string.Join(" ", assessment.Issues));
            var estimate = _costs.Estimate(blueprint);
            farmLedger.Spend(builtAt, FinanceTransactionType.Construction,
                estimate.TotalCost, "Build " + blueprint.Name + " (" + blueprint.Mode + ")",
                referenceCode);
            return new ConstructedFacility(blueprint, builtAt,
                assessment.MaximumSafeCapacity, estimate);
        }
    }
}