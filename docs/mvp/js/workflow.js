(() => {
  "use strict";

  const features = [
    {
      id: "organization-setup", number: "01", name: "HTML MVP and organization setup", phase: "core",
      summary: "Define a tenant, its profile, locations, timezone, and working hours.",
      purpose: "Give an appointment-based business a safe, usable workspace foundation and a first complete browser-to-database flow.",
      story: "As an organization owner, I want to register my business and configure its locations and operating context so the team can manage services and appointments.",
      actors: "Organization owner; setup operator during local development.",
      reviewNote: "Confirmed: first-time setup collects the business profile, timezone, one default location, and weekly hours together. Additional locations can be added after setup. Detailed owner login is deferred; a trusted server-side tenant context is still required before protected APIs.",
      flow: "Owner submits organization setup → API validates registration and creates the tenant/owner boundary → application use case → repository → Dapper → SQL Server transaction → response DTO → Angular confirmation.",
      state: "Unconfigured → Draft → Active; invalid submission stays Draft. Whether email verification is required is an open decision.",
      endpoint: "Implemented: POST /api/organizations (registration), POST /api/auth/login, GET /api/organizations/me, PUT /api/organizations/me/locations/{locationId}/business-hours (Owner/Admin JWT required). Proposed: PUT /api/v1/organization; POST /api/v1/locations; PUT /api/v1/locations/{locationId}; GET location business hours.",
      request: "{ organizationName, businessType, email, phone, timeZone, firstLocation, workingHours }",
      response: "{ organizationId, displayName, timeZone, locations[], setupStatus }",
      procedure: "Implemented: usp_Organization_Register, usp_Organization_GetCurrent, usp_LocationBusinessHours_Replace. Proposed: organization update and location upsert procedures. Registration transaction must not store a password or hash in a response.",
      sql: "Create organization, owner membership, first location, and initial hours atomically where the chosen onboarding flow requires it. Use unique business/login constraints; keep tenant-owned changes scoped by server-resolved OrganizationId.",
      repository: "Persist organization, membership, location, and hours through focused Dapper repositories; own the transaction boundary for registration.",
      application: "Validate required profile fields, timezone identifier, location ownership, and working-hour ranges; coordinate setup use case.",
      controller: "Expose versioned HTTP endpoints, map validation/domain errors to appropriate status codes, and never call Dapper or SQL directly.",
      angular: "Setup wizard service calls API; reactive forms, timezone selection, accessible field errors, loading and save feedback.",
      positive: ["Register a valid organization and read it back within its tenant context.", "Add a location and save a valid weekly-hours schedule."],
      negative: ["Reject missing business name, invalid timezone, malformed email, or invalid hours.", "Reject duplicate owner identity and attempts to update a location from another tenant."],
      browser: ["Open setup on desktop and a narrow mobile viewport.", "Submit invalid fields and confirm errors are associated with fields.", "Complete setup and reload; confirm values come from the API, not browser demo state."],
      acceptance: ["Organization, owner relationship, and first location follow approved onboarding rules.", "Timezone is stored and shown consistently.", "No endpoint trusts a client-supplied tenant ID for authorization.", "Setup has loading, empty, validation, success, and recoverable error states."],
      states: ["Loading: form save in progress; prevent duplicate submission.", "Empty: new organization has no optional additional locations.", "Validation: show field-level issues; preserve safe input.", "Success: show saved organization details from API.", "Error: show actionable message and allow retry without claiming success."],
      interview: "How would you make creating an organization and its owner atomic, and what should happen if the second insert fails?"
    },
    {
      id: "service-management", number: "02", name: "Service management", phase: "core",
      summary: "Create, find, update, and deactivate bookable services.",
      purpose: "Let an organization define what it offers, how long it takes, its price, and where it is available.",
      story: "As an organization admin, I want to manage a searchable service catalog so staff can book only active offerings.",
      actors: "Organization owner/admin.",
      reviewNote: "Confirmed: duration and base price are defined once per service and shared across the organization’s locations. India is the initial target market and the core release uses INR. Whether a service can be offered at one or multiple locations remains open; location relationship examples are not approved schema.",
      flow: "ServicesComponent → ServiceApiService → HttpClient → ServicesController → validated use case → IServiceRepository → Dapper → usp_Service_GetPaged / mutation procedure → paged DTO.",
      state: "Draft → Active ↔ Inactive; soft-deleted records are hidden from ordinary lists and retained when history requires them.",
      endpoint: "GET /api/v1/services?search=&status=&locationId=&page=&pageSize=; POST /api/v1/services; GET /api/v1/services/{id}; PUT /api/v1/services/{id}; PATCH /api/v1/services/{id}/status",
      request: "Create: { serviceCode, name, description, durationMinutes, priceInr, locationAssignments: TBD }; list: { search, status, locationId?, page, pageSize, sortBy, sortDirection }",
      response: "Paged: { items: [{ id, code, name, durationMinutes, price, locationAvailability: TBD, isActive }], page, pageSize, totalCount }",
      procedure: "Proposed: usp_Service_Create, usp_Service_GetById, usp_Service_GetPaged, usp_Service_Update, usp_Service_SetActive.",
      sql: "Use tenant-scoped WHERE predicates, parameterized search, deterministic sorting and pagination. Avoid deleting service rows referenced by appointment history; validate location ownership and price/duration constraints.",
      repository: "Expose service-specific operations and typed paging results; pass CancellationToken and tenant context.",
      application: "Validate duration, currency/price range, service code uniqueness, and allowed location; apply deactivate rules.",
      controller: "Provide CRUD/status endpoints and consistent 404/409/validation responses; no database code.",
      angular: "Reactive add/edit form; debounced search; filters, sort, pagination; confirmation before deactivation.",
      positive: ["Create and read an active service.", "Search/filter and paginate results with stable ordering.", "Update a service and deactivate without erasing appointment history."],
      negative: ["Reject nonpositive duration, invalid price, duplicate code, and foreign-tenant location.", "Reject unsupported page sizes and invalid sort columns."],
      browser: ["Verify empty state before a service exists.", "Create then search for a service; edit and deactivate it.", "Check mobile card layout, error feedback, and page navigation."],
      acceptance: ["All queries are tenant-scoped and parameterized.", "List is paged, filterable, searchable, and deterministic.", "Inactive/deleted services cannot be newly booked.", "History remains readable after deactivation."],
      states: ["Loading: skeleton rows and disabled submit.", "Empty: explain no services and offer Add service to permitted roles.", "Validation: field-level name, duration, and price feedback.", "Success: refreshed API-backed list and confirmation.", "Error: preserve filters/form data and present retry or correction."],
      interview: "How do you implement safe, deterministic pagination and prevent user-controlled sort input from becoming SQL injection?"
    },
    {
      id: "staff-management", number: "03", name: "Staff management", phase: "core",
      summary: "Manage staff profiles, service assignments, and active status.",
      purpose: "Represent the people who deliver services and constrain their organization/location access.",
      story: "As an organization admin, I want to manage staff and assign services so appointments can be routed to eligible providers.",
      actors: "Organization owner/admin; staff member for permitted profile views.",
      reviewNote: "Confirmed: staff and services have a many-to-many assignment. A staff member can provide multiple services, and a service can be provided by multiple staff. Location assignment cardinality remains deferred; this screen's location examples are illustrative.",
      flow: "Staff screen → API service → staff endpoint → validation/use case → staff repository + assignment repository → Dapper procedures → staff DTO with assignments.",
      state: "Invited or Draft → Active ↔ Inactive; deactivation blocks new assignments/bookings but preserves historical appointment references.",
      endpoint: "GET /api/v1/staff; POST /api/v1/staff; GET /api/v1/staff/{id}; PUT /api/v1/staff/{id}; PUT /api/v1/staff/{id}/services; PATCH /api/v1/staff/{id}/status",
      request: "{ firstName, lastName, email, phone, locationAssignment: TBD, serviceIds[], isActive }",
      response: "{ id, displayName, email, locationAssignment: TBD, services[], isActive, createdAt }",
      procedure: "Proposed: usp_Staff_Create, usp_Staff_GetById, usp_Staff_GetPaged, usp_Staff_Update, usp_StaffServices_Replace, usp_Staff_SetActive.",
      sql: "Validate that all linked locations and services belong to the same organization. Replace assignments transactionally; retain staff records referenced by appointments.",
      repository: "Use feature-specific Dapper calls for staff and service assignments; avoid N+1 reads for list rows.",
      application: "Validate email uniqueness within the agreed scope, assignment rules, and active/inactive transitions.",
      controller: "Enforce owner policy for mutations and staff-scoped read policy where relevant.",
      angular: "Searchable staff list, reactive editor, multi-select service assignment, activation confirmation; location controls await the location relationship decision.",
      positive: ["Create staff, assign an eligible service, and verify assignment in returned data.", "Filter staff by location/status."],
      negative: ["Reject duplicate email under the chosen uniqueness policy.", "Reject cross-tenant service/location IDs and removal that violates a booking rule."],
      browser: ["Create staff and assign services.", "Edit the assignment and verify the returned list.", "Deactivate staff and confirm they are unavailable for new bookings."],
      acceptance: ["Tenant boundary applies to staff and every relationship.", "StaffServices supports many-to-many assignment and is saved atomically.", "Location assignment remains unimplemented until its relationship is approved.", "Deactivation never deletes appointment history.", "Lists use server-side paging and filtering."],
      states: ["Loading: list and assignment options indicate loading.", "Empty: explain no staff is configured.", "Validation: duplicate or invalid contact/assignment errors are visible.", "Success: updated profile appears from API.", "Error: failed assignment does not show a partial success."],
      interview: "Why should a many-to-many StaffServices relationship be updated in a transaction?"
    },
    {
      id: "customer-management", number: "04", name: "Customer management", phase: "core",
      summary: "Maintain organization-scoped customer contact records.",
      purpose: "Give staff a reliable customer record for appointment creation and service history without requiring customer sign-in in the first core release.",
      story: "As an organization admin or permitted staff member, I want to find and maintain customer records so appointments are attached to the right person.",
      actors: "Organization owner/admin; permitted staff.",
      reviewNote: "Confirmed: first name and last name are required, plus at least one of email or phone; the other contact field may be blank. Do not enforce email/phone uniqueness yet. Duplicate matching and merge policy remain open; customer login is deferred.",
      flow: "Customer list/form → API → authorization and validation → customer use case → Dapper repository → tenant-scoped procedure → paged/customer DTO.",
      state: "Active ↔ Inactive; soft delete/merge policy is unresolved where appointment history exists.",
      endpoint: "GET /api/v1/customers?search=&page=&pageSize=; POST /api/v1/customers; GET /api/v1/customers/{id}; PUT /api/v1/customers/{id}; PATCH /api/v1/customers/{id}/status",
      request: "{ firstName, lastName, email?, phone?, notes }; require at least one of email or phone",
      response: "{ id, displayName, email, phone, isActive, appointmentCount }",
      procedure: "Proposed: usp_Customer_Create, usp_Customer_GetById, usp_Customer_GetPaged, usp_Customer_Update, usp_Customer_SetActive.",
      sql: "Use tenant-scoped search and pagination. Define duplicate matching policy before enforcing email uniqueness. Do not cascade delete appointment or audit history.",
      repository: "Provide customer CRUD and search through stored procedures; parameterize filters and bound page size.",
      application: "Normalize/validate contact fields, enforce permitted access, and resolve duplicate behavior consistently.",
      controller: "Expose customer routes with role and tenant checks; map not-found and conflict outcomes.",
      angular: "Customer list, debounced search, reactive create/edit form, and confirmation for deactivation.",
      positive: ["Create, read, update, and search a customer inside the tenant.", "List appointment count without leaking another tenant's records."],
      negative: ["Reject malformed contact data and a foreign-tenant customer ID.", "Reject unsupported sort/page values and preserve history on deactivation."],
      browser: ["Open the no-customers empty state.", "Create a customer and find it using search.", "Edit the record and verify mobile card readability."],
      acceptance: ["Customer data never crosses organization boundaries.", "First/last name and at least one contact method are required.", "Do not enforce contact uniqueness until duplicate policy is approved.", "Appointment history remains associated after deactivation."],
      states: ["Loading: list/form progress is visible.", "Empty: show a useful first-customer action.", "Validation: name/contact errors are field-associated.", "Success: show persisted customer data.", "Error: distinguish validation, conflict, unavailable API, and authorization."],
      interview: "How would you handle duplicate customer records when email addresses are optional or shared?"
    },
    {
      id: "staff-schedule", number: "05", name: "Staff schedules and availability", phase: "core",
      summary: "Configure weekly work hours, breaks, exceptions, and time off.",
      purpose: "Define the authoritative availability rules used by the booking workflow.",
      story: "As an organization admin, I want to manage a staff member's schedule and time off so the booking system exposes only valid slots.",
      actors: "Organization owner/admin; staff for permitted availability changes.",
      reviewNote: "Confirmed: each location has a timezone. Recurring hours use local wall-clock time; appointment instants are stored in UTC and displayed in the location timezone. Bookable availability is location opening hours intersected with staff hours, minus breaks, leave, and existing bookings. Number of work intervals per day is deferred for later research; the current screen is illustrative. Minimum notice, booking horizon, cancellation window, and daylight-saving edge-case handling remain open.",
      flow: "Schedule editor → schedule API → validate ownership and overlaps → schedule use case → Dapper transaction/procedures → schedule DTO.",
      state: "Draft → Published; Published → Updated; exception/time-off ranges supersede recurring hours for the applicable dates.",
      endpoint: "GET /api/v1/staff/{id}/schedule; PUT /api/v1/staff/{id}/schedule; POST /api/v1/staff/{id}/time-off; DELETE /api/v1/staff/{id}/time-off/{timeOffId}",
      request: "{ timeZone, weeklyRules: [{ dayOfWeek, intervals: [{ start, end }] }], breaks[], exceptions[], timeOff[] }",
      response: "{ staffId, effectiveFrom, weeklyRules[], exceptions[], timeOff[], version }",
      procedure: "Proposed: usp_StaffSchedule_Get, usp_StaffSchedule_Save, usp_StaffTimeOff_Create, usp_StaffTimeOff_Delete.",
      sql: "Validate start < end, duplicate/overlapping intervals, staff/location ownership, and concurrency/version. Use timezone-aware application rules; persist instants or local schedule rules according to approved schema.",
      repository: "Load/save a complete schedule with bounded round-trips; use a transaction for related schedule rows.",
      application: "Apply recurring-hours, break, exception, and time-off precedence; reject invalid overlap and stale edits.",
      controller: "Authorize schedule changes and expose a version/concurrency token where agreed.",
      angular: "Accessible weekly editor, date/time inputs, exception controls, conflict feedback, responsive day cards.",
      positive: ["Save a valid weekly staff schedule within location opening hours and read effective rules.", "Add time off and verify slot search excludes it.", "Verify returned slots reflect the intersection of location and staff hours."],
      negative: ["Reject end before start, overlapping intervals, invalid timezone, and a schedule change based on a stale version."],
      browser: ["Edit a weekday schedule on desktop and mobile.", "Add a break and time off; confirm validation before save.", "Reload to verify API-persisted values."],
      acceptance: ["Bookable availability intersects location opening hours and staff hours, minus breaks, leave, and appointments.", "Overlapping/invalid intervals are blocked.", "Location and timezone behavior is explicit.", "Concurrent schedule edits cannot silently overwrite one another."],
      states: ["Loading: schedule skeleton; do not imply zero hours.", "Empty: prompt to configure a weekly schedule.", "Validation: identify conflicting days/ranges.", "Success: show saved schedule and effective time zone.", "Error: retain unsaved input and explain stale-version conflicts."],
      interview: "How do timezone and daylight-saving transitions affect recurring weekly schedules?"
    },
    {
      id: "appointment-booking", number: "06", name: "Appointment booking", phase: "core",
      summary: "Find valid slots and create a booking without race-condition conflicts.",
      purpose: "Create a correct appointment after revalidating all business rules inside a protected database transaction.",
      story: "As permitted organization staff, I want to select a customer, service, location, staff member, and available time so the appointment is recorded exactly once.",
      actors: "Organization admin; permitted staff. Customer self-service is deferred.",
      reviewNote: "Confirmed: staff-managed booking uses existing customer records, with an inline add-customer path that returns to the booking flow while preserving selections; customers do not sign in or self-book. Require first/last name and at least one contact method. Do not book past slots. Booking windows and start-time increment are deferred. India-first core uses INR; snapshot the quoted service price on the appointment at booking so later catalog changes do not rewrite history. Service duration/base price are shared across locations. Appointment instants are UTC and displayed in the location timezone. Available slots are the intersection of location opening hours and staff hours, minus breaks, leave, and bookings. Service/staff location eligibility remains open before schema/API work.",
      flow: "Client requests slots → server computes candidates; on submit server rechecks tenant, service, staff assignment, hours, leave, overlap, and slot freshness → transaction inserts appointment + initial status history + audit → commit → response.",
      state: "Slot Available → Pending → Confirmed → InProgress → Completed; alternate outcomes: Cancelled, Rescheduled, NoShow. Transition policy is reviewed in feature 08.",
      endpoint: "GET /api/v1/availability?locationId=&serviceId=&staffId=&date=; POST /api/v1/appointments",
      request: "{ locationId, serviceId, staffId, customerId, startAtUtc, notes, expectedAvailabilityVersion }",
      response: "{ appointmentId, status, startAtUtc, endAtUtc, quotedPriceInr, serviceSummary, staffSummary, customerSummary }",
      procedure: "Proposed: usp_Availability_GetSlots, usp_Appointment_Create. Create procedure/application transaction must insert appointment, Pending status history, and audit record together.",
      sql: "Use a SQL transaction and concurrency-safe overlap protection. Revalidate organization, active service/staff, staff-service link, location, location opening hours, staff schedule, leave, duration, and conflicts. Derive price/end time server-side and snapshot quoted INR price on the appointment. Define isolation/index strategy and deadlock handling before implementation.",
      repository: "Use SqlConnection, SqlTransaction, Dapper stored-procedure calls, CancellationToken, rollback on failure, and explicit SQL conflict mapping.",
      application: "Treat client availability as advisory only; calculate end time/price from trusted service data; classify a stale slot as a conflict and return a safe retry path.",
      controller: "Authorize user, derive organization context, validate input, return 201 for creation and 409 for a conflicting slot.",
      angular: "Call availability API after selections; debounce date/filter changes; distinguish no slots from API failure; refresh on stale-slot conflict.",
      positive: ["Create an appointment in a valid slot and verify appointment, initial history, and audit record.", "Repeat with another valid time and verify server-calculated end time."],
      negative: ["Reject a slot taken concurrently, a past/out-of-hours time, staff leave, inactive service/staff, unassigned service, and cross-tenant IDs."],
      browser: ["Select location/service/staff/date and inspect actual availability response.", "Select an existing customer; also test inline customer creation and confirm booking selections are preserved.", "Book a slot and verify confirmation from response data.", "Simulate a conflict and verify refresh/retry UX rather than false success."],
      acceptance: ["No overlapping staff booking can be committed under concurrency.", "All eligibility rules, including location hours ∩ staff hours, are rechecked server-side in the transaction.", "Booking, quoted INR price snapshot, initial history, and audit are atomic.", "Client cannot choose price or end time."],
      states: ["Loading: show slot search and submit progress.", "Empty: explain no slots and suggest changing date/staff.", "Validation: preserve selections and point to invalid input.", "Success: show the saved appointment returned by API.", "Error: distinguish conflict (refresh slots) from service failure (retry later)."],
      interview: "Why is checking availability before inserting insufficient, and how can SQL Server protect booking creation under concurrent requests?"
    },
    {
      id: "appointment-list", number: "07", name: "Appointment list and details", phase: "core",
      summary: "Find appointments by date, staff, customer, and status; inspect history.",
      purpose: "Give owners and permitted staff an operational view of bookings without unbounded queries or cross-tenant exposure.",
      story: "As an organization user, I want to filter appointments and inspect their details and status history so I can prepare for daily work.",
      actors: "Organization owner/admin; staff restricted to permitted assignments.",
      reviewNote: "Confirmed: Day timeline/list is the default appointments view, showing one chronological list across the selected location with staff shown per appointment and a staff filter. Day boundaries use the selected location timezone. Selecting an appointment opens a dedicated detail route on desktop and mobile, with a back link preserving list filters.",
      flow: "AppointmentListComponent → query service → API filters → authorization scope → Dapper paged procedure → results DTO and detail/history query.",
      state: "Scheduled records retain lifecycle status; list UI state is Loading → Results, Empty, or Error.",
      endpoint: "GET /api/v1/appointments?from=&to=&staffId=&customerId=&status=&page=&pageSize=; GET /api/v1/appointments/{id}",
      request: "Query: { fromUtc, toUtc, staffId?, customerId?, status?, page, pageSize, sortBy }",
      response: "{ items: [{ id, startAtUtc, endAtUtc, serviceName, staffName, customerName, status }], page, pageSize, totalCount }; detail includes permitted statusHistory[]",
      procedure: "Proposed: usp_Appointment_GetPaged, usp_Appointment_GetById, usp_AppointmentStatusHistory_Get.",
      sql: "Apply OrganizationId and staff access scope; use indexed date-range predicates, deterministic sorting, bounded pagination, and appropriate joins. Avoid N+1 lookup of service/staff/customer names.",
      repository: "Use a feature-specific paged query and multi-mapping where justified; pass filters as parameters.",
      application: "Validate date range, status, page size, staff scope, and visibility of detail/history.",
      controller: "Keep API contract explicit and return 404 rather than leaking existence across tenants.",
      angular: "Debounced filters, date range, sort/page state in URL when appropriate, list/cards and details view.",
      positive: ["Filter appointments by a valid date range and status.", "Open an authorized appointment and see ordered status history."],
      negative: ["Reject invalid/oversized ranges and page sizes.", "A different tenant or unauthorized staff cannot infer appointment existence."],
      browser: ["Apply multiple filters and paginate results.", "Select an appointment; verify dedicated detail route, ordered status timeline, and back navigation preserving filters.", "Test empty day and narrow-mobile layout."],
      acceptance: ["Query is tenant/role scoped and paged.", "Sorting is deterministic; total count matches filter.", "History is read-only and ordered.", "No sensitive fields are returned unnecessarily."],
      states: ["Loading: preserve filter context while querying.", "Empty: distinguish no appointments for filters from no appointments at all.", "Validation: invalid range shown near date controls.", "Success: render rows/cards and detail timeline.", "Error: keep filters and show retry."],
      interview: "How would you index a tenant-scoped appointment query filtered by a date range and status?"
    },
    {
      id: "appointment-status", number: "08", name: "Appointment status workflow", phase: "core",
      summary: "Apply allowed state transitions and record each transition immutably.",
      purpose: "Protect the appointment lifecycle from invalid changes and make operational history auditable.",
      story: "As an authorized owner or staff member, I want to perform allowed appointment actions so the team sees an accurate lifecycle.",
      actors: "Organization owner/admin; permitted staff; role-specific action limits require confirmation.",
      reviewNote: "Confirmed provisionally: Pending or Confirmed appointments may be cancelled/rescheduled before work starts; InProgress and Completed appointments cannot be cancelled/rescheduled, and corrections should be audited rather than rewriting history. Rescheduling updates the same appointment ID, preserves its current Pending/Confirmed status, revalidates the new slot transactionally, and records old/new times plus actor in history. Rescheduled is an action/history event, not a terminal current status. Cancellation/reschedule reason is optional short text (no sensitive details). A Confirmed appointment may become NoShow only after scheduled end. Customer-facing windows/refunds are deferred; exact actor permissions remain open.",
      flow: "User action → API command → load current state/version → authorize actor → validate transition → transaction updates status + history + audit → return new state.",
      state: "Pending → Confirmed or Cancelled; Confirmed → InProgress or Cancelled; InProgress → Completed; Confirmed → NoShow only after scheduled end. Reschedule is an action on the same Pending/Confirmed appointment: update its time, preserve its current status, and record old/new times in history.",
      endpoint: "POST /api/v1/appointments/{id}/confirm; POST /{id}/start; POST /{id}/complete; POST /{id}/cancel; POST /{id}/reschedule; POST /{id}/no-show (proposed action endpoints)",
      request: "{ reason?: optional short text, newStartAtUtc?, expectedVersion }",
      response: "{ appointmentId, previousStatus, status, changedAtUtc, changedBy, oldStartAtUtc?, newStartAtUtc?, version }",
      procedure: "Proposed: usp_Appointment_TransitionStatus; procedure/transaction validates expected current state/version and writes appointment, history, and audit atomically.",
      sql: "Use transaction and optimistic concurrency token or equivalent guarded update. Reject stale or illegal transitions; do not cascade-delete status history.",
      repository: "Execute a single state-transition operation with transaction and explicit concurrency result.",
      application: "Own transition matrix, role/action policy, required reasons, and domain validation.",
      controller: "Expose explicit commands; map illegal transition to 409 and forbidden actor to 403.",
      angular: "Render only actions the API says are allowed; still treat server response as authoritative; confirmation and reason dialogs.",
      positive: ["Confirm an eligible appointment and verify exactly one history/audit entry.", "Complete an InProgress appointment."],
      negative: ["Reject Completed → InProgress, stale version, NoShow before scheduled end, invalid/overlong optional reason, and unauthorized staff action."],
      browser: ["Open appointment details and perform a permitted transition.", "Verify status badge and history refresh from API.", "Attempt a stale action and confirm conflict feedback."],
      acceptance: ["Only documented transitions are accepted.", "Pending/Confirmed appointments may be cancelled/rescheduled only before work starts.", "Reschedule is an action/history event, not a terminal current status; it updates the same appointment ID, preserves its Pending/Confirmed status, and records old/new times atomically.", "InProgress/Completed appointments are not cancelled/rescheduled; corrections preserve history.", "NoShow is allowed only for Confirmed appointments after scheduled end.", "No concurrent status update silently overwrites another.", "Every accepted transition/action creates history and audit in same transaction."],
      states: ["Loading: disable action controls while saving.", "Empty: if no action is allowed, explain current status.", "Validation: show invalid/overlong reason if supplied.", "Success: update status and timeline from API response.", "Error: restore controls and show conflict/authorization details."],
      interview: "How do optimistic concurrency and a state-transition matrix prevent lost updates and invalid lifecycle changes?"
    },
    {
      id: "authentication", number: "09", name: "Authentication", phase: "security",
      summary: "Authenticate organization owners and staff using secure password handling and JWT.",
      purpose: "Establish trusted identity before protected tenant operations; customer sign-in remains a later milestone.",
      story: "As an organization owner or staff member, I want to sign in securely so I can access only my permitted organization workspace.",
      actors: "Organization owner; staff. Customer and Super Admin authentication are deferred.",
      flow: "Angular submits credentials over HTTPS → POST /api/auth/login validates input → Dapper reads active user memberships through a stored procedure → application verifies the password hash → issue a short-lived signed JWT scoped to the verified organization and role.",
      state: "Signed Out → Submitting → Authenticated; invalid credentials return to Signed Out with generic error; lockout/recovery policy is an open decision.",
      endpoint: "Implemented: POST /api/auth/login. Optional organizationId selects a membership when an account belongs to multiple active organizations; otherwise a single active membership is selected automatically. Refresh-token endpoint remains deferred.",
      request: "{ email, password, organizationId? }",
      response: "{ userId, organizationId, roleCode, accessToken, tokenType, expiresAtUtc }; never include a password or password hash.",
      procedure: "Implemented: dbo.usp_Authentication_GetLoginCandidates. Password hashing and token signing stay outside SQL.",
      sql: "Retrieve only active user and organization memberships needed for verification. Store a modern salted password hash, never plaintext; never log credentials, hashes, or tokens.",
      repository: "Dapper repository reads user identity and hash metadata; token/password services are injected abstractions and never persisted by generic CRUD.",
      application: "Validate input, verify password with ASP.NET Core PasswordHasher, require organization selection for multiple memberships, and issue claims. Login throttling/lockout remains future hardening.",
      controller: "Use HTTPS deployment, generic authentication failures, safe status codes, and rate-limiting policy; do not expose hash data.",
      angular: "Auth service, interceptor, route guard, sign-in form, expiry handling, and safe logout/token lifecycle according to selected storage approach.",
      positive: ["Valid owner/staff credentials produce a token with correct identity and tenant claims.", "Expired/invalidated token is rejected by protected APIs."],
      negative: ["Invalid credentials return a generic message.", "No endpoint returns plaintext password/hash; cross-tenant claims cannot be forged by request body."],
      browser: ["Sign in with a development account only after secure setup.", "Verify protected route behavior before and after authentication.", "Inspect UI/network errors without exposing credentials or tokens in logs."],
      acceptance: ["Passwords use a vetted salted adaptive hash.", "JWT signing key is not committed and comes from protected configuration.", "Claims provide server-verifiable role and tenant context.", "Access tokens are short-lived; refresh-token and client-storage policies remain deferred."],
      states: ["Loading: prevent duplicate submits.", "Empty: first-time owner onboarding link if allowed.", "Validation: required/email/password guidance.", "Success: navigate to an authorized route and fetch current user.", "Error: generic credential failure; network error is distinct."],
      interview: "Why is a password hash not equivalent to encryption, and how should a JWT's tenant claim be trusted?"
    },
    {
      id: "authorization", number: "10", name: "Authorization and tenant isolation", phase: "security",
      summary: "Enforce role and resource-level permissions on every protected API request.",
      purpose: "Prevent horizontal and vertical privilege escalation even if a client changes routes, IDs, or HTTP requests.",
      story: "As an organization admin or staff member, I want access limited to my role and organization so records remain private and actions are permitted.",
      actors: "Organization owner/admin; staff; customer policies deferred until customer authentication.",
      flow: "Request → validate JWT → derive subject/role/organization on server → endpoint policy → resource ownership/assignment check → tenant-scoped repository procedure → response or 401/403/404.",
      state: "Unauthenticated → 401; authenticated but action forbidden → 403; concealed/not-owned resource may return 404 per documented policy; authorized → operation proceeds.",
      endpoint: "Applies to all protected endpoints; proposed GET /api/v1/auth/me for current effective identity/permissions.",
      request: "No client-supplied role or organization field may grant access. Resource IDs are treated as selectors only and checked against server-derived scope.",
      response: "{ userId, organizationContext, roles[], effectivePermissions[] } for a current-user contract, if needed.",
      procedure: "No standalone CRUD procedure. Every tenant-scoped procedure accepts trusted OrganizationId and predicates all requested resources by it; mutations verify affected-row count.",
      sql: "Use tenant-scoped joins/predicates and foreign keys. Never use a caller-provided OrganizationId as authorization proof. Avoid global endpoints without authorized scope.",
      repository: "Require tenant context explicitly in feature operations; fail closed when context is missing.",
      application: "Evaluate role and resource-specific rules, such as staff assignment, ownership, and permitted state transition.",
      controller: "Apply authorization policies and resource checks; keep 401 versus 403 semantics consistent.",
      angular: "Guards/interceptors improve navigation and error handling only. Backend remains authoritative; clear data on identity change/logout.",
      positive: ["Owner can use permitted tenant operations.", "Staff can access assigned appointments allowed by policy."],
      negative: ["Tampered OrganizationId, foreign resource ID, missing token, expired token, and disallowed role are rejected."],
      browser: ["Sign in as each supported role and verify expected navigation.", "Attempt a disallowed API action directly using the authorized test setup.", "Switch identity and verify stale tenant data is cleared."],
      acceptance: ["Authorization is enforced by API and data access, not Angular alone.", "Every tenant-owned read/write applies tenant scope.", "Role/resource failures do not leak sensitive details.", "Tests cover both allowed and denied access."],
      states: ["Loading: protected data is not rendered before identity check.", "Empty: show no authorized records without implying global absence.", "Validation: not applicable to permission denial; actionable form errors remain distinct.", "Success: render only authorized data.", "Error: distinguish 401 reauthentication from 403 forbidden."],
      interview: "What is the difference between authentication, role authorization, and resource-level authorization?"
    },
    {
      id: "dashboard", number: "11", name: "Organization dashboard", phase: "insight",
      summary: "Summarize today's and upcoming operational activity.",
      purpose: "Help an organization understand its appointment workload and key service activity at a glance.",
      story: "As an organization admin, I want a tenant-scoped dashboard so I can quickly understand today's operations.",
      actors: "Organization owner/admin; staff sees only permitted summary if approved.",
      reviewNote: "Confirmed: first-release dashboard shows operational appointment and workload metrics only. Do not display revenue until payment and revenue definitions are approved.",
      flow: "Dashboard route → summary API → authorized query → stored-procedure aggregate(s) → typed summary DTO → accessible cards/charts.",
      state: "Loading → Summary; no qualifying appointments → Empty summary; API failure → Error with retry.",
      endpoint: "GET /api/v1/dashboard/summary?date=&locationId=",
      request: "{ date, locationId? } with tenant inferred from identity.",
      response: "{ date, appointmentCounts: { today, upcoming, completed, cancelled }, staffWorkload[], busiestServices[] }",
      procedure: "Proposed: usp_Dashboard_GetSummary; use bounded aggregate queries and appropriate tenant/date indexes.",
      sql: "Use tenant/location filters before grouping; define timezone boundaries for local business day; avoid counting cancelled/deleted records incorrectly.",
      repository: "Return a single dashboard projection; use multiple result sets only if justified and tested.",
      application: "Authorize dashboard scope and map local business date to UTC range consistently.",
      controller: "Expose summary read endpoint with strict date/location validation.",
      angular: "Load independently understandable cards, accessible chart labels/table fallback, date and location filters.",
      positive: ["Summary counts match appointments for selected organization/date.", "Location filter changes only authorized data."],
      negative: ["Reject invalid dates or foreign location IDs.", "Do not show global totals across tenants."],
      browser: ["Verify dashboard at a date with activity and with no activity.", "Check chart/table accessibility and mobile stacking.", "Change location/date and verify API-backed refresh."],
      acceptance: ["All numbers are tenant-scoped and timezone-correct.", "Dashboard query is bounded and performs as designed.", "No hardcoded demonstration figures appear as live data."],
      states: ["Loading: skeleton cards.", "Empty: zero-activity explanation.", "Validation: invalid date/location is handled.", "Success: KPIs and supporting details match response.", "Error: show retry without replacing failure with zero values."],
      interview: "How would you define a business day's SQL query range when organizations use different timezones?"
    },
    {
      id: "reports", number: "12", name: "Reports", phase: "insight",
      summary: "Analyze appointment and service demand trends; revenue reporting is deferred.",
      purpose: "Provide useful, filterable reports while keeping tenant boundaries and definitions of revenue explicit.",
      story: "As an organization admin, I want reports by service, staff, and time period so I can understand business activity.",
      actors: "Organization owner/admin; staff access is limited or absent pending policy.",
      reviewNote: "Confirmed: first-release dashboard is operational metrics only; no revenue. Core operational reports are appointments by staff, demand by service, and cancellations by date/status. Revenue/payment reports are deferred until payment, refunds, and revenue definitions are approved.",
      flow: "Report selection → API query → authorize tenant and range → reporting use case → aggregate stored procedure with joins/grouping → result DTO.",
      state: "Filter draft → Loading → Result / Empty / Error; changing filters refreshes result.",
      endpoint: "GET /api/v1/reports/appointments-by-staff?from=&to=&locationId=; GET /api/v1/reports/service-demand?from=&to=&locationId=; GET /api/v1/reports/cancellations?from=&to=&locationId=",
      request: "{ from, to, locationId?, page?, pageSize? }",
      response: "{ items: [{ label, appointmentCount, amount? }], totals, period, page?, pageSize?, totalCount? }",
      procedure: "Proposed: usp_Report_AppointmentCountByStaff, usp_Report_ServiceDemand, usp_Report_Cancellations. Revenue procedures are deferred.",
      sql: "Use INNER/LEFT JOIN intentionally, GROUP BY and HAVING only where business definition requires; tenant/date filters and indexed predicates first. Count cancellations consistently and exclude revenue until payment/refund semantics are approved.",
      repository: "Feature/report-specific query methods with bounded filters and typed result rows.",
      application: "Validate period/size; apply report permission; define metric semantics centrally.",
      controller: "Expose distinct report contracts and safe query bounds; no dynamic SQL from client-provided column names.",
      angular: "Report filters, chart with accessible table, pagination for details, explicit timezone/metric labels.",
      positive: ["Aggregates match independently verified sample queries in a dev database.", "Filters and pagination preserve totals and tenant scope."],
      negative: ["Reject excessive date range, invalid sort/filter, and unauthorized role/location."],
      browser: ["Run each supported report for a known period.", "Compare chart and table, test no-data period and mobile layout."],
      acceptance: ["Appointments-by-staff, service-demand, and cancellation report definitions are documented.", "Metric formulas and timezone boundaries are documented.", "Joins do not multiply counts unexpectedly.", "Reports are tenant-scoped and bounded.", "Revenue reports are excluded until payment semantics are approved."],
      states: ["Loading: indicate report calculation.", "Empty: distinguish no matching records from zero counts.", "Validation: show invalid period filters.", "Success: label metrics and timezone.", "Error: do not display stale results as current."],
      interview: "How can one-to-many joins inflate aggregate totals, and how would you detect or prevent it?"
    },
    {
      id: "notifications", number: "13", name: "Notifications", phase: "later",
      summary: "Provide appointment confirmations, changes, and reminders through a provider boundary.",
      purpose: "Communicate important appointment events without coupling booking transactions to an external provider.",
      story: "As a customer or staff member, I want timely appointment updates through approved channels.",
      actors: "Organization owner/staff; customer recipients after consent and channel policy are defined.",
      reviewNote: "Confirmed: defer in-app, email, and SMS notifications from the first core release. No successful booking response should imply that a customer was notified. Revisit channels, consent, privacy, and delivery policy after core booking/status flows are stable.",
      flow: "Committed appointment event → durable notification intent/outbox → background sender → provider abstraction → delivery result/retry state.",
      state: "Pending → Queued → Sent; retryable failure → RetryPending; permanent failure → Failed; read state applies to in-app item.",
      endpoint: "GET /api/v1/notifications; PATCH /api/v1/notifications/{id}/read; provider configuration is not exposed as public API.",
      request: "{ notificationId } for read operation; no client-supplied recipient authority.",
      response: "{ id, type, createdAtUtc, readAtUtc?, deliveryStatus? }",
      procedure: "Proposed: usp_Notification_GetPaged, usp_Notification_MarkRead, usp_NotificationOutbox_Enqueue/Update. Exact queue/outbox design is a later architecture decision.",
      sql: "Persist notification intent only after business transaction semantics are defined. Do not hold booking transaction open while calling email/SMS providers.",
      repository: "Persist/query in-app items or outbox via Dapper; provider sender is an infrastructure adapter.",
      application: "Map domain events to approved templates, recipients, consent, idempotency, and retry policy.",
      controller: "Expose only recipient-authorized notifications; avoid leaking message body or contact data.",
      angular: "In-app list, unread indicator, clear delivery/error states; do not simulate sent status.",
      positive: ["A confirmed event creates one idempotent notification intent.", "Authorized user can mark own in-app notification read."],
      negative: ["No SMS provider configured is not presented as SMS delivered.", "Reject foreign notification IDs and duplicate event processing."],
      browser: ["Inspect in-app state with approved API response.", "Verify no notification is rendered as sent when provider is unavailable."],
      acceptance: ["External send is decoupled from booking transaction.", "Provider failure/retry behavior is observable.", "SMS is not mandatory for initial MVP."],
      states: ["Loading: notification list indicator.", "Empty: no notifications message.", "Validation: read action targets only valid item.", "Success: status updates from API.", "Error: provider/delivery failure is visible without false success."],
      interview: "Why use an outbox or asynchronous queue rather than send email inside a booking transaction?"
    },
    {
      id: "payments", number: "14", name: "Payment status tracking", phase: "later",
      summary: "Record payment state without enabling an unapproved real-money integration.",
      purpose: "Allow an organization to see paid/unpaid/partial/refunded status when rules and reconciliation are defined.",
      story: "As an organization admin, I want to review payment status associated with an appointment without exposing payment secrets.",
      actors: "Organization owner/admin; payment processor integration deferred.",
      reviewNote: "Confirmed: defer all payment processing and payment-status tracking in the first core release. The service base price may be shown, but the application must not claim payment was collected. Define partial payment/refund/currency rules before later payment work.",
      flow: "Authorized payment-status action → validation → application use case → transaction records status/history → response; real processor path is a separate later integration.",
      state: "Unpaid → PartiallyPaid → Paid; Paid → Refunded only under an approved refund rule. Keep history rather than overwriting evidence.",
      endpoint: "GET /api/v1/appointments/{id}/payments; POST /api/v1/appointments/{id}/payment-records only if manual recordkeeping is approved.",
      request: "{ amount, method, reference? } — proposed only; never card PAN/CVV.",
      response: "{ paymentId, amount, status, method, recordedAtUtc }",
      procedure: "Proposed: usp_Payment_GetByAppointment and, if approved, usp_Payment_RecordManual; no provider procedure until integration is chosen.",
      sql: "Use decimal precision/currency explicitly, tenant scope, and immutable payment history. Define partial/refund/tax rules before constraints or revenue reporting.",
      repository: "Use Dapper for permitted payment records; do not persist payment card secrets.",
      application: "Validate currency/amount and authorized transition; reconcile provider webhook idempotently if a processor is later approved.",
      controller: "Protect payment endpoints and return only minimal permitted details.",
      angular: "Read-only status/history unless manual payment entry is explicitly approved.",
      positive: ["Authorized user reads payment status/history.", "Approved manual entry is recorded once and audited."],
      negative: ["Reject card data, invalid amount/status, foreign appointment, and unauthorized update."],
      browser: ["Verify status is labelled as recorded data, not a live gateway result.", "Confirm no card fields are present."],
      acceptance: ["No real payment is accepted in the core MVP unless securely configured.", "Sensitive payment credentials are never stored.", "Revenue metric definitions account for refunds/partial payments."],
      states: ["Loading: status/history indicator.", "Empty: no recorded payment.", "Validation: explain invalid amount/state.", "Success: display saved provider/manual status clearly.", "Error: never imply charge or refund succeeded without confirmation."],
      interview: "Why should payment state and payment-provider secrets be modeled separately?"
    },
    {
      id: "audit-logs", number: "15", name: "Audit logs", phase: "later",
      summary: "Record who changed important business data and when.",
      purpose: "Support accountability, incident investigation, and review of appointment lifecycle changes.",
      story: "As an organization admin, I want to inspect a tenant-scoped audit history so I can understand significant changes.",
      actors: "Organization owner/admin; platform access deferred.",
      reviewNote: "Confirmed: persist audit events from the beginning for organization setup, service/staff/customer mutations, appointment creation, and status changes. Defer the searchable audit viewer UI until after core workflows work. Audit capture is not optional, and records must not cascade-delete.",
      flow: "Business command transaction → audit record written with actor and tenant → admin query → Dapper paged procedure → redacted DTO.",
      state: "Events are append-only; corrections occur as new events, not edits to history.",
      endpoint: "GET /api/v1/audit-logs?from=&to=&actorId=&entityType=&page=&pageSize=",
      request: "{ fromUtc, toUtc, actorId?, entityType?, page, pageSize }",
      response: "{ items: [{ id, occurredAtUtc, actorDisplayName, action, entityType, entityId, summary }], page, pageSize, totalCount }",
      procedure: "Proposed: usp_AuditLog_GetPaged; inserts are performed only by trusted application/database operations.",
      sql: "Append-only permissions and tenant-scoped indexes; never cascade delete audit records. Minimize/redact personal data in detail payloads.",
      repository: "Read paginated audit events via Dapper; write through transaction-aware feature repositories.",
      application: "Define auditable actions and redaction policy; ensure actor and organization identity are server-derived.",
      controller: "Owner/admin-only read policy; no public mutation endpoint.",
      angular: "Filterable accessible table, event detail panel, safe values and timestamps.",
      positive: ["Successful sensitive mutation has actor, tenant, action, entity, and timestamp.", "Admin reads only own tenant's events."],
      negative: ["Audit read for another tenant is denied.", "User cannot edit/delete an audit event through API."],
      browser: ["Perform an audited action and find its event.", "Filter by actor/date and inspect safe details."],
      acceptance: ["Important changes are audited in the same transaction when atomicity is required.", "Audit data is retained and cannot be cascaded away.", "Secrets and unnecessary personal data are not logged."],
      states: ["Loading: event table skeleton.", "Empty: no matching audit events.", "Validation: invalid date range feedback.", "Success: ordered events with pagination.", "Error: retry; never silently present incomplete audit history."],
      interview: "Which operations should be audited, and how do you avoid leaking secrets through audit payloads?"
    },
    {
      id: "subscriptions", number: "16", name: "SaaS subscriptions", phase: "later",
      summary: "Plan model, trial, and usage limits for a future commercial SaaS phase.",
      purpose: "Describe how subscription status and entitlements might constrain a tenant after the core product domain is stable.",
      story: "As a platform operator, I want to define plans and tenant entitlements so commercial limits can be enforced consistently.",
      actors: "Super Admin/platform operator; organization owner for read-only subscription details. Both are later-phase roles.",
      flow: "Provider event or platform action → verify/idempotently apply subscription state → entitlement service → protected operation checks limit → audit.",
      state: "Trial → Active → PastDue/Suspended/Cancelled/Expired according to commercial policy; statuses and transitions remain proposals.",
      endpoint: "Future: GET /api/v1/organization/subscription; platform-only plan management routes are not part of initial MVP.",
      request: "No final request DTO until plans, limits, trial, billing, and provider are selected.",
      response: "Future summary may include plan, status, period end, and usage; never expose payment credentials.",
      procedure: "Future proposals: usp_Subscription_GetForOrganization, usp_Plans_GetActive, usp_Entitlement_Check; provider-specific persistence is undecided.",
      sql: "Use effective-dated subscription history and tenant-scoped entitlement checks; define consistency and failure policy before enforcement.",
      repository: "No subscription repository in the core slice unless required for a documented placeholder.",
      application: "Keep entitlement decisions behind an explicit service; avoid scattered hard-coded plan checks.",
      controller: "Separate platform administration policy from tenant owner access.",
      angular: "No payment UI until plans and billing requirements are approved.",
      positive: ["Future entitlement is evaluated for the correct organization.", "Provider event can be safely replayed once idempotency is designed."],
      negative: ["Tenant cannot read/update another organization's plan.", "Unknown provider event or plan does not grant access by default."],
      browser: ["Prototype only: clearly label any pricing or usage visuals as non-live."],
      acceptance: ["Commercial policy and provider are approved before implementation.", "Core booking remains correct if subscription provider is unavailable.", "No subscription limits are silently invented."],
      states: ["Loading: show retrieved plan status.", "Empty: no subscription configured.", "Validation: display policy issue without changing entitlement.", "Success: reflect confirmed provider/platform state.", "Error: fail according to an explicitly approved availability policy."],
      interview: "How would you keep subscription entitlement checks consistent without coupling every feature to a billing provider?"
    },
    {
      id: "production-deployment", number: "17", name: "Production deployment", phase: "later",
      summary: "Build, configure, release, monitor, and recover the product safely.",
      purpose: "Move a verified application from local development to a controlled, observable production environment.",
      story: "As the maintainer, I want repeatable deployment and recovery steps so releases are secure and reversible.",
      actors: "Developer/release operator; production users as recipients.",
      flow: "Reviewed commit → CI build/test → artifact → environment configuration/secrets → deployment → health/smoke checks → observe → rollback if gate fails.",
      state: "Draft → Built → Tested → Deployed → Verified; failure → RolledBack/Investigating.",
      endpoint: "GET /health/live and /health/ready (proposed readiness semantics); deployment-specific routes are not public application features.",
      request: "Deployment inputs come from protected environment configuration, never committed secrets.",
      response: "Build/test/deployment status and health checks; do not expose sensitive diagnostics publicly.",
      procedure: "Database migration scripts are reviewed and applied through a controlled release process; no automatic destructive production schema change.",
      sql: "Plan backup/restore, migration order, least-privilege app login, TLS, indexing, monitoring, and rollback compatibility.",
      repository: "No new data repository; confirm connection resilience, timeouts, structured logs, and health checks.",
      application: "Use environment-specific options, secret providers, exception handling, and graceful shutdown.",
      controller: "Restrict health details; configure HTTPS, CORS allowlist, authentication, and rate policies.",
      angular: "Build production assets with environment-safe API configuration and no embedded secrets.",
      positive: ["Clean build/test and deployment smoke tests succeed.", "Rollback/restore procedure is rehearsed in non-production."],
      negative: ["Missing secret, failed health gate, or incompatible migration blocks release.", "No public endpoint reveals stack traces/secrets."],
      browser: ["Smoke-test login and core booking flow in staging.", "Verify responsive layout and API origin/configuration."],
      acceptance: ["CI verifies required tests/builds.", "Secrets are externalized; TLS and CORS are explicit.", "Backup, monitoring, and rollback are documented and rehearsed."],
      states: ["Loading: deployment progress is observable.", "Empty: no release history is shown as healthy.", "Validation: preflight checks fail fast.", "Success: release passes smoke/health gates.", "Error: halt/rollback and preserve actionable logs."],
      interview: "How do you design a database migration and application release so rollback remains possible?"
    }
  ];

  const escapeHtml = (value) => String(value).replace(/[&<>"']/g, (char) => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  })[char]);
  const list = (items) => `<ul>${items.map((item) => `<li>${escapeHtml(item)}</li>`).join("")}</ul>`;
  const box = (title, content) => `<section class="spec-section"><h2>${title}</h2>${content}</section>`;
  const code = (text) => `<pre class="code-sample">${escapeHtml(text)}</pre>`;

  const screens = {
    "organization-setup": {
      active: "Overview", title: "Workspace setup", description: "Finish your business profile before inviting the team.",
      body: `<div class="screen-tabs"><span class="screen-tab active">Business profile</span><span class="screen-tab">Locations</span><span class="screen-tab">Working hours</span></div>
        <div class="screen-card"><div class="screen-card-title">Organization details <span class="screen-badge purple">SETUP</span></div><div class="screen-form-grid">
          <div class="screen-field"><label>BUSINESS NAME</label><span>Harbor Wellness <small class="table-secondary">DEMO ONLY</small></span></div><div class="screen-field"><label>BUSINESS TYPE</label><span>Wellness studio</span></div>
          <div class="screen-field"><label>BUSINESS EMAIL</label><span>hello@example.test</span></div><div class="screen-field"><label>TIMEZONE</label><span>Asia/Kolkata · UTC+05:30</span></div>
          <div class="screen-field full"><label>PRIMARY LOCATION</label><span>Central Studio · Example address</span></div></div><div class="screen-actions"><button class="screen-button">Save profile</button><button class="screen-button outline">Add another location</button></div></div>
        <div class="screen-two-col" style="margin-top:10px"><div class="screen-card"><div class="screen-card-title">Weekly hours <span class="screen-badge">Configured</span></div><div class="screen-row"><span>Mon – Fri</span><strong>09:00 – 18:00</strong></div><div class="screen-row"><span>Saturday</span><strong>10:00 – 14:00</strong></div><div class="screen-row"><span>Sunday</span><strong>Closed</strong></div></div><div class="screen-card"><div class="screen-card-title">Setup progress</div><div class="screen-row"><span>Business profile</span><span>✓</span></div><div class="screen-row"><span>Location & hours</span><span>In progress</span></div><div class="screen-row"><span>Invite your team</span><span>Next</span></div></div></div>`
    },
    "service-management": {
      active: "Services", title: "Services", description: "Manage what customers can book at each location.",
      body: `<div class="screen-toolbar"><span class="screen-filter">⌕ Search services</span><span class="screen-filter">All locations⌄</span><span class="screen-filter">Active⌄</span><button class="screen-button">＋ Add service</button></div>
        <div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Service</th><th>Duration</th><th>Price</th><th>Location</th><th>Status</th><th></th></tr></thead><tbody>
        <tr><td><span class="table-primary">Initial consultation</span><span class="table-secondary">SERVICE · DEMO</span></td><td>45 min</td><td>₹1,200</td><td>Central Studio</td><td><span class="screen-badge">Active</span></td><td>•••</td></tr>
        <tr><td><span class="table-primary">Wellness session</span><span class="table-secondary">SERVICE · DEMO</span></td><td>60 min</td><td>₹1,800</td><td>Central Studio</td><td><span class="screen-badge">Active</span></td><td>•••</td></tr>
        <tr><td><span class="table-primary">Follow-up visit</span><span class="table-secondary">SERVICE · DEMO</span></td><td>30 min</td><td>₹750</td><td>North Studio</td><td><span class="screen-badge neutral">Inactive</span></td><td>•••</td></tr>
        </tbody></table></div><p class="preview-table-note">Demonstration rows only · final Angular screen will use paged API results.</p>`
    },
    "staff-management": {
      active: "Team", title: "Team", description: "Manage staff profiles, locations, and service assignments.",
      body: `<div class="screen-toolbar"><span class="screen-filter">⌕ Search team</span><span class="screen-filter">All locations⌄</span><span class="screen-filter">Status⌄</span><button class="screen-button">＋ Add team member</button></div>
        <div class="screen-kpis"><div class="screen-kpi"><span>TEAM MEMBERS</span><strong>08</strong><em>DEMO SUMMARY</em></div><div class="screen-kpi"><span>ACTIVE TODAY</span><strong>06</strong><em>DEMO SUMMARY</em></div><div class="screen-kpi"><span>OPEN INVITATIONS</span><strong>02</strong><em>DEMO SUMMARY</em></div></div>
        <div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Team member</th><th>Location</th><th>Services</th><th>Appointments today</th><th>Status</th></tr></thead><tbody>
        <tr><td><span class="screen-person"><i class="preview-avatar">AM</i><span><strong>Alex Morgan</strong><small>alex@example.test · demo</small></span></span></td><td>Central Studio</td><td>Consultation, Wellness</td><td>04</td><td><span class="screen-badge">Active</span></td></tr>
        <tr><td><span class="screen-person"><i class="preview-avatar">SK</i><span><strong>Sam Kim</strong><small>sam@example.test · demo</small></span></span></td><td>North Studio</td><td>Follow-up</td><td>03</td><td><span class="screen-badge">Active</span></td></tr>
        </tbody></table></div>`
    },
    "customer-management": {
      active: "Customers", title: "Customers", description: "Find customer records and keep contact details current.",
      body: `<div class="screen-toolbar"><span class="screen-filter">⌕ Search name, email, phone</span><span class="screen-filter">All customers⌄</span><button class="screen-button">＋ Add customer</button></div>
        <div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Customer</th><th>Contact</th><th>Last visit</th><th>Appointments</th><th>Status</th><th></th></tr></thead><tbody>
        <tr><td><span class="table-primary">Jordan Lee</span><span class="table-secondary">CUSTOMER · DEMO</span></td><td>jordan@example.test</td><td>Dec 12</td><td>06</td><td><span class="screen-badge">Active</span></td><td>•••</td></tr>
        <tr><td><span class="table-primary">Taylor Reed</span><span class="table-secondary">CUSTOMER · DEMO</span></td><td>taylor@example.test</td><td>Dec 09</td><td>03</td><td><span class="screen-badge">Active</span></td><td>•••</td></tr>
        </tbody></table></div><div class="screen-notice">Customer accounts and self-service login are not part of this first core release.</div>`
    },
    "staff-schedule": {
      active: "Schedule", title: "Team availability", description: "Set recurring hours, breaks, exceptions, and time off.",
      body: `<div class="screen-toolbar"><span class="screen-filter">Alex Morgan⌄</span><span class="screen-filter">Central Studio⌄</span><span class="screen-filter">Week of Dec 14⌄</span><button class="screen-button">Save schedule</button></div>
        <div class="screen-notice"><strong>Location hours · DEMO:</strong> Mon–Fri 08:00–18:00 · Sat 09:00–14:00 · Sun closed. Bookable time is the overlap of location hours and this staff schedule, less breaks, leave, and existing appointments.</div>
        <div class="screen-card"><div class="screen-card-title">Staff weekly schedule <span class="screen-badge purple">DEMO VIEW</span></div><div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Day</th><th>Working hours</th><th>Break</th><th>Availability</th></tr></thead><tbody>
        <tr><td class="table-primary">Monday</td><td>09:00 – 17:00</td><td>12:30 – 13:00</td><td><span class="screen-badge">Available</span></td></tr><tr><td class="table-primary">Tuesday</td><td>09:00 – 17:00</td><td>12:30 – 13:00</td><td><span class="screen-badge">Available</span></td></tr><tr><td class="table-primary">Wednesday</td><td>10:00 – 18:00</td><td>13:00 – 13:30</td><td><span class="screen-badge">Available</span></td></tr><tr><td class="table-primary">Thursday</td><td>09:00 – 17:00</td><td>12:30 – 13:00</td><td><span class="screen-badge">Available</span></td></tr><tr><td class="table-primary">Friday</td><td>09:00 – 15:00</td><td>12:00 – 12:30</td><td><span class="screen-badge">Available</span></td></tr><tr><td class="table-primary">Saturday</td><td>—</td><td>—</td><td><span class="screen-badge neutral">Day off</span></td></tr>
        </tbody></table></div><div class="screen-actions"><button class="screen-button light">＋ Add time off</button><button class="screen-button outline">Add exception</button></div></div>`
    },
    "appointment-booking": {
      active: "Appointments", title: "New appointment", description: "Choose an eligible service, team member, customer, and available time.",
      body: `<div class="screen-progress"><span class="screen-step"><i>✓</i> Service</span><span class="screen-step-line"></span><span class="screen-step"><i>✓</i> Team</span><span class="screen-step-line"></span><span class="screen-step active"><i>3</i> Time</span><span class="screen-step-line"></span><span class="screen-step"><i>4</i> Customer</span><span class="screen-step-line"></span><span class="screen-step"><i>5</i> Review</span></div>
        <div class="screen-two-col"><div class="screen-stack"><div class="screen-card"><div class="screen-card-title">Selected service <span class="screen-badge purple">DEMO</span></div><div class="screen-row"><span>Wellness session · 60 min</span><strong>₹1,800</strong></div><div class="screen-row"><span>Location</span><strong>Central Studio</strong></div><div class="screen-row"><span>Team member</span><strong>Alex Morgan</strong></div></div>
        <div class="screen-card"><div class="screen-card-title">Available times · Thursday, Dec 17</div><div class="screen-slots"><span class="screen-slot">09:00</span><span class="screen-slot">10:00</span><span class="screen-slot selected">11:00</span><span class="screen-slot">13:30</span><span class="screen-slot">14:30</span><span class="screen-slot">15:30</span><span class="screen-slot">16:00</span><span class="screen-slot">16:30</span></div></div></div>
        <div class="screen-card"><div class="screen-card-title">Customer <span class="screen-badge">REQUIRED</span></div><span class="screen-filter">⌕ Find a customer by name, email or phone</span><div class="screen-person" style="margin-top:10px"><i class="preview-avatar">JL</i><span><strong>Jordan Lee</strong><small>jordan@example.test · DEMO CUSTOMER</small></span></div><div class="screen-actions"><button class="screen-button light">＋ Add customer</button></div><div class="screen-notice">Adding a customer returns here and keeps your selected appointment details.</div><div class="screen-row"><span>Start · Dec 17 · 11:00</span><strong>60 min</strong></div><div class="screen-row"><span>Service price</span><strong>₹1,800</strong></div><div class="screen-notice">Time and price are revalidated by the server before booking.</div><button class="screen-button">Review appointment</button></div></div>`
    },
    "appointment-list": {
      active: "Appointments", title: "Appointments", description: "A focused view of the team's schedule and booking status.",
      body: `<div class="screen-tabs"><span class="screen-tab active">Day timeline</span><span class="screen-tab">Week</span><span class="screen-tab">List</span></div><div class="screen-toolbar"><span class="screen-filter">Thursday, Dec 17 · Central Studio⌄</span><span class="screen-filter">All team⌄</span><span class="screen-filter">All statuses⌄</span><button class="screen-button">＋ New appointment</button></div><div class="screen-notice">One chronological timeline for the selected location · staff is shown on each appointment and can be filtered.</div>
        <div class="screen-kpis"><div class="screen-kpi"><span>APPOINTMENTS</span><strong>12</strong><em>DEMO DATA</em></div><div class="screen-kpi"><span>CONFIRMED</span><strong>09</strong><em>DEMO DATA</em></div><div class="screen-kpi"><span>AVAILABLE SLOTS</span><strong>07</strong><em>DEMO DATA</em></div></div>
        <div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Time</th><th>Customer</th><th>Service</th><th>Team member</th><th>Status</th></tr></thead><tbody>
        <tr><td class="table-primary">09:00</td><td>Jordan Lee</td><td>Initial consultation</td><td>Alex Morgan</td><td><span class="screen-badge">Confirmed</span></td></tr><tr><td class="table-primary">10:30</td><td>Taylor Reed</td><td>Wellness session</td><td>Sam Kim</td><td><span class="screen-badge pending">Pending</span></td></tr><tr><td class="table-primary">11:00</td><td>Casey Park</td><td>Follow-up visit</td><td>Alex Morgan</td><td><span class="screen-badge">Confirmed</span></td></tr>
        </tbody></table></div>`
    },
    "appointment-status": {
      active: "Appointments", title: "Appointment details", description: "Review the booking and take the next permitted action.",
      body: `<div class="screen-toolbar"><span class="screen-filter">← Back to appointments</span><span class="screen-badge pending">Pending confirmation</span><button class="screen-button">Confirm appointment</button></div>
        <div class="screen-two-col"><div class="screen-stack"><div class="screen-card"><div class="screen-card-title">Appointment · DEMO RECORD <span class="screen-badge purple">AP-1048</span></div><div class="screen-row"><span>Service</span><strong>Wellness session · 60 min</strong></div><div class="screen-row"><span>Date & time</span><strong>Thu, Dec 17 · 11:00</strong></div><div class="screen-row"><span>Location</span><strong>Central Studio</strong></div><div class="screen-row"><span>Price</span><strong>₹1,800</strong></div><div class="screen-actions"><button class="screen-button">Confirm</button><button class="screen-button outline">Reschedule</button><button class="screen-button outline">Cancel</button></div></div>
        <div class="screen-card"><div class="screen-card-title">Customer</div><div class="screen-person"><i class="preview-avatar">JL</i><span><strong>Jordan Lee</strong><small>jordan@example.test · demo</small></span></div></div></div>
        <div class="screen-card"><div class="screen-card-title">Status history</div><div class="screen-timeline"><div class="timeline-item"><i class="timeline-dot"></i><span><strong>Appointment created</strong>Today · by Demo Admin</span></div><div class="timeline-item"><i class="timeline-dot"></i><span><strong>Pending confirmation</strong>Awaiting owner action</span></div></div><div class="screen-notice">Actions and transitions are authorized and validated by the API.</div></div></div>`
    },
    "authentication": {
      active: "Settings", title: "Sign in", description: "Owner and staff access to the organization workspace.",
      body: `<div class="preview-auth"><div class="preview-auth-card"><div class="preview-brand"><i class="preview-brand-mark">A</i> AppointmentHub</div><div class="screen-kicker">WELCOME BACK</div><h3>Sign in to your workspace</h3><p>Use your organization account to continue.</p><div class="screen-field"><label>EMAIL ADDRESS</label><span>you@example.com</span></div><div class="screen-field"><label>PASSWORD</label><span>••••••••••••</span></div><div class="screen-row"><span>Remember this device</span><span>Forgot password?</span></div><div class="screen-actions"><button class="screen-button">Sign in</button></div><p class="preview-table-note">Static preview only · no credentials or authentication are accepted here.</p></div></div>`
    },
    "authorization": {
      active: "Settings", title: "Roles & permissions", description: "Review role access; API policies remain authoritative.",
      body: `<div class="screen-toolbar"><span class="screen-filter">Organization roles</span><button class="screen-button outline">View policy notes</button></div><div class="screen-card"><div class="screen-card-title">Core role matrix <span class="screen-badge purple">PROPOSED</span></div><div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Capability</th><th>Owner / admin</th><th>Staff</th><th>Customer</th></tr></thead><tbody>
        <tr><td class="table-primary">Manage organization settings</td><td>Allowed</td><td>—</td><td>Deferred</td></tr><tr><td class="table-primary">Manage services and team</td><td>Allowed</td><td>Limited</td><td>—</td></tr><tr><td class="table-primary">View assigned appointments</td><td>Allowed</td><td>Allowed</td><td>Deferred</td></tr><tr><td class="table-primary">Manage billing</td><td>Later</td><td>—</td><td>—</td></tr>
        </tbody></table></div><div class="screen-notice">Hiding a menu item is not authorization. Every operation must be checked by the API and tenant-scoped data layer.</div></div>`
    },
    "dashboard": {
      active: "Overview", title: "Good morning, Alex", description: "Here's what's happening at your organization today.",
      body: `<div class="screen-toolbar"><span class="screen-filter">Thursday, Dec 17⌄</span><span class="screen-filter">All locations⌄</span><span class="screen-badge purple">DEMO DATA</span></div><div class="screen-kpis"><div class="screen-kpi"><span>TODAY'S BOOKINGS</span><strong>24</strong><em>+3 vs. last Thursday</em></div><div class="screen-kpi"><span>COMPLETED</span><strong>11</strong><em>DEMO SUMMARY</em></div><div class="screen-kpi"><span>CANCELLED</span><strong>02</strong><em>DEMO SUMMARY</em></div></div>
        <div class="screen-two-col"><div class="screen-card"><div class="screen-card-title">Appointments this week <span class="screen-filter">This week⌄</span></div><div class="screen-bars">${[52,70,44,86,63,38,55].map((height,index)=>`<div class="screen-bar-group"><i class="screen-bar${index===3?' alt':''}" style="height:${height}%"></i><span class="screen-bar-label">${["M","T","W","T","F","S","S"][index]}</span></div>`).join("")}</div></div><div class="screen-card"><div class="screen-card-title">Today's schedule <span class="screen-badge">12 upcoming</span></div><div class="screen-row"><span>10:30 · Taylor Reed</span><strong>Wellness</strong></div><div class="screen-row"><span>11:00 · Casey Park</span><strong>Follow-up</strong></div><div class="screen-row"><span>11:30 · Jordan Lee</span><strong>Consultation</strong></div></div></div>`
    },
    "reports": {
      active: "Reports", title: "Reports", description: "Understand service demand and appointment trends.",
      body: `<div class="screen-tabs"><span class="screen-tab active">Service demand</span><span class="screen-tab">By staff</span><span class="screen-tab">Cancellations</span></div><div class="screen-toolbar"><span class="screen-filter">Dec 1 – Dec 17⌄</span><span class="screen-filter">All locations⌄</span><span class="screen-badge purple">DEMO DATA</span></div><div class="screen-kpis"><div class="screen-kpi"><span>APPOINTMENTS</span><strong>186</strong><em>DEMO TOTAL</em></div><div class="screen-kpi"><span>COMPLETED</span><strong>154</strong><em>DEMO TOTAL</em></div><div class="screen-kpi"><span>CANCELLED</span><strong>12</strong><em>DEMO TOTAL</em></div></div>
        <div class="screen-two-col"><div class="screen-card"><div class="screen-card-title">Demand by service <span class="screen-badge purple">ILLUSTRATIVE</span></div><div class="screen-bars">${[80,58,43,30,18].map((height,index)=>`<div class="screen-bar-group"><i class="screen-bar${index===1?' alt':''}" style="height:${height}%"></i><span class="screen-bar-label">${["Initial","Wellness","Follow-up","Coaching","Other"][index]}</span></div>`).join("")}</div></div><div class="screen-card"><div class="screen-card-title">Top services</div><div class="screen-row"><span>Initial consultation</span><strong>54</strong></div><div class="screen-row"><span>Wellness session</span><strong>42</strong></div><div class="screen-row"><span>Follow-up visit</span><strong>31</strong></div><p class="preview-table-note">Metric definitions and revenue rules require approval.</p></div></div>`
    },
    "notifications": {
      active: "Inbox", title: "Notifications", description: "Important updates for your organization.",
      body: `<div class="screen-tabs"><span class="screen-tab active">All</span><span class="screen-tab">Unread <b>3</b></span><span class="screen-tab">System</span></div><div class="screen-card"><div class="screen-row"><span class="screen-person"><i class="preview-avatar">✓</i><span><strong>Appointment confirmed</strong><small>Jordan Lee · Wellness session · 10 minutes ago · DEMO</small></span></span><span class="screen-badge">New</span></div>
        <div class="screen-row"><span class="screen-person"><i class="preview-avatar">↻</i><span><strong>Appointment rescheduled</strong><small>Casey Park · Follow-up visit · 1 hour ago · DEMO</small></span></span><span class="screen-badge">New</span></div>
        <div class="screen-row"><span class="screen-person"><i class="preview-avatar">!</i><span><strong>Schedule updated</strong><small>Alex Morgan · Central Studio · Yesterday · DEMO</small></span></span><span class="screen-badge neutral">Read</span></div>
        <div class="screen-row"><span class="screen-person"><i class="preview-avatar">✉</i><span><strong>Email delivery pending</strong><small>Provider is not connected in this preview.</small></span></span><span class="screen-badge pending">Pending</span></div></div>`
    },
    "payments": {
      active: "Appointments", title: "Payment records", description: "Review payment status; no real payment processing is connected.",
      body: `<div class="screen-notice"><strong>Payment provider not connected.</strong> This screen is for approved status tracking only; no charge or refund can be made from this preview.</div><div class="screen-toolbar"><span class="screen-filter">⌕ Search appointment</span><span class="screen-filter">All statuses⌄</span><span class="screen-filter">This month⌄</span></div>
        <div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Appointment</th><th>Customer</th><th>Amount</th><th>Method</th><th>Status</th><th>Recorded</th></tr></thead><tbody>
        <tr><td><span class="table-primary">AP-1048</span><span class="table-secondary">DEMO RECORD</span></td><td>Jordan Lee</td><td>₹1,800</td><td>In person</td><td><span class="screen-badge">Paid</span></td><td>Dec 17</td></tr><tr><td><span class="table-primary">AP-1047</span><span class="table-secondary">DEMO RECORD</span></td><td>Taylor Reed</td><td>₹750</td><td>—</td><td><span class="screen-badge pending">Unpaid</span></td><td>Dec 16</td></tr><tr><td><span class="table-primary">AP-1039</span><span class="table-secondary">DEMO RECORD</span></td><td>Casey Park</td><td>₹1,200</td><td>In person</td><td><span class="screen-badge neutral">Refunded</span></td><td>Dec 13</td></tr>
        </tbody></table></div>`
    },
    "audit-logs": {
      active: "Settings", title: "Activity log", description: "A searchable, read-only record of important changes.",
      body: `<div class="screen-toolbar"><span class="screen-filter">Last 30 days⌄</span><span class="screen-filter">All team members⌄</span><span class="screen-filter">All activity⌄</span><span class="screen-filter">⌕ Search records</span></div><div class="screen-table-wrap"><table class="screen-table"><thead><tr><th>Activity</th><th>Actor</th><th>Record</th><th>Date & time</th></tr></thead><tbody>
        <tr><td><span class="table-primary">Appointment confirmed</span><span class="table-secondary">STATUS CHANGE · DEMO</span></td><td>Alex Morgan</td><td>AP-1048</td><td>Today, 10:42</td></tr><tr><td><span class="table-primary">Service updated</span><span class="table-secondary">SERVICE · DEMO</span></td><td>Demo Admin</td><td>Wellness session</td><td>Today, 09:16</td></tr><tr><td><span class="table-primary">Staff schedule changed</span><span class="table-secondary">SCHEDULE · DEMO</span></td><td>Demo Admin</td><td>Alex Morgan</td><td>Yesterday, 16:21</td></tr>
        </tbody></table></div><p class="preview-table-note">Read-only preview · sensitive values are intentionally omitted.</p>`
    },
    "subscriptions": {
      active: "Settings", title: "Plan & usage", description: "Subscription management is planned for a later SaaS phase.",
      body: `<div class="screen-notice">Preview only · plan limits and billing are not active in the core release.</div><div class="screen-two-col"><div class="screen-card"><div class="screen-card-title">Current plan <span class="screen-badge purple">DEMO</span></div><div class="screen-kicker">GROWTH · ILLUSTRATIVE</div><h3 style="margin:5px 0;color:#25304c">Team plan</h3><p class="screen-card-subtitle">A future plan summary; no charge is configured.</p><div class="screen-row"><span>Team members</span><strong>8 / 15</strong></div><div class="screen-row"><span>Locations</span><strong>2 / 3</strong></div><div class="screen-row"><span>Appointments</span><strong>186 / 500</strong></div><button class="screen-button outline">Manage plan · not active</button></div><div class="screen-card"><div class="screen-card-title">Subscription details</div><div class="screen-row"><span>Status</span><span class="screen-badge neutral">Not connected</span></div><div class="screen-row"><span>Billing provider</span><strong>Not selected</strong></div><div class="screen-row"><span>Next renewal</span><strong>Not applicable</strong></div><div class="screen-notice">Commercial policy must be approved before entitlement enforcement.</div></div></div>`
    },
    "production-deployment": {
      active: "Settings", title: "Release readiness", description: "A future operator view for verified release and health gates.",
      body: `<div class="screen-notice">Documentation preview only · this is not a live deployment console.</div><div class="screen-kpis"><div class="screen-kpi"><span>BUILD</span><strong>Ready</strong><em>DEMO STATUS</em></div><div class="screen-kpi"><span>TESTS</span><strong>Passed</strong><em>DEMO STATUS</em></div><div class="screen-kpi"><span>ENVIRONMENT</span><strong>Staging</strong><em>DEMO STATUS</em></div></div><div class="screen-card"><div class="screen-card-title">Release checklist <span class="screen-badge purple">ILLUSTRATIVE</span></div><div class="screen-row"><span>API and Angular build artifacts</span><span class="screen-badge">Ready</span></div><div class="screen-row"><span>Database migration reviewed</span><span class="screen-badge">Ready</span></div><div class="screen-row"><span>Secrets configured outside source</span><span class="screen-badge">Ready</span></div><div class="screen-row"><span>Health and smoke tests</span><span class="screen-badge pending">Review</span></div><div class="screen-row"><span>Backup and rollback rehearsal</span><span class="screen-badge pending">Review</span></div></div>`
    }
  };

  function renderProductPreview(feature) {
    const screen = screens[feature.id];
    if (!screen) return "";
    if (feature.id === "authentication") {
      return `<div class="product-preview"><div class="preview-banner"><span>Demo preview · no credentials accepted</span><span>Responsive screen</span></div>${screen.body}</div>`;
    }
    const navItems = ["Overview", "Appointments", "Services", "Team", "Customers", "Schedule", "Reports", "Inbox", "Settings"];
    const nav = navItems.map((item) => `<div class="preview-nav${screen.active === item ? " active" : ""}"><i></i>${item}</div>`).join("");
    return `<div class="product-preview"><div class="preview-banner"><span>Demo preview · illustrative data · not connected to an API</span><span>Responsive product screen</span></div>
      <div class="preview-app"><aside class="preview-sidebar"><div class="preview-brand"><i class="preview-brand-mark">A</i> AppointmentHub</div><div class="preview-org">Harbor Wellness<small>DEMO ORGANIZATION · Central Studio</small></div><div class="preview-nav-label">WORKSPACE</div>${nav}<div class="preview-help">Help center · Account</div></aside>
      <section class="preview-main"><header class="preview-topbar"><span class="preview-search">⌕ Search this workspace</span><span class="preview-user">Demo Admin <i class="preview-avatar">DA</i></span></header>
      <div class="preview-content"><div class="screen-heading"><div><div class="screen-kicker">HARBOR WELLNESS · DEMO</div><h3>${escapeHtml(screen.title)}</h3><p>${escapeHtml(screen.description)}</p></div><span class="screen-badge purple">PREVIEW</span></div>${screen.body}</div></section></div></div>`;
  }

  function renderRoadmap() {
    const grid = document.getElementById("feature-grid");
    if (!grid) return;
    const search = document.getElementById("feature-search");
    const filter = document.getElementById("phase-filter");
    const count = document.getElementById("feature-count");
    const labels = { core: "Core operations", security: "Identity & access", insight: "Insights & engagement", later: "Later SaaS / release" };
    const update = () => {
      const query = search.value.trim().toLowerCase();
      const phase = filter.value;
      const matches = features.filter((feature) => {
        const text = `${feature.name} ${feature.summary} ${feature.purpose}`.toLowerCase();
        return (phase === "all" || feature.phase === phase) && (!query || text.includes(query));
      });
      grid.innerHTML = matches.map((feature) => `<a class="feature-card" href="features/${feature.id}.html">
        <div class="feature-topline"><span class="feature-number">FEATURE ${feature.number}</span><span class="status-pill">Planned</span></div>
        <h3>${escapeHtml(feature.name)}</h3><p>${escapeHtml(feature.summary)}</p>
        <div class="feature-meta"><span class="phase-pill">${escapeHtml(labels[feature.phase])}</span></div>
      </a>`).join("");
      count.textContent = `${matches.length} of ${features.length} planned feature specifications shown.`;
      if (matches.length === 0) grid.innerHTML = `<p class="muted small">No features match these filters.</p>`;
    };
    search.addEventListener("input", update);
    filter.addEventListener("change", update);
    update();
  }

  function renderFeature() {
    const target = document.getElementById("feature-spec");
    if (!target) return;
    const feature = features.find((item) => item.id === target.dataset.feature);
    if (!feature) {
      target.innerHTML = `<section class="spec-section"><h2>Feature specification unavailable</h2><p>Return to the MVP overview and select a listed feature.</p></section>`;
      return;
    }
    const index = features.indexOf(feature);
    const previous = features[index - 1];
    const next = features[index + 1];
    document.title = `Feature ${feature.number}: ${feature.name} | AppointmentHub`;
    document.getElementById("feature-heading").textContent = feature.name;
    document.getElementById("feature-summary").textContent = feature.summary;
    document.getElementById("feature-number").textContent = `FEATURE ${feature.number}`;
    const responsibilities = [
      ["Repository", feature.repository], ["Application", feature.application],
      ["Controller/API", feature.controller], ["Angular", feature.angular]
    ];
    target.innerHTML = `
      <div class="feature-meta-grid">
        <div class="meta-box"><span>Implementation status</span><strong>Planned</strong></div>
        <div class="meta-box"><span>Planning phase</span><strong>${escapeHtml(feature.phase)}</strong></div>
        <div class="meta-box"><span>Git commit</span><strong>Not started</strong></div>
        <div class="meta-box"><span>Screen design</span><strong>Approved baseline</strong></div>
      </div>
      ${box("Designed product screen", `<p>This is the intended responsive product UI. All names, counts, and records are clearly marked demonstration content. Controls are visual-only; no API is connected. The final Angular feature should implement this approved design using real API data.</p>${renderProductPreview(feature)}`)}
      ${box("Business purpose", `<p>${escapeHtml(feature.purpose)}</p><h3>User story</h3><p>${escapeHtml(feature.story)}</p><p><strong>Actors:</strong> ${escapeHtml(feature.actors)}</p>`)}
      ${feature.reviewNote ? box("Confirmed decisions", `<p>${escapeHtml(feature.reviewNote)}</p>`) : ""}
      ${box("User and API flow", `<img class="flow-diagram" src="../diagrams/request-flow.svg" alt="Shared Angular-to-API-to-Dapper-to-SQL Server request path."><div class="flow-line">${escapeHtml(feature.flow)}</div>${feature.id === "appointment-booking" ? `<img class="flow-diagram" src="../diagrams/booking-flow.svg" alt="Booking transaction revalidates rules and commits appointment, status history, and audit together.">` : ""}${feature.id === "appointment-status" ? `<img class="flow-diagram" src="../diagrams/appointment-states.svg" alt="Appointment status transitions; rescheduling keeps the same appointment and status while recording old and new times; NoShow is allowed after scheduled end.">` : ""}<h3>Proposed business-state model</h3><div class="flow-line">${escapeHtml(feature.state)}</div>`)}
      ${box("UI states and state diagram", `<img class="flow-diagram" src="../diagrams/ui-state-flow.svg" alt="Generic feature UI flow: initial state to loading, then success, empty, or error; invalid input enters validation and can return to loading."><div class="state-grid">${feature.states.map((item) => { const split = item.split(":"); return `<div class="state-chip"><strong>${escapeHtml(split[0])}</strong>${escapeHtml(split.slice(1).join(":").trim())}</div>`; }).join("")}</div>`)}
      ${box("Proposed API contract", `<p><strong>Endpoint:</strong> ${escapeHtml(feature.endpoint)}</p><h3>Request DTO / query</h3>${code(feature.request)}<h3>Response DTO</h3>${code(feature.response)}<p class="muted small">Contract is a discussion draft. IDs, field types, status codes, naming, and versioning require review before implementation.</p>`)}
      ${box("Database and Dapper plan", `<p><strong>Stored procedure proposal:</strong> ${escapeHtml(feature.procedure)}</p><p><strong>SQL rules:</strong> ${escapeHtml(feature.sql)}</p><p>Use Dapper with parameterized stored-procedure calls, CancellationToken, explicit connection/transaction lifecycle, safe nullable mapping, and surfaced SQL constraint/concurrency errors. Do not concatenate user input into SQL; do not use EF Core.</p>`)}
      ${box("Layer responsibilities", `<div class="responsibility-grid">${responsibilities.map(([name, text]) => `<div><strong>${escapeHtml(name)}</strong><span>${escapeHtml(text)}</span></div>`).join("")}</div>`)}
      ${box("Verification plan", `<h3>Positive API/Postman scenarios</h3>${list(feature.positive)}<h3>Negative API/Postman scenarios</h3>${list(feature.negative)}<h3>Browser test steps</h3>${list(feature.browser)}`)}
      ${box("Acceptance criteria", list(feature.acceptance))}
      ${box("Learning checkpoint", `<p><strong>Interview question:</strong> ${escapeHtml(feature.interview)}</p><p><strong>Implementation gate:</strong> run targeted tests, verify the SQL/API contract and desktop/mobile browser flow, explain debugging results, update this page, commit only after approval, then pause for explicit confirmation.</p>`)}
      ${box("Status and review", `<div class="status-strip"><span>Planned</span><span>Database Ready — not reached</span><span>API Ready — not reached</span><span>Postman Verified — not reached</span><span>Angular Ready — not reached</span><span>Browser Verified — not reached</span><span>Tests Passed — not reached</span><span>Committed — not reached</span><span>Production Ready — not reached</span></div><p class="muted small">This static specification is not a test result or implementation claim. All sample screens are illustrative and must never be treated as live API output.</p>`)}
      <div class="feature-pagination">${previous ? `<a href="${previous.id}.html">← ${escapeHtml(previous.name)}</a>` : `<span></span>`}${next ? `<a href="${next.id}.html">${escapeHtml(next.name)} →</a>` : `<a href="../index.html#roadmap">Back to overview ↑</a>`}</div>`;
  }

  renderRoadmap();
  renderFeature();
})();
