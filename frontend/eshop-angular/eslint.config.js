// @ts-check
const eslint = require('@eslint/js');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');
const simpleImportSort = require('eslint-plugin-simple-import-sort');

module.exports = tseslint.config(
  {
    files: ['src/**/*.ts'],
    extends: [
      eslint.configs.recommended,
      ...tseslint.configs.recommended,
      ...angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    plugins: { 'simple-import-sort': simpleImportSort },
    rules: {
      // Components are <app-*> elements or [app*] attributes (e.g. mat-error[appFieldError]); the
      // design-system input directive keeps its es- prefix (input[esInput]).
      '@angular-eslint/component-selector': [
        'error',
        { type: ['element', 'attribute'], prefix: 'app', style: ['kebab-case', 'camelCase'] },
      ],
      '@angular-eslint/directive-selector': ['error', { type: 'attribute', prefix: ['app', 'es'], style: 'camelCase' }],
      // `_name` marks a value that is unused on purpose, e.g. `const { id: _id, ...rest } = product`.
      '@typescript-eslint/no-unused-vars': ['error', { varsIgnorePattern: '^_', argsIgnorePattern: '^_' }],

      // Imports: Angular/third-party first, then our @aliases, then relative files. `npm run lint:fix` sorts them.
      'simple-import-sort/imports': [
        'error',
        { groups: [['^@angular', '^rxjs', '^@?\\w'], ['^@(core|shared|features|layout|env)/'], ['^\\.']] },
      ],
      'simple-import-sort/exports': 'error',

      // One reading order for every class: injected services and fields, constructor, then methods
      // (public before private).
      '@typescript-eslint/member-ordering': [
        'warn',
        {
          default: [
            'signature',
            'field',
            'constructor',
            'public-method',
            'protected-method',
            'private-method',
          ],
        },
      ],
    },
  },
  {
    files: ['src/**/*.html'],
    extends: [...angular.configs.templateRecommended, ...angular.configs.templateAccessibility],
  },
);
