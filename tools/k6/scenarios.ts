import { ids, type SeedInfo } from './data.ts';

export interface ScenarioRequest {
    method: 'GET' | 'POST';
    path: string;
    body?: unknown;
    headers?: Record<string, string>;
}

type Scenario = (seed: SeedInfo) => ScenarioRequest;

const graphQLQuery = `
query Articles($skip: Int) {
    queryArticlesContents(top: 20, skip: $skip) {
        id
        flatData {
            title
            slug
            views
            authors { id flatData { name } }
            images { id fileName url }
        }
    }
}`;

// Add new scenarios here, the suite picks them up automatically.
export const scenarios: Record<string, Scenario> = {
    'content-get': ({ appName, sizes }) =>
        get(`content/${appName}/articles/${ids.article(random(sizes.articles))}`),
    'content-list20': ({ appName, sizes }) =>
        get(`content/${appName}/articles?$top=20&$skip=${random(sizes.articles - 20)}`),
    'content-list20-first': ({ appName }) =>
        get(`content/${appName}/articles?$top=20`),
    'content-list20-nototal': ({ appName, sizes }) =>
        get(`content/${appName}/articles?$top=20&$skip=${random(sizes.articles - 20)}`, { 'X-NoTotal': '1' }),
    'content-list200': ({ appName, sizes }) =>
        get(`content/${appName}/articles?$top=200&$skip=${random(sizes.articles - 200)}`),
    'content-ids': ({ appName, sizes }) =>
        get(`content/${appName}/articles?ids=${randomIds(20, sizes.articles, ids.article)}`),
    'content-filter': ({ appName, sizes }) =>
        get(`content/${appName}/articles${query({ take: 20, filter: { path: 'data.slug.iv', op: 'eq', value: `article-${random(sizes.articles)}` } })}`),
    'content-filter-sort': ({ appName }) =>
        get(`content/${appName}/articles${query({ take: 20, filter: { path: 'data.featured.iv', op: 'eq', value: true }, sort: [{ path: 'data.views.iv', order: 'descending' }] })}`),
    'content-graphql': ({ appName, sizes }) =>
        post(`content/${appName}/graphql`, { query: graphQLQuery, variables: { skip: random(sizes.articles - 20) } }),
    'refs-get': ({ appName, sizes }) =>
        get(`content/${appName}/onlyrefs/${ids.onlyRef(random(sizes.onlyRefs))}`),
    'refs-list200': ({ appName, sizes }) =>
        get(`content/${appName}/onlyrefs?$top=200&$skip=${random(sizes.onlyRefs - 200)}`),
    'asset-refs-get': ({ appName, sizes }) =>
        get(`content/${appName}/onlyassets/${ids.onlyAsset(random(sizes.onlyAssets))}`),
    'asset-refs-list200': ({ appName, sizes }) =>
        get(`content/${appName}/onlyassets?$top=200&$skip=${random(sizes.onlyAssets - 200)}`),
    'asset-get': ({ appName, sizes }) =>
        get(`apps/${appName}/assets/${ids.asset(random(sizes.assets))}`),
    'asset-list20': ({ appName, sizes }) =>
        get(`apps/${appName}/assets?$top=20&$skip=${random(sizes.assets - 20)}`),
    'asset-list200': ({ appName }) =>
        get(`apps/${appName}/assets?$top=200`),
    'asset-ids': ({ appName, sizes }) =>
        get(`apps/${appName}/assets?ids=${randomIds(20, sizes.assets, ids.asset)}`),
    'asset-filter-tag': ({ appName }) =>
        get(`apps/${appName}/assets${query({ take: 20, filter: { path: 'tags', op: 'eq', value: `tag${random(5)}` } })}`),
    'clients': ({ appName }) =>
        get(`apps/${appName}/clients`),
};

function get(path: string, headers?: Record<string, string>): ScenarioRequest {
    return { method: 'GET', path, headers };
}

function post(path: string, body: unknown): ScenarioRequest {
    return { method: 'POST', path, body };
}

function query(json: unknown) {
    return `?q=${encodeURIComponent(JSON.stringify(json))}`;
}

function randomIds(count: number, max: number, create: (i: number) => string) {
    return Array.from({ length: count }, () => create(random(max))).join(',');
}

function random(max: number) {
    return Math.floor(Math.random() * Math.max(max, 1));
}
