using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Reviewed operating envelope for one species/strain and incubator type.
    /// Values are configuration, not universal biological constants.
    /// Relative humidity is kept distinct from wet-bulb humidity.
    /// </summary>
    public sealed class AvianIncubationProfile
    {
        public string ProfileCode { get; }
        public string SpeciesCode { get; }
        public string BreedOrLine { get; }
        public int IncubationDays { get; }
        public double SettingMinTemperatureC { get; }
        public double SettingMaxTemperatureC { get; }
        public double SettingMinRelativeHumidity { get; }
        public double SettingMaxRelativeHumidity { get; }
        public double LockdownMinTemperatureC { get; }
        public double LockdownMaxTemperatureC { get; }
        public double? LockdownMinRelativeHumidity { get; }
        public double? LockdownMaxRelativeHumidity { get; }
        public int MinimumTurnsPerDay { get; }
        public int MaximumTurnsPerDay { get; }
        public int StopTurningOnDay { get; }
        public int LockdownStartsOnDay { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }

        public AvianIncubationProfile(string profileCode, string speciesCode, string breedOrLine,
            int incubationDays, double settingMinTemperatureC, double settingMaxTemperatureC,
            double settingMinRelativeHumidity, double settingMaxRelativeHumidity,
            double lockdownMinTemperatureC, double lockdownMaxTemperatureC,
            double? lockdownMinRelativeHumidity, double? lockdownMaxRelativeHumidity,
            int minimumTurnsPerDay, int maximumTurnsPerDay, int stopTurningOnDay,
            int lockdownStartsOnDay, string sourceTitle, string sourceUri, string sourcePublisher)
        {
            if (string.IsNullOrWhiteSpace(profileCode)) throw new ArgumentException("Profile code is required.", nameof(profileCode));
            if (speciesCode != "chicken" && speciesCode != "duck") throw new ArgumentException("Only chicken and duck profiles are supported.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedOrLine)) throw new ArgumentException("Breed or line scope is required.", nameof(breedOrLine));
            if (incubationDays < 1) throw new ArgumentOutOfRangeException(nameof(incubationDays));
            ValidateRange(settingMinTemperatureC, settingMaxTemperatureC, 30, 42, nameof(settingMinTemperatureC));
            ValidateRange(lockdownMinTemperatureC, lockdownMaxTemperatureC, 30, 42, nameof(lockdownMinTemperatureC));
            ValidateRange(settingMinRelativeHumidity, settingMaxRelativeHumidity, 0, 100, nameof(settingMinRelativeHumidity));
            if (lockdownMinRelativeHumidity.HasValue != lockdownMaxRelativeHumidity.HasValue) throw new ArgumentException("Both lockdown humidity bounds must be supplied together.");
            if (lockdownMinRelativeHumidity.HasValue) ValidateRange(lockdownMinRelativeHumidity.Value, lockdownMaxRelativeHumidity.Value, 0, 100, nameof(lockdownMinRelativeHumidity));
            if (minimumTurnsPerDay < 0 || maximumTurnsPerDay < minimumTurnsPerDay) throw new ArgumentOutOfRangeException(nameof(minimumTurnsPerDay));
            if (stopTurningOnDay < 1 || stopTurningOnDay > incubationDays) throw new ArgumentOutOfRangeException(nameof(stopTurningOnDay));
            if (lockdownStartsOnDay < 1 || lockdownStartsOnDay > incubationDays) throw new ArgumentOutOfRangeException(nameof(lockdownStartsOnDay));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                !Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A named HTTP(S) evidence source and publisher are required.", nameof(sourceUri));

            ProfileCode = profileCode.Trim();
            SpeciesCode = speciesCode;
            BreedOrLine = breedOrLine.Trim();
            IncubationDays = incubationDays;
            SettingMinTemperatureC = settingMinTemperatureC;
            SettingMaxTemperatureC = settingMaxTemperatureC;
            SettingMinRelativeHumidity = settingMinRelativeHumidity;
            SettingMaxRelativeHumidity = settingMaxRelativeHumidity;
            LockdownMinTemperatureC = lockdownMinTemperatureC;
            LockdownMaxTemperatureC = lockdownMaxTemperatureC;
            LockdownMinRelativeHumidity = lockdownMinRelativeHumidity;
            LockdownMaxRelativeHumidity = lockdownMaxRelativeHumidity;
            MinimumTurnsPerDay = minimumTurnsPerDay;
            MaximumTurnsPerDay = maximumTurnsPerDay;
            StopTurningOnDay = stopTurningOnDay;
            LockdownStartsOnDay = lockdownStartsOnDay;
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
        }

        public IncubationStage GetStage(int incubationDay)
        {
            if (incubationDay < 1) throw new ArgumentOutOfRangeException(nameof(incubationDay));
            if (incubationDay > IncubationDays) return IncubationStage.Completed;
            return incubationDay >= LockdownStartsOnDay ? IncubationStage.Lockdown : IncubationStage.Setting;
        }

        public bool ShouldTurnEggs(int incubationDay)
        {
            if (incubationDay < 1) throw new ArgumentOutOfRangeException(nameof(incubationDay));
            return incubationDay < StopTurningOnDay;
        }

        private static void ValidateRange(double min, double max, double absoluteMin, double absoluteMax, string name)
        {
            if (double.IsNaN(min) || double.IsInfinity(min) || double.IsNaN(max) || double.IsInfinity(max) ||
                min < absoluteMin || max > absoluteMax || min > max)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}