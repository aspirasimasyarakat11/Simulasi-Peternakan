namespace LivestockDynasty.Species
{
    /// <summary>Combines separately scoped beef and dairy references into the cattle registry entry.</summary>
    public static class CattleBiologyProfileFactory
    {
        public static SpeciesBiologyProfile Create()
        {
            var combined = new SpeciesBiologyProfile("cattle", 2,
                "combined-beef-and-dairy-reference-seeds-needs-breed-system-validation");
            CopyParameters(CattleBeefBiologyProfileFactory.Create(), combined);
            CopyParameters(CattleDairyBiologyProfileFactory.Create(), combined);
            return combined;
        }

        private static void CopyParameters(SpeciesBiologyProfile source, SpeciesBiologyProfile target)
        {
            foreach (string code in source.ParameterCodes)
            {
                if (!source.TryGetParameter(code, out var parameter)) continue;
                target.AddParameter(new SpeciesBiologyParameter(parameter.ParameterCode,
                    parameter.Value, parameter.UnitCode, parameter.SourceTitle,
                    parameter.SourceUri, parameter.Publisher, parameter.EvidenceGrade,
                    parameter.PopulationOrBreedScope, parameter.Notes));
            }
        }
    }
}