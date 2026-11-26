# OpenTofu

How this skill and the [Terraform instructions](../../../instructions/terraform.instructions.md)
apply to OpenTofu, and where the two tools diverge. OpenTofu aims to keep Terraform configurations
working, and most run without modification, but the divergence below is real. Check the
documentation for the pinned release rather than assuming parity.

## Choosing The Owning Tool

- Determine the tool from the repository, not the `.tf` extension: CI and Dev Container tooling,
  documented commands, `.tofu` or `.tofutest.hcl` files, an `encryption` block, and the provider
  addresses in `.terraform.lock.hcl` (`registry.opentofu.org/...` for OpenTofu,
  `registry.terraform.io/...` for Terraform).
- One tool owns each root and its state. Do not alternate tools against the same state; switching
  is a migration.
- Dependabot has separate `terraform` and `opentofu` ecosystems; the
  [Dependabot skill](../../github-dependabot/SKILL.md) covers choosing one.

## Shared Behavior

- Both tools read `.tf` and `.tf.json` files, keep working data in `.terraform` or `TF_DATA_DIR`,
  name the lock file `.terraform.lock.hcl` and read the `TF_VAR_*`, `TF_CLI_ARGS` and `TF_LOG`
  environment variables.
- Run each command in this skill with `tofu` in place of `terraform`. The approval gates do not
  change.
- Both support ephemeral resources, variables and outputs and write-only arguments, whose values
  are never written to state or plan files. Prefer them for secrets: a `sensitive` value is only
  redacted from output and is still stored in plaintext in state.

## Where OpenTofu Diverges

| Area | OpenTofu behavior | Consequence |
| --- | --- | --- |
| File extensions | Also reads `.tofu` and `.tofu.json`; a `.tofu` file replaces the `.tf` file with the same base name | Use `.tofu` files only for tool-specific settings in a module that supports both tools; Terraform does not read them |
| Version constraints | Releases before 1.12 evaluate `required_version` against the OpenTofu version; 1.12 adds a `language` block | See [version constraints](#version-constraints) |
| Tests | `tofu test` runs `*.tftest.hcl` and `*.tofutest.hcl`; a `.tofutest.hcl` file replaces the `.tftest.hcl` file with the same base name | A test applies and then destroys real infrastructure by default; `command = plan` with `mock_provider` or `override_*` blocks keeps it offline |
| State and plan encryption | Configured in a `terraform { encryption { ... } }` block or the `TF_ENCRYPTION` variable | See [state encryption](#state-encryption) |
| Early evaluation | Variables and locals can configure module sources, backends and encryption | Terraform requires literals there, so keep literals in modules that support both tools, and keep tracked module sources pinned to immutable releases |
| Registry | Installs providers from `registry.opentofu.org` by default and records that address in the lock file | Lock entries are keyed by registry host, so one tool's entries do not cover the other; review the lock-file diff after switching |

## Version Constraints

- A module that supports both tools follows the documented split: `versions.tofu` holds the
  OpenTofu constraint, as a `language { compatible_with { opentofu = "..." } }` block from 1.12 or
  as `required_version` for older releases, and `versions.tf` holds the Terraform
  `required_version`. When both files exist OpenTofu ignores `versions.tf`, and Terraform does not
  read `versions.tofu`.
- An OpenTofu-only root pins the exact OpenTofu release it is applied with. Check how that release
  evaluates `required_version` and the `language` block before relying on either.

## State Encryption

- Encryption is OpenTofu-only. Encrypted state and plans cannot be read without their key, and
  Terraform cannot use them, so enabling encryption also closes the route back to Terraform. Treat
  it as an agreed design decision.
- Before enabling it, back up the unencrypted state and the keys, and exercise the recovery path.
  OpenTofu refuses to read existing plaintext state until an `unencrypted` method is configured as
  the `fallback` for the migration apply; remove that fallback afterwards and consider
  `enforced = true`.
- Supply passphrases and tokens at run time from the platform secret store or `TF_ENCRYPTION`,
  never through a variable default or a tracked file.
- Rename or rotate key providers and methods only through a `fallback` block or a fixed
  `encrypted_metadata_alias`; renaming them in place makes existing data unreadable.
- With a key management key provider, such as AWS KMS, GCP KMS, Azure Key Vault or OpenBao
  Transit, use a separate key for each state file.
- Encryption protects state at rest. It does not prevent replay of an older state or plan, or
  protect values from whoever runs `tofu`.

## Migrating Between The Tools

Follow the [OpenTofu migration guide](https://opentofu.org/docs/intro/migration/migration-guide/)
under the normal approval gates:

1. Back up state through the backend's own procedure and commit the configuration.
2. Run `tofu init` and a saved `tofu plan`. Require no changes, or exactly the plan Terraform
   produces; investigate anything else rather than applying it.
3. The user then applies the reviewed plan, which also updates the state format where needed.
   Prove a small, non-critical change before declaring the root migrated.
4. Roots that share data through `terraform_remote_state` need the
   [interdependent configuration](https://opentofu.org/docs/intro/migration/multiple-configurations/)
   sequence.
5. To roll back before encryption is enabled, restore the backups and confirm that a Terraform
   plan shows no unexpected changes.
