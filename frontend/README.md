# AppointmentHub Frontend

Angular application for the AppointmentHub product. Shared Material-based controls
live in the internal `appointmenthub-ui` library; feature screens should reuse those
controls rather than introducing their own base form or table components.

## Local development

From this directory:

```bash
npm install
npm start
```

`npm start` regenerates the API client, builds the UI library, then runs the Angular
dev server at `http://localhost:4200`. The development proxy forwards `/api` to the
local API at `https://localhost:7114`; start the API separately for an end-to-end
booking test.

The public booking MVP is available at `/book/{publicSlug}`, for example
`/book/org-123`. Development email verification codes are logged by the API's
development sender, not exposed to the browser.

## Build and tests

```bash
npm run build
npm test
```

These scripts regenerate the API client and build the internal UI library before the
app. Tests run once for both the shared library and application.

## Regenerate the API client

The generated Angular `HttpClient` services and DTOs live in `src/app/api`. When
backend API contracts change, regenerate them with:

```bash
npm run api:types
```

This builds the API's OpenAPI document and generates the Angular `HttpClient` services
and DTOs from it. It requires the .NET SDK and Node dependencies. The generator supplies
temporary, non-production configuration so document generation does not require a
database connection or local secrets. Do not edit generated files by hand.
