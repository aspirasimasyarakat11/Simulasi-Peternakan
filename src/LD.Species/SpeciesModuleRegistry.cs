using System;
using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>Explicit registry; exactly the seven approved playable species are recognized.</summary>
    public sealed class SpeciesModuleRegistry
    {
        private readonly Dictionary<string, ISpeciesModule> _modules =
            new Dictionary<string, ISpeciesModule>(StringComparer.OrdinalIgnoreCase);

        public void Register(ISpeciesModule module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            if (string.IsNullOrWhiteSpace(module.SpeciesCode))
                throw new ArgumentException("Species module must declare a species code.", nameof(module));
            if (module.ModuleVersion < 1)
                throw new ArgumentException("Species module version must be positive.", nameof(module));

            string code = module.SpeciesCode.Trim().ToLowerInvariant();
            if (!IsPlayableCode(code))
                throw new InvalidOperationException($"Species '{code}' is not in the approved playable scope.");
            if (_modules.ContainsKey(code))
                throw new InvalidOperationException($"Species module '{code}' is already registered.");

            _modules.Add(code, module);
        }

        public bool TryGet(string speciesCode, out ISpeciesModule module)
        {
            if (string.IsNullOrWhiteSpace(speciesCode))
            {
                module = null;
                return false;
            }
            return _modules.TryGetValue(speciesCode.Trim(), out module);
        }

        public IReadOnlyCollection<string> RegisteredSpeciesCodes => _modules.Keys;

        private static bool IsPlayableCode(string code)
        {
            switch (code)
            {
                case "cattle": case "chicken": case "goat": case "sheep":
                case "pig": case "duck": case "horse": return true;
                default: return false;
            }
        }
    }
}
