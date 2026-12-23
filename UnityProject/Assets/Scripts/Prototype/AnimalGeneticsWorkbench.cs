using System;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Records a user-provided genotype for a selected animal. Locus/allele names
    /// are stored for inheritance only; no biological trait effects are inferred
    /// until a species-specific, evidence-backed marker assessor exists.
    /// </summary>
    public sealed class AnimalGeneticsWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private const int LocusRowCount = 8;
        private readonly string[] _locusIds = new string[LocusRowCount];
        private readonly string[] _maternalAlleles = new string[LocusRowCount];
        private readonly string[] _paternalAlleles = new string[LocusRowCount];

        private SqliteAnimalRepository _animals;
        private SqliteAnimalGeneticsStore _genetics;
        private PrototypeAnimalSelectionController _selection;
        private AnimalIdentity _identity;
        private GenotypeProfile _existingGenotype;
        private string _selectedId;
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private string _status = "Select an animal to inspect or record its genotype.";
        private Vector2 _scroll;

        public bool IsVisible => _visible;
        public bool IsReady => _ready;

        public void InitializePersistent(SqliteDatabase database,
            PrototypeAnimalSelectionController selection)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _database = database;
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _animals = new SqliteAnimalRepository(database);
            _genetics = new SqliteAnimalGeneticsStore(database);
        }

        public void Toggle()
        {
            _visible = !_visible;
            if (_visible) _ = RefreshAsync();
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_visible) _ = RefreshAsync();
        }

        private void Update()
        {
            if (!_visible || _selection == null) return;
            string selectedId = _selection.SelectedAnimal == null
                ? null : _selection.SelectedAnimal.PersistentAnimalId;
            if (!string.Equals(selectedId, _selectedId, StringComparison.Ordinal))
            {
                _selectedId = selectedId;
                _ = RefreshAsync();
            }
        }

        private async Task RefreshAsync()
        {
            if (_animals == null || _busy) return;
            _ready = false;
            try
            {
                if (_selection == null || _selection.SelectedAnimal == null ||
                    !AnimalId.TryParse(_selection.SelectedAnimal.PersistentAnimalId, out var id))
                {
                    _identity = null;
                    _existingGenotype = null;
                    ClearRows();
                    _status = "Select a registered animal in the farm scene.";
                    return;
                }

                _identity = await _animals.GetAsync(id);
                if (_identity == null)
                    throw new InvalidOperationException("Selected animal identity was not found in the farm database.");
                _existingGenotype = await _genetics.LoadGenotypeAsync(id);
                ClearRows();
                if (_existingGenotype != null)
                {
                    int index = 0;
                    foreach (var locus in _existingGenotype.Loci.Values.OrderBy(x => x.LocusId, StringComparer.Ordinal))
                    {
                        if (index >= LocusRowCount) break;
                        _locusIds[index] = locus.LocusId;
                        _maternalAlleles[index] = locus.MaternalAllele;
                        _paternalAlleles[index] = locus.PaternalAllele;
                        index++;
                    }
                    _status = "Existing genotype loaded: " + _existingGenotype.Loci.Count + " locus/loci. Genotype records are immutable in this prototype." + (_existingGenotype.Loci.Count > LocusRowCount ? " First eight loci shown." : "");
                }
                else
                {
                    _status = "No genotype record exists. Enter the observed or user-provided alleles below.";
                }
            }
            catch (Exception exception)
            {
                _identity = null;
                _existingGenotype = null;
                _status = "Genotype load failed: " + exception.Message;
            }
            finally
            {
                _ready = true;
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 440, 16, 420, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("ANIMAL GENETICS  |  LOCUS RECORD");
            if (GUILayout.Button("Refresh", GUILayout.Width(64))) _ = RefreshAsync();
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll);
            if (!_ready)
            {
                GUILayout.Label("Loading selected animal genotype...");
            }
            else if (_identity == null)
            {
                GUILayout.Label(_status);
            }
            else
            {
                GUILayout.Label("Animal: " + _identity.SpeciesCode.ToUpperInvariant() +
                    " | " + _identity.BreedId + " | " + _identity.Id);
                GUILayout.Label("Sex: " + _identity.Sex + " | Birth time known: " + _identity.BirthTimeKnown);
                GUILayout.Label("Enter up to eight loci. Each row stores the two inherited allele copies.");
                GUILayout.Label("Locus ID / marker name");
                GUILayout.BeginHorizontal();
                GUILayout.Label("Locus", GUILayout.Width(115));
                GUILayout.Label("Maternal", GUILayout.Width(115));
                GUILayout.Label("Paternal", GUILayout.Width(115));
                GUILayout.EndHorizontal();

                GUI.enabled = !_busy && _existingGenotype == null;
                for (int i = 0; i < LocusRowCount; i++)
                {
                    GUILayout.BeginHorizontal();
                    _locusIds[i] = GUILayout.TextField(_locusIds[i] ?? "", GUILayout.Width(115));
                    _maternalAlleles[i] = GUILayout.TextField(_maternalAlleles[i] ?? "", GUILayout.Width(115));
                    _paternalAlleles[i] = GUILayout.TextField(_paternalAlleles[i] ?? "", GUILayout.Width(115));
                    GUILayout.EndHorizontal();
                }
                GUI.enabled = !_busy && _existingGenotype == null;
                if (GUILayout.Button("Save immutable genotype record"))
                    SaveGenotype();
                GUI.enabled = true;

                if (_existingGenotype != null)
                    GUILayout.Label("This record can be inherited by offspring. It is not yet linked to validated species-specific trait effects.");
                else
                    GUILayout.Label("UNVERIFIED USER INPUT: locus and allele names are not checked against a biological marker reference. They affect inheritance only; do not treat them as proven production, health, coat or performance predictors.");
            }
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private async void SaveGenotype()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || _identity == null || _existingGenotype != null) return;
            _busy = true;
            try
            {
                var loci = new System.Collections.Generic.List<LocusGenotype>();
                for (int i = 0; i < LocusRowCount; i++)
                {
                    bool any = !string.IsNullOrWhiteSpace(_locusIds[i]) ||
                        !string.IsNullOrWhiteSpace(_maternalAlleles[i]) ||
                        !string.IsNullOrWhiteSpace(_paternalAlleles[i]);
                    if (!any) continue;
                    if (string.IsNullOrWhiteSpace(_locusIds[i]) ||
                        string.IsNullOrWhiteSpace(_maternalAlleles[i]) ||
                        string.IsNullOrWhiteSpace(_paternalAlleles[i]))
                        throw new ArgumentException("Every used locus row needs a locus ID, maternal allele and paternal allele.");
                    loci.Add(new LocusGenotype(_locusIds[i].Trim(),
                        _maternalAlleles[i].Trim(), _paternalAlleles[i].Trim()));
                }
                if (loci.Count == 0)
                    throw new ArgumentException("Enter at least one locus before saving.");

                var genotype = new GenotypeProfile(_identity.Id, _identity.SpeciesCode, loci);
                await _genetics.SaveGenotypeAsync(genotype);
                _status = "Genotype saved for " + _identity.Id + ". Alleles are stored as unverified user input.";
                _busy = false;
                await RefreshAsync();
            }
            catch (Exception exception)
            {
                _status = "Genotype save failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private void ClearRows()
        {
            for (int i = 0; i < LocusRowCount; i++)
            {
                _locusIds[i] = "";
                _maternalAlleles[i] = "";
                _paternalAlleles[i] = "";
            }
        }
    }
}
