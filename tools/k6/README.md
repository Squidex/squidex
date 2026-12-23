# Performance tests

Load tests for the most important API endpoints, written in TypeScript. The test data is created with the [Squidex SDK](https://www.npmjs.com/package/@squidex/squidex), the load is created with [k6](https://grafana.com/docs/k6/latest/set-up/install-k6/).

## Run

Install k6 (for example `winget install GrafanaLabs.k6` or `brew install k6`) and the dependencies:

```bash
npm install
```

Run all scenarios against a local Squidex instance:

```bash
npm run perf
```

The first run creates the app `k6-perf` with schemas, contents and assets. Later runs reuse it.

Each scenario runs for 15 seconds after a short warmup, one after another. At the end a table with the requests per second, latencies and response sizes is printed and saved to `results/<label>.json`.

## Options

All options are environment variables, e.g. `SCENARIOS=content-get npm run perf` in bash or `$env:SCENARIOS='content-get'; npm run perf` in PowerShell:

| Variable | Default | Description |
| --- | --- | --- |
| `SERVER__URL` | `https://localhost:5001` | The URL to the Squidex instance. |
| `CLIENT__ID` / `CLIENT__SECRET` | Admin client of the dev setup | Client to create the test app. |
| `APP__NAME` | `k6-perf` | The app with the test data. |
| `SCENARIOS` | All | Comma separated list of scenarios, see `scenarios.ts`. |
| `DURATION` | `15` | Seconds per scenario. |
| `ROUNDS` | `1` | Runs all scenarios several times in alternation. The table shows the median and the spread between the rounds. |
| `WARMUP` | `30` | Seconds of warmup before the first scenario. Shorter warmups measure a server that is still compiling after a restart. |
| `VUS` | `16` | Number of parallel virtual users. |
| `LABEL` | Timestamp | Name of the result file. |
| `BASELINE` | - | Result file to compare with, e.g. `results/before.json`. |
| `SEED__ARTICLES`, `SEED__ASSETS`, `SEED__ONLY_REFS`, `SEED__ONLY_ASSETS` | `2000`, `200`, `1000`, `1000` | Number of items for new apps. |

## Compare two versions

```bash
ROUNDS=3 LABEL=before npm run perf
# Switch to the other version and restart Squidex.
ROUNDS=3 LABEL=after BASELINE=results/before.json npm run perf
```

The table then contains the requests per second of the baseline and the change. Single runs vary by 5% or more, so compare medians of several rounds and check the spread column. A change smaller than the spread is noise. After a restart, the first minute is slower because the server is still compiling.

## Add a scenario

Add a function to `scenarios.ts` that returns the request. It is picked up automatically. If it needs new test data, extend `seed.ts` and use a new `APP__NAME`, because existing apps are not seeded again.

## Grafana

`docker-compose.yml` starts InfluxDB and Grafana to watch the metrics while a test is running:

```bash
docker compose up -d
npm run seed && k6 run --out influxdb=http://localhost:8086/k6 suite.ts
```
