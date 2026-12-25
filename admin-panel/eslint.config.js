import js from "@eslint/js";
import globals from "globals";

export default [
    { ignores: ["dist/"] },
    js.configs.recommended,
    {
        files: ["api.js", "auth.js", "dashboard.js"],
        languageOptions: {
            sourceType: "script",   // loaded with <script src>, no modules
            globals: { ...globals.browser, apiRequest: "readonly" }
        }
    },
    // api.js defines apiRequest, the pages use it
    { files: ["api.js"], rules: { "no-redeclare": "off", "no-unused-vars": ["error", { varsIgnorePattern: "^apiRequest$" }] } }
];
