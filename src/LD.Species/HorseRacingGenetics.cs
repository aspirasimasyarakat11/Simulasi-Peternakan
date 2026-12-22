using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum ThoroughbredDistanceAptitude
    {
        Unknown = 0,
        Sprint = 1,
        MiddleDistance = 2,
        Stamina = 3,
        NotApplicable = 4
    }

    public sealed class ThoroughbredGeneticDistanceAssessment
    {
        public AnimalId AnimalId { get; }
        public ThoroughbredDistanceAptitude Aptitude { get; }
        public string MstnGenotype { get; }
        public bool IsGeneticTestResult { get; }

        internal ThoroughbredGeneticDistanceAssessment(AnimalId animalId,
            ThoroughbredDistanceAptitude aptitude, string genotype, bool isTestResult)
        {
            AnimalId = animalId;
            Aptitude = aptitude;
            MstnGenotype = genotype;
            IsGeneticTestResult = isTestResult;
        }
    }

    /// <summary>
    /// Interprets the published MSTN C/T marker for Thoroughbred distance aptitude only.
    /// It does not predict race wins, raw speed, or apply to other horse breeds.
    /// </summary>
    public sealed class ThoroughbredRacingGeneticsAssessor
    {
        public ThoroughbredGeneticDistanceAssessment Assess(AnimalIdentity horse,
            GenotypeProfile genotype, bool genotypeIsLaboratoryTested)
        {
            if (horse == null) throw new ArgumentNullException(nameof(horse));
            if (horse.SpeciesCode != "horse")
                throw new InvalidOperationException("Racing genetics assessment requires a horse.");
            if (!string.Equals(horse.BreedId, "Thoroughbred", StringComparison.OrdinalIgnoreCase))
                return new ThoroughbredGeneticDistanceAssessment(horse.Id,
                    ThoroughbredDistanceAptitude.NotApplicable, null, genotypeIsLaboratoryTested);
            if (genotype == null)
                return new ThoroughbredGeneticDistanceAssessment(horse.Id,
                    ThoroughbredDistanceAptitude.Unknown, null, false);
            if (genotype.AnimalId != horse.Id || genotype.SpeciesCode != "horse")
                throw new InvalidOperationException("Horse genotype must belong to the assessed Thoroughbred.");
            if (!genotype.Loci.ContainsKey("MSTN_g.66493737C_T"))
                return new ThoroughbredGeneticDistanceAssessment(horse.Id,
                    ThoroughbredDistanceAptitude.Unknown, null, genotypeIsLaboratoryTested);

            var locus = genotype.GetLocus("MSTN_g.66493737C_T");
            bool maternalC = locus.MaternalAllele == "C";
            bool paternalC = locus.PaternalAllele == "C";
            bool maternalT = locus.MaternalAllele == "T";
            bool paternalT = locus.PaternalAllele == "T";
            if (!(maternalC || maternalT) || !(paternalC || paternalT))
                throw new InvalidOperationException("MSTN marker alleles must be C or T.");

            var aptitude = maternalC && paternalC
                ? ThoroughbredDistanceAptitude.Sprint
                : maternalT && paternalT
                    ? ThoroughbredDistanceAptitude.Stamina
                    : ThoroughbredDistanceAptitude.MiddleDistance;

            return new ThoroughbredGeneticDistanceAssessment(horse.Id, aptitude,
                locus.MaternalAllele + "/" + locus.PaternalAllele, genotypeIsLaboratoryTested);
        }
    }

    public static class HorseReproductionProfileFactory
    {
        public static ReproductionProfile CreateGestation(long minimumFemaleAgeHours,
            long minimumMaleAgeHours, long recoveryHours, int offspringMinimum = 1,
            int offspringMaximum = 1)
        {
            var profile = HorseBiologyProfileFactory.Create();
            if (!profile.TryGetParameter("gestation_average_days", out var gestation))
                throw new InvalidOperationException("Horse gestation reference is missing.");
            long hours = checked((long)Math.Round(gestation.Value * 24d, MidpointRounding.AwayFromZero));
            return new ReproductionProfile("horse", ReproductiveCycleType.Gestation,
                minimumFemaleAgeHours, minimumMaleAgeHours, hours, recoveryHours,
                offspringMinimum, offspringMaximum);
        }
    }
}