import { check } from 'k6';
import exec from 'k6/execution';
import http from 'k6/http';
import type { Options, Scenario } from 'k6/options';
import { SEED_FILE, type SeedInfo } from './data.ts';
import { scenarios } from './scenarios.ts';

interface Report {
    label: string;
    duration: number;
    rounds: number;
    vus: number;
    serverUrl: string;
    results: Record<string, ScenarioResult>;
}

interface ScenarioResult {
    rps: number;
    spread: number;
    rpsPerRound: number[];
    med: number;
    p95: number;
    p99: number;
    failed: number;
    kb: number;
}

const duration = parseInt(__ENV.DURATION || '15', 10);
const pause = 2;
const rounds = parseInt(__ENV.ROUNDS || '1', 10);
const vus = parseInt(__ENV.VUS || '16', 10);
const warmup = parseInt(__ENV.WARMUP || '30', 10);

const seedInfo: SeedInfo = JSON.parse(open(`./${SEED_FILE}`));

const baseline: Report | null = __ENV.BASELINE ? JSON.parse(open(__ENV.BASELINE)) : null;

const selected = (__ENV.SCENARIOS ? __ENV.SCENARIOS.split(',') : Object.keys(scenarios)).map(x => x.trim());

for (const name of selected) {
    if (!scenarios[name]) {
        throw new Error(`Unknown scenario '${name}'. Available: ${Object.keys(scenarios).join(', ')}.`);
    }
}

// The rounds alternate between the scenarios, so that a slow drift of the server affects all scenarios equally.
const runs = Array.from({ length: rounds }, (_, round) => selected.map(name => ({ name, run: `${name}_r${round + 1}` }))).flat();

export const options: Options = {
    scenarios: buildScenarios(),
    thresholds: buildThresholds(),
    tags: { phase: 'measure' },
    discardResponseBodies: true,
    insecureSkipTLSVerify: true,
    summaryTrendStats: ['avg', 'med', 'p(95)', 'p(99)', 'max'],
};

export function setup() {
    const response = http.post(`${seedInfo.serverUrl}/identity-server/connect/token`, {
        grant_type: 'client_credentials',
        client_id: seedInfo.clientId,
        client_secret: seedInfo.clientSecret,
        scope: 'squidex-api',
    }, {
        responseType: 'text',
    });

    if (response.status !== 200) {
        throw new Error(`Cannot get a token for '${seedInfo.clientId}': ${response.status}. Run 'npm run seed' first.`);
    }

    return { token: JSON.parse(response.body as string).access_token as string };
}

export function run(data: { token: string }) {
    const names = exec.scenario.name === 'warmup' ? selected : [exec.scenario.name.replace(/_r\d+$/, '')];
    const request = scenarios[names[exec.scenario.iterationInTest % names.length]](seedInfo);

    const response = http.request(request.method, `${seedInfo.serverUrl}/api/${request.path}`, request.body ? JSON.stringify(request.body) : null, {
        headers: {
            Authorization: `Bearer ${data.token}`,
            'Content-Type': 'application/json',
            ...request.headers,
        },
    });

    check(response, {
        'is status 200': r => r.status === 200,
    });
}

export function handleSummary(data: any) {
    const results: Record<string, ScenarioResult> = {};

    for (const name of selected) {
        const perRound = runs.filter(x => x.name === name).map(({ run }) => {
            const metric = (key: string) => data.metrics[`${key}{scenario:${run}}`]?.values || {};

            const requests = metric('http_reqs').count || 0;

            return {
                rps: requests / duration,
                med: metric('http_req_duration').med,
                p95: metric('http_req_duration')['p(95)'],
                p99: metric('http_req_duration')['p(99)'],
                failed: (metric('http_req_failed').rate || 0) * 100,
                kb: (metric('data_received').count || 0) / Math.max(requests, 1) / 1024,
            };
        });

        const rps = median(perRound.map(x => x.rps));

        results[name] = {
            rps: round(rps),
            spread: round((Math.max(...perRound.map(x => x.rps)) - Math.min(...perRound.map(x => x.rps))) / Math.max(rps, 1) * 100),
            rpsPerRound: perRound.map(x => round(x.rps)),
            med: round(median(perRound.map(x => x.med))),
            p95: round(median(perRound.map(x => x.p95))),
            p99: round(median(perRound.map(x => x.p99))),
            failed: round(median(perRound.map(x => x.failed))),
            kb: round(median(perRound.map(x => x.kb))),
        };
    }

    const label = __ENV.LABEL || new Date().toISOString().replace(/[:.]/g, '-');
    const report: Report = { label, duration, rounds, vus, serverUrl: seedInfo.serverUrl, results };

    return {
        stdout: formatTable(report),
        [`results/${label}.json`]: JSON.stringify(report, null, 2),
    };
}

function buildScenarios() {
    const result: Record<string, Scenario> = {
        warmup: { executor: 'constant-vus', vus, duration: `${warmup}s`, exec: 'run', tags: { phase: 'warmup' } },
    };

    // The scenarios run one after another, so that they do not influence each other.
    runs.forEach(({ run }, i) => {
        result[run] = {
            executor: 'constant-vus',
            vus,
            duration: `${duration}s`,
            startTime: `${warmup + pause + i * (duration + pause)}s`,
            gracefulStop: '5s',
            exec: 'run',
        };
    });

    return result;
}

function buildThresholds() {
    const result: Record<string, string[]> = {
        'checks{phase:measure}': ['rate>0.99'],
    };

    // Thresholds create a sub metric per scenario, which is used for the summary.
    for (const { run } of runs) {
        result[`http_req_duration{scenario:${run}}`] = ['max>=0'];
        result[`http_reqs{scenario:${run}}`] = ['count>=0'];
        result[`http_req_failed{scenario:${run}}`] = ['rate>=0'];
        result[`data_received{scenario:${run}}`] = ['count>=0'];
    }

    return result;
}

function formatTable(report: Report) {
    const header = ['scenario', 'req/s', 'spread %', 'med ms', 'p95 ms', 'p99 ms', 'failed %', 'KB/req'];

    if (baseline) {
        header.push(`req/s ${baseline.label}`, 'change');
    }

    const rows = Object.entries(report.results).map(([name, r]) => {
        const row: (string | number)[] = [name, r.rps, rounds > 1 ? r.spread : '-', r.med, r.p95, r.p99, r.failed, r.kb];

        if (baseline) {
            const before = baseline.results[name]?.rps;

            row.push(before ?? '-', before ? `${round((r.rps / before - 1) * 100)}%` : '-');
        }

        return row.map(String);
    });

    const widths = header.map((h, i) => Math.max(h.length, ...rows.map(r => r[i].length)));
    const line = (cells: string[]) => cells.map((c, i) => (i === 0 ? c.padEnd(widths[i]) : c.padStart(widths[i]))).join('  ');

    return `\n${line(header)}\n${widths.map(w => '-'.repeat(w)).join('  ')}\n${rows.map(line).join('\n')}\n\nSaved to results/${report.label}.json\n`;
}

function median(values: number[]) {
    const sorted = [...values].sort((a, b) => a - b);
    const middle = Math.floor(sorted.length / 2);

    return sorted.length % 2 === 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
}

function round(value: number | undefined) {
    return Math.round((value || 0) * 10) / 10;
}
