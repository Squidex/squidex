import { defineConfig } from "vitest/config";

export default defineConfig({
    test: {
        // Also fails for single files without tests, which are otherwise reported as passed.
        passWithNoTests: false,
    },
});
