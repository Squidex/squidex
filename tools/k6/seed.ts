import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname } from 'node:path';
import { SquidexClient, SquidexNotFoundError, type BulkUpdateContentsJobDto, type UpsertSchemaFieldDto } from '@squidex/squidex';
import { ids, SEED_FILE, type SeedInfo, type Sizes } from './data.ts';

const PNG = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==', 'base64');

const WORDS = 'lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua'.split(' ');

const appName = getValue('APP__NAME', 'k6-perf');
const clientName = 'k6';
const serverUrl = getValue('SERVER__URL', 'https://localhost:5001');

const sizes: Sizes = {
    articles: getNumber('SEED__ARTICLES', 2000),
    assets: getNumber('SEED__ASSETS', 200),
    authors: 100,
    onlyAssets: getNumber('SEED__ONLY_ASSETS', 1000),
    onlyRefs: getNumber('SEED__ONLY_REFS', 1000),
};

// Local servers usually run with a self-signed development certificate.
if (serverUrl.startsWith('https://localhost')) {
    process.env.NODE_TLS_REJECT_UNAUTHORIZED = '0';
}

const client = new SquidexClient({
    appName,
    clientId: getValue('CLIENT__ID', 'root'),
    clientSecret: getValue('CLIENT__SECRET', 'xeLd6jFxqbXJrfmNLlO2j1apagGGGSyZJhFnIuHp4I0='),
    url: serverUrl,
    fetcher: async (url, init) => {
        const response = await fetch(url, init);

        // The SDK errors do not contain the request, which makes seeding errors hard to understand.
        if (!response.ok && response.status !== 404) {
            console.error(`${init?.method || 'GET'} ${url} failed with ${response.status}: ${await response.clone().text()}`);
        }

        return response;
    },
});

if (await appExists()) {
    console.log(`Using existing app '${appName}'.`);
} else {
    console.log(`Seeding app '${appName}'. This takes a while.`);

    await seedApp();
}

await ensureSeeded();

const clients = await client.apps.getClients();
const loadClient = clients.items.find(x => x.id === clientName);
if (!loadClient) {
    throw new Error(`App '${appName}' has no client '${clientName}'. Delete it or use another APP__NAME.`);
}

const info: SeedInfo = {
    appName,
    clientId: `${appName}:${loadClient.id}`,
    clientSecret: loadClient.secret,
    serverUrl,
    sizes,
};

mkdirSync(dirname(SEED_FILE), { recursive: true });
writeFileSync(SEED_FILE, JSON.stringify(info, null, 2));

async function appExists() {
    try {
        await client.apps.getApp();
        return true;
    } catch (ex) {
        if (ex instanceof SquidexNotFoundError) {
            return false;
        }

        throw ex;
    }
}

async function ensureSeeded() {
    // Detects apps that were seeded with fewer items or where seeding was aborted.
    try {
        await client.contents.getContent('articles', ids.article(sizes.articles - 1));
        await client.contents.getContent('onlyassets', ids.onlyAsset(sizes.onlyAssets - 1));
        await client.contents.getContent('onlyrefs', ids.onlyRef(sizes.onlyRefs - 1));
        await client.assets.getAsset(ids.asset(sizes.assets - 1));
    } catch (ex) {
        if (ex instanceof SquidexNotFoundError) {
            throw new Error(`App '${appName}' is not fully seeded. Delete it or use another APP__NAME.`);
        }

        throw ex;
    }
}

async function seedApp() {
    await client.apps.postApp({ name: appName });
    await client.apps.postLanguage({ language: 'de' });
    await client.apps.postClient({ id: clientName });
    await client.apps.putClient(clientName, { role: 'Owner', name: clientName });

    const authors = await client.schemas.postSchema({
        name: 'authors',
        isPublished: true,
        fields: [
            { name: 'name', properties: { fieldType: 'String' } },
            { name: 'bio', partitioning: 'language', properties: { fieldType: 'String' } },
        ],
        fieldsInReferences: ['data.name'],
    });

    const articleFields: UpsertSchemaFieldDto[] = [
        { name: 'title', partitioning: 'language', properties: { fieldType: 'String', isRequired: true } },
        { name: 'slug', properties: { fieldType: 'String' } },
        { name: 'text', partitioning: 'language', properties: { fieldType: 'String', editor: 'RichText' } as UpsertSchemaFieldDto['properties'] },
        { name: 'views', properties: { fieldType: 'Number' } },
        { name: 'featured', properties: { fieldType: 'Boolean' } },
        { name: 'published', properties: { fieldType: 'DateTime' } },
        { name: 'tags', properties: { fieldType: 'Tags' } },
        { name: 'meta', properties: { fieldType: 'Json' } },
        { name: 'authors', properties: references(authors.id) },
        { name: 'images', properties: { fieldType: 'Assets' } },
        {
            name: 'sections',
            properties: { fieldType: 'Array' },
            nested: [
                { name: 'heading', properties: { fieldType: 'String' } },
                { name: 'body', properties: { fieldType: 'String' } },
                { name: 'order', properties: { fieldType: 'Number' } },
            ],
        },
    ];

    await client.schemas.postSchema({ name: 'articles', isPublished: true, fields: articleFields });

    await client.schemas.postSchema({
        name: 'onlyrefs',
        isPublished: true,
        fields: [
            { name: 'title', properties: { fieldType: 'String' } },
            { name: 'authors', properties: references(authors.id) },
        ],
    });

    await client.schemas.postSchema({
        name: 'onlyassets',
        isPublished: true,
        fields: [
            { name: 'title', properties: { fieldType: 'String' } },
            { name: 'images', properties: { fieldType: 'Assets' } },
        ],
    });

    await seedAssets();

    await bulk('authors', sizes.authors, i => ({
        id: ids.author(i),
        data: {
            name: { iv: `Author ${i}` },
            bio: { en: text(30, i), de: text(30, i + 3) },
        },
    }));

    await bulk('articles', sizes.articles, i => ({
        id: ids.article(i),
        data: {
            title: { en: `Article ${i}`, de: `Artikel ${i}` },
            slug: { iv: `article-${i}` },
            text: { en: text(150, i), de: text(150, i + 5) },
            views: { iv: i },
            featured: { iv: i % 3 === 0 },
            published: { iv: new Date(1.7e12 + i * 1e6).toISOString() },
            tags: { iv: [`t${i % 10}`, `t${i % 7}`] },
            meta: { iv: { a: i, b: { c: [1, 2, 3], d: `x${i}` } } },
            authors: { iv: [ids.author(i % sizes.authors), ids.author((i + 1) % sizes.authors)] },
            images: { iv: [ids.asset(i % sizes.assets), ids.asset((i + 1) % sizes.assets)] },
            sections: { iv: [0, 1, 2].map(n => ({ heading: `H${n}`, body: text(20, n + i), order: n })) },
        },
    }));

    await bulk('onlyrefs', sizes.onlyRefs, i => ({
        id: ids.onlyRef(i),
        data: {
            title: { iv: `Item ${i}` },
            authors: { iv: [ids.author(i % sizes.authors), ids.author((i + 1) % sizes.authors)] },
        },
    }));

    await bulk('onlyassets', sizes.onlyAssets, i => ({
        id: ids.onlyAsset(i),
        data: {
            title: { iv: `Item ${i}` },
            images: { iv: [ids.asset(i % sizes.assets), ids.asset((i + 1) % sizes.assets)] },
        },
    }));
}

async function seedAssets() {
    for (let offset = 0; offset < sizes.assets; offset += 10) {
        await Promise.all(range(offset, Math.min(offset + 10, sizes.assets)).map(async i => {
            const id = ids.asset(i);

            // All assets have the same file, therefore duplicates must be allowed. Otherwise the existing asset is returned.
            await client.assets.postUpsertAsset(id, { file: new Blob([PNG], { type: 'image/png' }), duplicate: true });
            await client.assets.putAsset(id, { fileName: `image-${i}.png`, tags: [`tag${i % 5}`, 'common'] });
        }));
    }
}

async function bulk(schema: string, count: number, create: (i: number) => BulkUpdateContentsJobDto) {
    for (let offset = 0; offset < count; offset += 200) {
        const jobs = range(offset, Math.min(offset + 200, count)).map(i => ({ type: 'Upsert', status: 'Published', ...create(i) }) as BulkUpdateContentsJobDto);

        const results = await client.contents.bulkUpdateContents(schema, { jobs, optimizeValidation: true });
        const failed = results.find(x => x.error);
        if (failed) {
            throw new Error(`Bulk seeding of '${schema}' failed: ${JSON.stringify(failed.error)}`);
        }
    }
}

function references(schemaId: string) {
    return { fieldType: 'References', schemaIds: [schemaId] } as UpsertSchemaFieldDto['properties'];
}

function text(length: number, seed: number) {
    return range(0, length).map(i => WORDS[(i * 7 + seed) % WORDS.length]).join(' ');
}

function range(from: number, to: number) {
    return Array.from({ length: to - from }, (_, i) => from + i);
}

function getNumber(key: string, fallback: number) {
    return parseInt(process.env[key] || String(fallback), 10);
}

function getValue(key: string, fallback: string) {
    return process.env[key] || fallback;
}
