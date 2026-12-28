/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Page } from '@playwright/test';
import { ContentPage, ContentsPage, SchemaExtensions, SchemaPage, SchemasPage } from '../pages';
import { getRandomId } from '../utils';
import { expect, test } from './_fixture';

test('sidebar plugin receives theme', async ({ page, appName, schemasPage, schemaPage, baseURL }) => {
    const schemaName = await createSchema(schemasPage, schemaPage, appName, {
        contentsSidebarUrl: `${baseURL}/scripts/sidebar-context.html`,
    });

    await page.goto(`/app/${appName}/content/${schemaName}/sidebar`);

    const plugin = getPlugin(page).locator('html');

    await expect(plugin).toHaveAttribute('data-bs-theme', 'light');

    await page.locator('sqx-profile-menu .dropdown-toggle').click();
    await page.getByRole('button', { name: 'Theme' }).click();
    await page.getByRole('button', { name: 'Dark', exact: true }).click();

    await expect(plugin).toHaveAttribute('data-bs-theme', 'dark');
});

test('contents sidebar plugin receives context', async ({ page, appName, contentsPage, schemasPage, schemaPage, baseURL }) => {
    const schemaName = await createSchema(schemasPage, schemaPage, appName, {
        contentsSidebarUrl: `${baseURL}/scripts/sidebar-context.html`,
    });

    await contentsPage.goto(appName, schemaName);
    await openPanel(page, 'Sidebar Extension');

    const editor = getPlugin(page).locator('#editor');

    await expect(editor).toHaveValue(new RegExp(`"appName": "${appName}"`));
    await expect(editor).toHaveValue(new RegExp(`"schemaName": "${schemaName}"`));
});

test('contents page switches between filters and sidebar plugin', async ({ page, appName, contentsPage, schemasPage, schemaPage, baseURL }) => {
    const schemaName = await createSchema(schemasPage, schemaPage, appName, {
        contentsSidebarUrl: `${baseURL}/scripts/sidebar-context.html`,
    });

    await contentsPage.goto(appName, schemaName);

    await openPanel(page, 'Filters');
    await expect(page.locator('sqx-contents-filters-page .panel2')).toBeVisible();

    await openPanel(page, 'Sidebar Extension');
    await expect(page.locator('sqx-sidebar-page iframe')).toBeVisible();
    await expect(page.locator('sqx-contents-filters-page .panel2')).toHaveCount(0);

    await openPanel(page, 'Filters');
    await expect(page.locator('sqx-contents-filters-page .panel2')).toBeVisible();
    await expect(page.locator('sqx-sidebar-page')).toHaveCount(0);
});

test('content sidebar plugin receives content', async ({ page, appName, contentsPage, contentPage, schemasPage, schemaPage, baseURL }) => {
    const schemaName = await createSchema(schemasPage, schemaPage, appName, {
        contentsSidebarUrl: `${baseURL}/scripts/sidebar-context.html`,
        contentSidebarUrl: `${baseURL}/scripts/sidebar-content.html`,
    });

    const contentText = await createContent(contentsPage, contentPage, appName, schemaName);
    await openPanel(page, 'Sidebar Extension');

    const editor = getPlugin(page).locator('#editor');

    await expect(editor).toHaveValue(new RegExp(contentText));
});

test('content page switches between sidebar panels', async ({ page, appName, contentsPage, contentPage, schemasPage, schemaPage, baseURL }) => {
    const schemaName = await createSchema(schemasPage, schemaPage, appName, {
        contentSidebarUrl: `${baseURL}/scripts/sidebar-content.html`,
    });

    const contentText = await createContent(contentsPage, contentPage, appName, schemaName);

    const panels = [
        { label: 'Workflow', root: page.locator('sqx-history .panel2') },
        { label: 'Comments', root: page.locator('sqx-comments-page .panel2') },
        { label: 'Sidebar Extension', root: page.locator('sqx-sidebar-page .panel2') },
    ];

    // Go through all panels in both directions.
    for (const panel of [...panels, ...[...panels].reverse()]) {
        await openPanel(page, panel.label);
        await expect(panel.root).toBeVisible();

        for (const other of panels.filter(x => x !== panel)) {
            await expect(other.root).toHaveCount(0);
        }
    }

    await expect(page.locator('sqx-field-editor').getByRole('textbox')).toHaveValue(contentText);
});

test('content editor receives content', async ({ page, appName, contentsPage, contentPage, schemasPage, schemaPage, baseURL }) => {
    const schemaName = await createSchema(schemasPage, schemaPage, appName, {
        contentEditorUrl: `${baseURL}/scripts/sidebar-content.html`,
    });

    // The tab is covered by the buttons in small windows.
    await page.setViewportSize({ width: 1600, height: 900 });

    const contentText = await createContent(contentsPage, contentPage, appName, schemaName);
    await page.getByRole('link', { name: 'Extension', exact: true }).click();

    const editor = getPlugin(page).locator('#editor');

    await expect(editor).toHaveValue(new RegExp(contentText));
    await expect(page.locator('sqx-content-editor')).toHaveCount(0);
});

test('contents editor replaces list and receives context', async ({ page, appName, contentsPage, schemasPage, schemaPage, baseURL }) => {
    const schemaName = await createSchema(schemasPage, schemaPage, appName, {
        contentsListUrl: `${baseURL}/scripts/sidebar-context.html`,
    });

    await contentsPage.goto(appName, schemaName);
    await expect(page).toHaveURL(new RegExp(`/content/${schemaName}/extension$`));

    const editor = getPlugin(page).locator('#editor');

    await expect(editor).toHaveValue(new RegExp(`"schemaName": "${schemaName}"`));
    await expect(page.locator('sqx-contents-page')).toHaveCount(0);
});

function getPlugin(page: Page) {
    return page.frameLocator('sqx-content-extension iframe');
}

async function openPanel(page: Page, label: string) {
    await page.locator('.panel-nav').getByLabel(label, { exact: true }).click();
}

async function createSchema(schemasPage: SchemasPage, schemaPage: SchemaPage, appName: string, extensions: SchemaExtensions) {
    const schemaName = `schema-${getRandomId()}`;

    await schemasPage.goto(appName);

    const schemaDialog = await schemasPage.openSchemaDialog();
    await schemaDialog.enterName(schemaName);
    await schemaDialog.save();

    await schemaPage.publish();

    const fieldDialog = await schemaPage.openFieldWizard();
    await fieldDialog.enterName('my-string');
    await fieldDialog.enterType('String');
    await fieldDialog.createAndClose();

    await schemaPage.updateExtensions(schemaName, extensions);

    return schemaName;
}

async function createContent(contentsPage: ContentsPage, contentPage: ContentPage, appName: string, schemaName: string) {
    const contentText = `content-${getRandomId()}`;

    await contentsPage.goto(appName, schemaName);
    await contentsPage.addContent();
    await contentPage.enterField(contentText);
    await contentPage.saveAndEdit();

    return contentText;
}
