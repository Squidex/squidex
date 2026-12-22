import { check } from 'k6';
import exec from 'k6/execution';
import http from 'k6/http';
import type { Options, Scenario } from 'k6/options';
import { SEED_FILE, type SeedInfo } from './data.ts';
import { scenarios } from './scenarios.ts';

interface Report {
    label: string;
    duration: number;
    vus: number;
    serverUrl: string;
    results: Record<string, ScenarioResult>;
}

interface ScenarioResult {
    rps: number;
    med: number;
    p95: number;
    p99: number;
    failed: number;
    kb: number;
}

const duration = parseInt(__ENV.DURATION || '15', 10);
const pause = 2;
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
    const names = exec.scenario.name === 'warmup' ? selected : [exec.scenario.name];
    const request = scenarios[names[exec.scenario.iterationInTest % names.length]](seedInfo);

    const response = http.request(request.method, `${seedInfo.serverUrl}/api/${request.path}`, request.body ? JSON.stringify(request.body) : null, {
        headers: {
            Authorization: `Bearer ${data.token}`,
            'Content-Type': 'application/json',
        },
    });

    check(response, {
        'is status 200': r => r.status === 200,
    });
}

export function handleSummary(data: any) {
    const results: Record<string, ScenarioResult> = {};

    for (const name of selected) {
        const metric = (key: string) => data.metrics[`${key}{scenario:${name}}`]?.values || {};

        const requests = metric('http_reqs').count || 0;

        results[name] = {
            rps: round(requests / duration),
            med: round(metric('http_req_duration').med),
            p95: round(metric('http_req_duration')['p(95)']),
            p99: round(metric('http_req_duration')['p(99)']),
            failed: round((metric('http_req_failed').rate || 0) * 100),
            kb: round((metric('data_received').count || 0) / Math.max(requests, 1) / 1024),
        };
    }

    const label = __ENV.LABEL || new Date().toISOString().replace(/[:.]/g, '-');
    const report: Report = { label, duration, vus, serverUrl: seedInfo.serverUrl, results };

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
    selected.forEach((name, i) => {
        result[name] = {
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
    for (const name of selected) {
        result[`http_req_duration{scenario:${name}}`] = ['max>=0'];
        result[`http_reqs{scenario:${name}}`] = ['count>=0'];
        result[`http_req_failed{scenario:${name}}`] = ['rate>=0'];
        result[`data_received{scenario:${name}}`] = ['count>=0'];
    }

    return result;
}

function formatTable(report: Report) {
    const header = ['scenario', 'req/s', 'med ms', 'p95 ms', 'p99 ms', 'failed %', 'KB/req'];

    if (baseline) {
        header.push(`req/s ${baseline.label}`, 'change');
    }

    const rows = Object.entries(report.results).map(([name, r]) => {
        const row: (string | number)[] = [name, r.rps, r.med, r.p95, r.p99, r.failed, r.kb];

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

function round(value: number | undefined) {
    return Math.round((value || 0) * 10) / 10;
}
