# Card provenance refresh, 2026-12-25, protocol 25 of the server lane

Same route as `docs/evidence/ci-provenance-refresh-2026-11-21-merge-quests/README.md`: genuine recaptures in the pinned
`node:22.23.4-bookworm-slim@sha256:aaa4b5ba...` linux/amd64 image, run natively on amd64, with the repo mounted read-only and
output to an external directory, then a recursive leaf diff against the committed corpus. Each corpus was captured once. The
container used the host's network and its CA certificate for `npm ci`; image, mounts and commands are those of the
`capture.sh` scripts. Approved by the owner on 2026-12-25.

## Why

P-ZOMBIE-RISE-2 raises the protocol to 25, and `tools/protocol-js/check-vectors.mjs` decodes the companion's new facts. That
file is pinned in the card catalog, so the first CI job was red and held back all the others.

## Catalog (`parity/card-catalog/source.json`)

`f2a83fe5...` -> `151e6e43...`. 409 cases, same families; the only differing leaf is the protected pin of
`tools/protocol-js/check-vectors.mjs`: `0b1c5b05...` -> `3904aba4...`.

## Runtime and witness

- Runtime tool `tools/card-runtime-fixtures/capture.mts`: overlay advanced (prior `f2a83fe5...`, effective `151e6e43...`, one
  accepted leaf, evidence path of this note, lineage extended) -> `390a7260...`. Recapture: 65 cases, 6236 steps, 3179 private
  records, as before; 9 differing leaves, all provenance. `source.json` `a9b6409c...`, `INPUT_SHA256.json` `0b92d5cd...`.
- Witness tool `tools/card-runtime-witness-fixtures/capture.mts`: three overlay entries advanced (prior = old effective;
  evidence path of this note) -> `f6dd1ea9...`. Recapture: 2 cases, 6 steps, extraDamage 2.891 and sourceRatio 1.08 as before;
  22 differing leaves, all provenance.
- `FROZEN_PINS.json` untouched.
- `tools/provenance/check-card-chain.mjs`: `EXPECTED`, the lineage string, the accepted-leaf table (three leaves to one) and the
  evidence path updated; still read-only.

