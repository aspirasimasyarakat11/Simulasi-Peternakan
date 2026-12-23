# Animal genetics workbench

## Player workflow

1. Select a registered animal in the farm scene.
2. Open **Animal genetics**.
3. Enter up to eight locus IDs and the maternal/paternal allele copies for each locus.
4. Save the genotype record. The record is immutable in the current prototype.

## What the record means

- The workbench stores two allele copies per locus and associates them with a permanent animal ID and species code.
- The entries are user-provided and unverified. Locus names and allele values are not checked against a validated species-specific marker database.
- These records can be passed through the existing inheritance engine when a mammalian birth is delivered or when an avian hatchling is created.
- No appearance, production, health, fertility, growth or performance effect is inferred from a locus until an evidence-backed species-specific marker assessor is implemented.
- Source title/URL and laboratory verification are not yet captured by this prototype workbench. Do not present manual entries as lab-confirmed or scientifically validated.

## Mammalian delivery dependency

The atomic mammalian birth store currently requires persisted genotype records for both dam and sire. If either parent has no genotype record, delivery is blocked rather than silently inventing alleles. The player-facing mammalian delivery UI remains a separate upcoming step.

## Limitations

- The prototype supports up to eight loci in the entry panel; the persistence model can store more loci.
- Genotype records are immutable; audited correction/versioning is not yet implemented.
- Cross-breed inheritance can be represented only when the selected offspring breed/line exists in the sourced breed catalogue.
