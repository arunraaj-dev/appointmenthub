# AppointmentHub UI

This is the internal Angular component library for reusable AppointmentHub interface
elements. Feature screens should use these components instead of styling Angular
Material controls independently.

Current exports:

- `AhButtonComponent` for consistent filled/outlined actions and loading states.
- `AhTextFieldComponent` and `AhSelectFieldComponent` as reactive-form controls.
- `AhNoticeComponent` for accessible information, success, warning, and error messages.
- `AhDataTableComponent` for typed, sortable, paginated data tables.

Build the library before serving or building the frontend application:

```bash
npm run build
```

The root `start`, `build`, and `test` scripts build this library before using it.
