using System;
using System.Collections.Generic;
using System.IO;
using LivestockDynasty.Core;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Atomic local save file for the current Unity blockout. This is a prototype
    /// scene snapshot, not the authoritative SQLite farm save format.
    /// </summary>
    public static class UnityPrototypeSaveService
    {
        private const int CurrentSchemaVersion = 3;
        private static readonly HashSet<string> PlayableSpecies = new HashSet<string>(
            new[] { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" },
            StringComparer.OrdinalIgnoreCase);
        private const string SaveFileName = "livestock-dynasty-prototype.json";

        [Serializable]
        public sealed class FarmSnapshot
        {
            public int schemaVersion = CurrentSchemaVersion;
            public float simulationHours;
            public long cash;
            public string saveSlotCreatedAtUtc;
            public AnimalSnapshot[] animals = Array.Empty<AnimalSnapshot>();
            public BuildingSnapshot[] barns = Array.Empty<BuildingSnapshot>();
        }

        [Serializable]
        public sealed class AnimalSnapshot
        {
            public string species;
            public string prototypeId;
            public string persistentAnimalId;
            public string initialSexCode;
            public bool birthTimeKnown;
            public Vector3 position;
            public Quaternion rotation;
            public bool needsAttention;
        }

        [Serializable]
        public sealed class BuildingSnapshot
        {
            public Vector3 position;
            public Quaternion rotation;
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static void Save(FarmSnapshot snapshot)
        {
            Validate(snapshot);
            string destination = SavePath;
            string temporary = destination + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(snapshot, true));
                if (File.Exists(destination))
                    File.Replace(temporary, destination, null);
                else
                    File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        public static FarmSnapshot Load()
        {
            if (!File.Exists(SavePath))
                throw new FileNotFoundException("No prototype farm save exists yet.", SavePath);
            FarmSnapshot snapshot = JsonUtility.FromJson<FarmSnapshot>(File.ReadAllText(SavePath));
            UpgradeLegacySnapshot(snapshot);
            Validate(snapshot);
            return snapshot;
        }

        private static void UpgradeLegacySnapshot(FarmSnapshot snapshot)
        {
            // Schema 2 did not persist sex. Preserve permanent AnimalIds and leave
            // sex explicitly unknown rather than silently reassigning poultry.
            if (snapshot != null && snapshot.schemaVersion == 2)
            {
                snapshot.schemaVersion = CurrentSchemaVersion;
                if (snapshot.animals != null)
                    foreach (AnimalSnapshot animal in snapshot.animals)
                        if (animal != null)
                            animal.initialSexCode = null;
            }
        }

        public static AnimalSex? ParseInitialSex(string sexCode)
        {
            if (string.IsNullOrWhiteSpace(sexCode)) return null;
            if (!Enum.TryParse(sexCode, true, out AnimalSex sex) ||
                !Enum.IsDefined(typeof(AnimalSex), sex))
                throw new InvalidDataException("A saved animal has an invalid sex code.");
            return sex;
        }

        private static void Validate(FarmSnapshot snapshot)
        {
            if (snapshot == null)
                throw new InvalidDataException("Save data is empty or invalid.");
            if (snapshot.schemaVersion != CurrentSchemaVersion)
                throw new InvalidDataException("Unsupported prototype save version.");
            if (float.IsNaN(snapshot.simulationHours) || float.IsInfinity(snapshot.simulationHours) ||
                snapshot.simulationHours < 0)
                throw new InvalidDataException("Saved simulation time is invalid.");
            if (snapshot.cash < 0)
                throw new InvalidDataException("Saved farm cash cannot be negative.");
            if (string.IsNullOrWhiteSpace(snapshot.saveSlotCreatedAtUtc) ||
                !DateTimeOffset.TryParse(snapshot.saveSlotCreatedAtUtc, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out _))
                throw new InvalidDataException("Saved scene snapshot is missing its SQLite slot generation.");
            if (snapshot.animals == null || snapshot.barns == null)
                throw new InvalidDataException("Saved farm collections are missing.");
            var prototypeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var permanentAnimalIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AnimalSnapshot animal in snapshot.animals)
            {
                if (animal == null || string.IsNullOrWhiteSpace(animal.species) ||
                    string.IsNullOrWhiteSpace(animal.prototypeId))
                    throw new InvalidDataException("A saved animal is missing its species or prototype identity.");
                if (!PlayableSpecies.Contains(animal.species.Trim()))
                    throw new InvalidDataException("A saved animal uses an unsupported species code.");
                if (!prototypeIds.Add(animal.prototypeId.Trim()))
                    throw new InvalidDataException("Saved prototype animal IDs must be unique.");
                if (!IsFinite(animal.position) || !IsValidRotation(animal.rotation))
                    throw new InvalidDataException("A saved animal has an invalid transform.");
                ParseInitialSex(animal.initialSexCode);
                if (!string.IsNullOrWhiteSpace(animal.persistentAnimalId))
                {
                    if (!AnimalId.TryParse(animal.persistentAnimalId, out _))
                        throw new InvalidDataException("A saved animal has an invalid permanent AnimalId.");
                    if (!permanentAnimalIds.Add(animal.persistentAnimalId.Trim()))
                        throw new InvalidDataException("A permanent AnimalId cannot be assigned to multiple saved animals.");
                }
                if (animal.birthTimeKnown && string.IsNullOrWhiteSpace(animal.persistentAnimalId))
                    throw new InvalidDataException("A known birth time requires a permanent animal identity.");
            }

            foreach (BuildingSnapshot barn in snapshot.barns)
            {
                if (barn == null || !IsFinite(barn.position) || !IsValidRotation(barn.rotation))
                    throw new InvalidDataException("A saved building has an invalid transform.");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsValidRotation(Quaternion value)
        {
            if (!IsFinite(value.x) || !IsFinite(value.y) ||
                !IsFinite(value.z) || !IsFinite(value.w))
                return false;
            float magnitudeSquared = value.x * value.x + value.y * value.y +
                value.z * value.z + value.w * value.w;
            return IsFinite(magnitudeSquared) && magnitudeSquared > 0.000001f;
        }
    }
}