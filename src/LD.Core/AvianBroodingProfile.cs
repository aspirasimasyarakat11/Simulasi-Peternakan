using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    public sealed class AvianBroodingTemperatureTarget
    {
        public double MinimumCelsius { get; }
        public double MaximumCelsius { get; }
        internal AvianBroodingTemperatureTarget(double minimum, double maximum)
        {
            MinimumCelsius = minimum;
            MaximumCelsius = maximum;
        }
    }

    /// <summary>Evidence-backed brooder guidance scoped to a species and production purpose.</summary>
    public sealed class AvianBroodingProfile
    {
        public string ProfileCode { get; }
        public string SpeciesCode { get; }
        public string PurposeCode { get; }
        public double InitialTemperatureMinC { get; }
        public double InitialTemperatureMaxC { get; }
        public double WeeklyTemperatureDropC { get; }
        public double AmbientTargetTemperatureC { get; }
        public long SupplementalHeatUntilDays { get; }
        public double TemperatureToleranceC { get; }
        public IReadOnlyList<AvianBroodingFeedPhase> FeedPhases { get; }
        public string TemperatureSourceTitle { get; }
        public string TemperatureSourceUri { get; }
        public string TemperatureSourcePublisher { get; }

        public AvianBroodingProfile(string profileCode, string speciesCode, string purposeCode,
            double initialTemperatureMinC, double initialTemperatureMaxC,
            double weeklyTemperatureDropC, double ambientTargetTemperatureC,
            long supplementalHeatUntilDays, double temperatureToleranceC,
            IEnumerable<AvianBroodingFeedPhase> feedPhases,
            string temperatureSourceTitle, string temperatureSourceUri,
            string temperatureSourcePublisher)
        {
            if (string.IsNullOrWhiteSpace(profileCode)) throw new ArgumentException("Profile code is required.", nameof(profileCode));
            if (speciesCode != "chicken" && speciesCode != "duck") throw new ArgumentException("Avian brooding supports chicken and duck only.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(purposeCode)) throw new ArgumentException("Purpose code is required.", nameof(purposeCode));
            ValidateTemperature(initialTemperatureMinC, nameof(initialTemperatureMinC));
            ValidateTemperature(initialTemperatureMaxC, nameof(initialTemperatureMaxC));
            ValidateTemperature(ambientTargetTemperatureC, nameof(ambientTargetTemperatureC));
            if (initialTemperatureMinC > initialTemperatureMaxC ||
                ambientTargetTemperatureC > initialTemperatureMaxC)
                throw new ArgumentOutOfRangeException(nameof(initialTemperatureMinC));
            if (double.IsNaN(weeklyTemperatureDropC) || double.IsInfinity(weeklyTemperatureDropC) || weeklyTemperatureDropC < 0)
                throw new ArgumentOutOfRangeException(nameof(weeklyTemperatureDropC));
            if (supplementalHeatUntilDays < 1) throw new ArgumentOutOfRangeException(nameof(supplementalHeatUntilDays));
            if (double.IsNaN(temperatureToleranceC) || double.IsInfinity(temperatureToleranceC) ||
                temperatureToleranceC < 0 || temperatureToleranceC > 10)
                throw new ArgumentOutOfRangeException(nameof(temperatureToleranceC));
            var suppliedPhases = (feedPhases ?? throw new ArgumentNullException(nameof(feedPhases))).ToArray();
            if (suppliedPhases.Length == 0 || suppliedPhases.Any(x => x == null))
                throw new ArgumentException("At least one valid feed phase is required.", nameof(feedPhases));
            var phases = suppliedPhases.OrderBy(x => x.StartAgeDays).ToArray();
            for (int i = 1; i < phases.Length; i++)
                if (phases[i].StartAgeDays < phases[i - 1].EndAgeDaysExclusive)
                    throw new ArgumentException("Feed phase age ranges cannot overlap.", nameof(feedPhases));
            if (string.IsNullOrWhiteSpace(temperatureSourceTitle) ||
                string.IsNullOrWhiteSpace(temperatureSourcePublisher) ||
                !Uri.TryCreate(temperatureSourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A named HTTP(S) temperature evidence source is required.", nameof(temperatureSourceUri));

            ProfileCode = profileCode.Trim();
            SpeciesCode = speciesCode;
            PurposeCode = purposeCode.Trim().ToLowerInvariant();
            InitialTemperatureMinC = initialTemperatureMinC;
            InitialTemperatureMaxC = initialTemperatureMaxC;
            WeeklyTemperatureDropC = weeklyTemperatureDropC;
            AmbientTargetTemperatureC = ambientTargetTemperatureC;
            SupplementalHeatUntilDays = supplementalHeatUntilDays;
            TemperatureToleranceC = temperatureToleranceC;
            FeedPhases = Array.AsReadOnly(phases);
            TemperatureSourceTitle = temperatureSourceTitle.Trim();
            TemperatureSourceUri = uri.AbsoluteUri;
            TemperatureSourcePublisher = temperatureSourcePublisher.Trim();
        }

        public AvianBroodingTemperatureTarget GetTemperatureTarget(long ageDays)
        {
            if (ageDays < 0) throw new ArgumentOutOfRangeException(nameof(ageDays));
            if (ageDays >= SupplementalHeatUntilDays)
                return new AvianBroodingTemperatureTarget(AmbientTargetTemperatureC, AmbientTargetTemperatureC);

            double weeklyDrop = Math.Floor(ageDays / 7d) * WeeklyTemperatureDropC;
            double minimum = Math.Max(AmbientTargetTemperatureC, InitialTemperatureMinC - weeklyDrop);
            double maximum = Math.Max(AmbientTargetTemperatureC, InitialTemperatureMaxC - weeklyDrop);
            return new AvianBroodingTemperatureTarget(minimum, Math.Max(minimum, maximum));
        }

        public AvianBroodingFeedPhase GetFeedPhase(long ageDays)
        {
            if (ageDays < 0) throw new ArgumentOutOfRangeException(nameof(ageDays));
            return FeedPhases.FirstOrDefault(x => x.IncludesAge(ageDays));
        }

        private static void ValidateTemperature(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < -10 || value > 60)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}