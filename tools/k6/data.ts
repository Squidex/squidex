export interface Sizes {
    articles: number;
    assets: number;
    authors: number;
    onlyAssets: number;
    onlyRefs: number;
}

export interface SeedInfo {
    appName: string;
    clientId: string;
    clientSecret: string;
    serverUrl: string;
    sizes: Sizes;
}

export const SEED_FILE = 'results/seed.json';

// Deterministic IDs, so that the scenarios can pick random items without loading them first.
export const ids = {
    article: (i: number) => id('a', i),
    asset: (i: number) => id('b', i),
    author: (i: number) => id('c', i),
    onlyAsset: (i: number) => id('d', i),
    onlyRef: (i: number) => id('e', i),
};

function id(prefix: string, index: number) {
    return `${prefix}0000000-0000-4000-8000-${index.toString(16).padStart(12, '0')}`;
}
