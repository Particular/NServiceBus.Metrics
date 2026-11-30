# Engineering context

## About this repository

This repository collects endpoint performance metrics for NServiceBus.

- `src/` — implementation and tests
- `.github/workflows/` — CI pipelines

## Start here

- [Component documentation](https://docs.particular.net/monitoring/metrics/) — which metrics endpoints collect and how reporting works
- [Repository README](../README.md) — package overview and support links
- [Contributing](https://docs.particular.net/platform/contributing) — contribution process

## Decisions and rationale

- [Architecture and design decisions](decisions/)

### Decisions recorded in pull requests

- Expose the Core settings through `MetricsOptions` so reporting extensions can register their own feature — [#699](https://github.com/Particular/NServiceBus.Metrics/pull/699)

Keep this index current when a canonical source is added, replaced, or retired; link, do not copy.
