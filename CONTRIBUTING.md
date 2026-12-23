# Help improve EastGuard

Found a warning that looks wrong? A small example helps us decide whether to change a check,
clarify the standard or explain a limitation.

## Where to start

- For a missing or unexpected diagnostic, [open an EastGuard issue](https://github.com/East-Garden/EastGuard/issues/new).
  Include your EastGuard version, where you ran it, the rule or diagnostic ID and a minimal C# example.
  Describe what happened and what you expected. Use synthetic data and remove private paths and customer details.
- For a change to the rule itself, [propose it in the standard](https://github.com/East-Garden/ReadableCodeStandard/issues/new).
  Quote the rule ID, suggest wording and show a case where it would make a difference.
  Link related issues in both projects so reviewers can follow the decision.

## Send a pull request

Documentation fixes, test cases and reviews are welcome. Write in English and keep each pull request
focused on one change. Follow the [Git workflow](AGENTS.md#git-workflow).

For a [new or revised check](docs/Architecture.md#adding-a-check), include a case that should
trigger the diagnostic and one that should pass. Preserve released diagnostic IDs. Follow the
[verification guide](docs/Development.md#build-and-verify) and report the results and any skipped checks.

## Contribution terms

You keep your copyright. By submitting a contribution for inclusion, you offer it under the
[EastGuard Community License 1.0](LICENSE). Only submit work you have the right to license
on these terms.

Submitting a pull request gives East Garden no additional commercial rights. If a commercial
agreement needs rights beyond this license, East Garden must obtain separate permission
from each affected contributor or other rights holder.
