IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51110, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Organizations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR OBJECT_ID(N'dbo.OrganizationUsers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Locations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Services', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ServiceLocationOffers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffLocationAssignments', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffWorkSchedules', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffTimeOff', N'U') IS NULL
   OR OBJECT_ID(N'dbo.LocationBusinessHours', N'U') IS NULL
   OR OBJECT_ID(N'dbo.usp_Appointment_Create', N'P') IS NULL
BEGIN
    ;THROW 51111, 'Organization, staff, availability, service, and appointment migrations must be applied first.', 1;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Organizations')
      AND name = N'PublicSlug'
)
BEGIN
    ALTER TABLE dbo.Organizations
        ADD PublicSlug AS
            CONVERT(NVARCHAR(32), CONCAT(N'org-', CONVERT(NVARCHAR(20), OrganizationId)))
            PERSISTED;
END;
GO

IF COL_LENGTH(N'dbo.Organizations', N'PublicBookingEnabled') IS NULL
BEGIN
    ALTER TABLE dbo.Organizations
        ADD PublicBookingEnabled BIT NOT NULL
            CONSTRAINT DF_Organizations_PublicBookingEnabled DEFAULT (0);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Organizations')
      AND name = N'UX_Organizations_PublicSlug'
)
BEGIN
    CREATE UNIQUE INDEX UX_Organizations_PublicSlug
        ON dbo.Organizations (PublicSlug);
END;
GO

ALTER TABLE dbo.Appointments
    ALTER COLUMN CreatedByUserId BIGINT NULL;
GO

IF COL_LENGTH(N'dbo.Appointments', N'BookingSource') IS NULL
BEGIN
    ALTER TABLE dbo.Appointments
        ADD BookingSource VARCHAR(20) NOT NULL
            CONSTRAINT DF_Appointments_BookingSource DEFAULT ('Manager');
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Appointments_BookingSource'
      AND parent_object_id = OBJECT_ID(N'dbo.Appointments')
)
BEGIN
    ALTER TABLE dbo.Appointments
        ADD CONSTRAINT CK_Appointments_BookingSource
            CHECK (BookingSource IN ('Manager', 'Guest'));
END;
GO

IF OBJECT_ID(N'dbo.GuestBookingVerifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GuestBookingVerifications
    (
        VerificationId UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT DF_GuestBookingVerifications_VerificationId DEFAULT (NEWID()),
        OrganizationId BIGINT NOT NULL,
        StaffUserId BIGINT NOT NULL,
        LocationId BIGINT NOT NULL,
        ServiceId BIGINT NOT NULL,
        AppointmentDate DATE NOT NULL,
        StartsAt TIME(0) NOT NULL,
        StartsAtUtc DATETIME2(0) NOT NULL,
        EndsAtUtc DATETIME2(0) NOT NULL,
        ExpectedDurationMinutes SMALLINT NOT NULL,
        ExpectedPrice DECIMAL(10,2) NOT NULL,
        ExpectedLocationTimeZoneId NVARCHAR(100) NOT NULL,
        CustomerName NVARCHAR(120) NOT NULL,
        CustomerPhone NVARCHAR(32) NOT NULL,
        CustomerEmail NVARCHAR(254) NOT NULL,
        NormalizedEmail NVARCHAR(254) NOT NULL,
        Note NVARCHAR(500) NULL,
        CodeSalt VARBINARY(16) NOT NULL,
        CodeHash VARBINARY(32) NOT NULL,
        AttemptCount SMALLINT NOT NULL
            CONSTRAINT DF_GuestBookingVerifications_AttemptCount DEFAULT (0),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_GuestBookingVerifications_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        ExpiresAtUtc DATETIME2(3) NOT NULL,
        ConsumedAtUtc DATETIME2(3) NULL,

        CONSTRAINT PK_GuestBookingVerifications
            PRIMARY KEY CLUSTERED (VerificationId),
        CONSTRAINT CK_GuestBookingVerifications_Attempts
            CHECK (AttemptCount BETWEEN 0 AND 5),
        CONSTRAINT CK_GuestBookingVerifications_Expiry
            CHECK (ExpiresAtUtc > CreatedAtUtc),
        CONSTRAINT CK_GuestBookingVerifications_UtcRange
            CHECK (StartsAtUtc < EndsAtUtc)
    );

END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.GuestBookingVerifications')
      AND name = N'IX_GuestBookingVerifications_Email_CreatedAtUtc'
)
BEGIN
    CREATE INDEX IX_GuestBookingVerifications_Email_CreatedAtUtc
        ON dbo.GuestBookingVerifications (NormalizedEmail, CreatedAtUtc DESC);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.GuestBookingVerifications')
      AND name = N'IX_GuestBookingVerifications_ExpiresAtUtc'
)
BEGIN
    CREATE INDEX IX_GuestBookingVerifications_ExpiresAtUtc
        ON dbo.GuestBookingVerifications (ExpiresAtUtc)
        INCLUDE (ConsumedAtUtc);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_GetSettings
    @UserId BIGINT,
    @OrganizationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        organization.PublicSlug,
        organization.PublicBookingEnabled AS IsEnabled
    FROM dbo.Organizations AS organization
    WHERE organization.OrganizationId = @OrganizationId
      AND organization.IsActive = 1
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS manager
          INNER JOIN dbo.OrganizationUsers AS membership
              ON membership.UserId = manager.UserId
          WHERE manager.UserId = @UserId
            AND membership.OrganizationId = @OrganizationId
            AND manager.IsActive = 1
            AND membership.IsActive = 1
            AND membership.RoleCode IN ('Owner', 'Admin')
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_SetEnabled
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @IsEnabled BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE organization
    SET PublicBookingEnabled = @IsEnabled
    FROM dbo.Organizations AS organization
    WHERE organization.OrganizationId = @OrganizationId
      AND organization.IsActive = 1
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS manager
          INNER JOIN dbo.OrganizationUsers AS membership
              ON membership.UserId = manager.UserId
          WHERE manager.UserId = @UserId
            AND membership.OrganizationId = @OrganizationId
            AND manager.IsActive = 1
            AND membership.IsActive = 1
            AND membership.RoleCode IN ('Owner', 'Admin')
      );

    SELECT CONVERT(BIT, CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_GetOptions
    @PublicSlug NVARCHAR(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        organization.PublicSlug,
        organization.OrganizationName,
        location.LocationId,
        location.LocationName,
        location.AddressLine1,
        location.AddressLine2,
        location.City,
        location.Region,
        location.PostalCode,
        location.CountryCode,
        location.TimeZoneId AS LocationTimeZoneId,
        service.ServiceId,
        service.Name AS ServiceName,
        service.Description AS ServiceDescription,
        offer.DurationMinutes,
        offer.Price,
        staff.UserId AS StaffUserId,
        staff.DisplayName AS StaffDisplayName
    FROM dbo.Organizations AS organization
    INNER JOIN dbo.Locations AS location
        ON location.OrganizationId = organization.OrganizationId
       AND location.IsActive = 1
    INNER JOIN dbo.ServiceLocationOffers AS offer
        ON offer.OrganizationId = location.OrganizationId
       AND offer.LocationId = location.LocationId
       AND offer.IsActive = 1
    INNER JOIN dbo.Services AS service
        ON service.OrganizationId = offer.OrganizationId
       AND service.ServiceId = offer.ServiceId
       AND service.IsActive = 1
    INNER JOIN dbo.StaffLocationAssignments AS assignment
        ON assignment.OrganizationId = location.OrganizationId
       AND assignment.LocationId = location.LocationId
       AND assignment.IsActive = 1
    INNER JOIN dbo.Users AS staff
        ON staff.UserId = assignment.UserId
       AND staff.IsActive = 1
    INNER JOIN dbo.OrganizationUsers AS staffMembership
        ON staffMembership.OrganizationId = organization.OrganizationId
       AND staffMembership.UserId = staff.UserId
       AND staffMembership.IsActive = 1
       AND staffMembership.RoleCode IN ('Staff', 'Admin')
    WHERE organization.PublicSlug = @PublicSlug
      AND organization.IsActive = 1
      AND organization.PublicBookingEnabled = 1
    ORDER BY location.LocationId, service.Name, staff.DisplayName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_GetAvailability
    @PublicSlug NVARCHAR(32),
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @ServiceId BIGINT,
    @Date DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OrganizationId BIGINT;
    DECLARE @IsAccessible BIT = 0;
    DECLARE @ServiceName NVARCHAR(120) = NULL;
    DECLARE @DurationMinutes SMALLINT = NULL;
    DECLARE @LocationTimeZoneId NVARCHAR(100) = NULL;

    SELECT @OrganizationId = OrganizationId
    FROM dbo.Organizations
    WHERE PublicSlug = @PublicSlug
      AND IsActive = 1
      AND PublicBookingEnabled = 1;

    IF @OrganizationId IS NOT NULL
       AND EXISTS
       (
           SELECT 1
           FROM dbo.Users AS staff
           INNER JOIN dbo.OrganizationUsers AS membership
               ON membership.UserId = staff.UserId
              AND membership.OrganizationId = @OrganizationId
           INNER JOIN dbo.StaffLocationAssignments AS assignment
               ON assignment.OrganizationId = @OrganizationId
              AND assignment.UserId = staff.UserId
              AND assignment.LocationId = @LocationId
           INNER JOIN dbo.Locations AS location
               ON location.OrganizationId = @OrganizationId
              AND location.LocationId = assignment.LocationId
           INNER JOIN dbo.Services AS service
               ON service.OrganizationId = @OrganizationId
              AND service.ServiceId = @ServiceId
           INNER JOIN dbo.ServiceLocationOffers AS offer
               ON offer.OrganizationId = @OrganizationId
              AND offer.ServiceId = service.ServiceId
              AND offer.LocationId = location.LocationId
           WHERE staff.UserId = @StaffUserId
             AND staff.IsActive = 1
             AND membership.IsActive = 1
             AND membership.RoleCode IN ('Staff', 'Admin')
             AND assignment.IsActive = 1
             AND location.IsActive = 1
             AND service.IsActive = 1
             AND offer.IsActive = 1
       )
    BEGIN
        SET @IsAccessible = 1;

        SELECT
            @ServiceName = service.Name,
            @DurationMinutes = offer.DurationMinutes,
            @LocationTimeZoneId = location.TimeZoneId
        FROM dbo.Services AS service
        INNER JOIN dbo.ServiceLocationOffers AS offer
            ON offer.OrganizationId = service.OrganizationId
           AND offer.ServiceId = service.ServiceId
        INNER JOIN dbo.Locations AS location
            ON location.OrganizationId = offer.OrganizationId
           AND location.LocationId = offer.LocationId
        WHERE service.OrganizationId = @OrganizationId
          AND service.ServiceId = @ServiceId
          AND offer.LocationId = @LocationId;
    END;

    SELECT
        @IsAccessible AS IsAccessible,
        COALESCE(@ServiceName, N'') AS ServiceName,
        COALESCE(@DurationMinutes, 0) AS DurationMinutes,
        COALESCE(@LocationTimeZoneId, N'') AS LocationTimeZoneId;

    DECLARE @DayOfWeek TINYINT =
        ((DATEPART(WEEKDAY, @Date) + @@DATEFIRST - 2) % 7) + 1;

    SELECT DayOfWeek, OpensAt, ClosesAt
    FROM dbo.LocationBusinessHours
    WHERE LocationId = @LocationId
      AND DayOfWeek = @DayOfWeek
      AND @IsAccessible = 1
    ORDER BY IntervalNumber;

    SELECT DayOfWeek, OpensAt, ClosesAt
    FROM dbo.StaffWorkSchedules
    WHERE OrganizationId = @OrganizationId
      AND UserId = @StaffUserId
      AND LocationId = @LocationId
      AND DayOfWeek = @DayOfWeek
      AND @IsAccessible = 1
    ORDER BY IntervalNumber;

    SELECT StartTime, EndTime
    FROM dbo.StaffTimeOff
    WHERE OrganizationId = @OrganizationId
      AND UserId = @StaffUserId
      AND LocationId = @LocationId
      AND IsActive = 1
      AND StartDate <= @Date
      AND EndDate >= @Date
      AND @IsAccessible = 1
    ORDER BY StartDate, StartTime;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_GetAppointments
    @PublicSlug NVARCHAR(32),
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @FromUtc DATETIME2(0),
    @ToUtc DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT appointment.StartsAtUtc, appointment.EndsAtUtc
    FROM dbo.Appointments AS appointment
    INNER JOIN dbo.Organizations AS organization
        ON organization.OrganizationId = appointment.OrganizationId
    INNER JOIN dbo.StaffLocationAssignments AS assignment
        ON assignment.OrganizationId = appointment.OrganizationId
       AND assignment.UserId = @StaffUserId
       AND assignment.LocationId = @LocationId
       AND assignment.IsActive = 1
    WHERE organization.PublicSlug = @PublicSlug
      AND organization.IsActive = 1
      AND organization.PublicBookingEnabled = 1
      AND appointment.StaffUserId = @StaffUserId
      AND appointment.StatusCode = 'Scheduled'
      AND appointment.StartsAtUtc < @ToUtc
      AND appointment.EndsAtUtc > @FromUtc
    ORDER BY appointment.StartsAtUtc;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_GetContext
    @PublicSlug NVARCHAR(32),
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @ServiceId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        organization.OrganizationId,
        organization.OrganizationName,
        service.Name AS ServiceName,
        offer.DurationMinutes,
        offer.Price,
        location.TimeZoneId AS LocationTimeZoneId
    FROM dbo.Organizations AS organization
    INNER JOIN dbo.Locations AS location
        ON location.OrganizationId = organization.OrganizationId
       AND location.LocationId = @LocationId
    INNER JOIN dbo.Services AS service
        ON service.OrganizationId = organization.OrganizationId
       AND service.ServiceId = @ServiceId
    INNER JOIN dbo.ServiceLocationOffers AS offer
        ON offer.OrganizationId = organization.OrganizationId
       AND offer.ServiceId = service.ServiceId
       AND offer.LocationId = location.LocationId
    INNER JOIN dbo.StaffLocationAssignments AS assignment
        ON assignment.OrganizationId = organization.OrganizationId
       AND assignment.LocationId = location.LocationId
       AND assignment.UserId = @StaffUserId
    INNER JOIN dbo.Users AS staff
        ON staff.UserId = assignment.UserId
    INNER JOIN dbo.OrganizationUsers AS membership
        ON membership.OrganizationId = organization.OrganizationId
       AND membership.UserId = staff.UserId
    WHERE organization.PublicSlug = @PublicSlug
      AND organization.IsActive = 1
      AND organization.PublicBookingEnabled = 1
      AND location.IsActive = 1
      AND service.IsActive = 1
      AND offer.IsActive = 1
      AND assignment.IsActive = 1
      AND staff.IsActive = 1
      AND membership.IsActive = 1
      AND membership.RoleCode IN ('Staff', 'Admin');
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_GetVerificationSalt
    @VerificationId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CodeSalt
    FROM dbo.GuestBookingVerifications
    WHERE VerificationId = @VerificationId
      AND ConsumedAtUtc IS NULL
      AND ExpiresAtUtc > SYSUTCDATETIME()
      AND AttemptCount < 5;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_CreateVerification
    @PublicSlug NVARCHAR(32),
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @ServiceId BIGINT,
    @AppointmentDate DATE,
    @StartsAt TIME(0),
    @StartsAtUtc DATETIME2(0),
    @EndsAtUtc DATETIME2(0),
    @ExpectedDurationMinutes SMALLINT,
    @ExpectedPrice DECIMAL(10,2),
    @ExpectedLocationTimeZoneId NVARCHAR(100),
    @CustomerName NVARCHAR(120),
    @CustomerPhone NVARCHAR(32),
    @CustomerEmail NVARCHAR(254),
    @NormalizedEmail NVARCHAR(254),
    @CodeSalt VARBINARY(16),
    @CodeHash VARBINARY(32),
    @Note NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OrganizationId BIGINT;
    DECLARE @LockResult INT;
    DECLARE @LockResource NVARCHAR(255) =
        CONCAT
        (
            N'guest-booking-verification:',
            CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', @NormalizedEmail), 2)
        );

    SELECT @OrganizationId = OrganizationId
    FROM dbo.Organizations
    WHERE PublicSlug = @PublicSlug
      AND IsActive = 1
      AND PublicBookingEnabled = 1;

    IF @OrganizationId IS NULL
       OR NOT EXISTS
       (
           SELECT 1
           FROM dbo.Users AS staff
           INNER JOIN dbo.OrganizationUsers AS membership
               ON membership.OrganizationId = @OrganizationId
              AND membership.UserId = staff.UserId
           INNER JOIN dbo.StaffLocationAssignments AS assignment
               ON assignment.OrganizationId = @OrganizationId
              AND assignment.UserId = staff.UserId
              AND assignment.LocationId = @LocationId
           INNER JOIN dbo.Locations AS location
               ON location.OrganizationId = @OrganizationId
              AND location.LocationId = @LocationId
           INNER JOIN dbo.Services AS service
               ON service.OrganizationId = @OrganizationId
              AND service.ServiceId = @ServiceId
           INNER JOIN dbo.ServiceLocationOffers AS offer
               ON offer.OrganizationId = @OrganizationId
              AND offer.ServiceId = @ServiceId
              AND offer.LocationId = @LocationId
           WHERE staff.UserId = @StaffUserId
             AND staff.IsActive = 1
             AND membership.IsActive = 1
             AND membership.RoleCode IN ('Staff', 'Admin')
             AND assignment.IsActive = 1
             AND location.IsActive = 1
             AND service.IsActive = 1
             AND offer.IsActive = 1
       )
    BEGIN
        SELECT CONVERT(TINYINT, 0) AS OutcomeCode;
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        EXEC @LockResult = sys.sp_getapplock
            @Resource = @LockResource,
            @LockMode = 'Exclusive',
            @LockOwner = 'Transaction',
            @LockTimeout = 5000;

        IF @LockResult < 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CONVERT(TINYINT, 1) AS OutcomeCode;
            RETURN;
        END;

        DELETE TOP (500)
        FROM dbo.GuestBookingVerifications
        WHERE ExpiresAtUtc < DATEADD(HOUR, -1, SYSUTCDATETIME())
           OR ConsumedAtUtc < DATEADD(HOUR, -1, SYSUTCDATETIME());

        IF
        (
            SELECT COUNT_BIG(*)
            FROM dbo.GuestBookingVerifications
            WHERE NormalizedEmail = @NormalizedEmail
              AND CreatedAtUtc >= DATEADD(MINUTE, -15, SYSUTCDATETIME())
        ) >= 3
        BEGIN
            COMMIT TRANSACTION;
            SELECT CONVERT(TINYINT, 1) AS OutcomeCode;
            RETURN;
        END;

        DECLARE @VerificationId UNIQUEIDENTIFIER = NEWID();
        DECLARE @ExpiresAtUtc DATETIME2(3) = DATEADD(MINUTE, 10, SYSUTCDATETIME());

        INSERT INTO dbo.GuestBookingVerifications
        (
            VerificationId,
            OrganizationId,
            StaffUserId,
            LocationId,
            ServiceId,
            AppointmentDate,
            StartsAt,
            StartsAtUtc,
            EndsAtUtc,
            ExpectedDurationMinutes,
            ExpectedPrice,
            ExpectedLocationTimeZoneId,
            CustomerName,
            CustomerPhone,
            CustomerEmail,
            NormalizedEmail,
            Note,
            CodeSalt,
            CodeHash,
            ExpiresAtUtc
        )
        VALUES
        (
            @VerificationId,
            @OrganizationId,
            @StaffUserId,
            @LocationId,
            @ServiceId,
            @AppointmentDate,
            @StartsAt,
            @StartsAtUtc,
            @EndsAtUtc,
            @ExpectedDurationMinutes,
            @ExpectedPrice,
            @ExpectedLocationTimeZoneId,
            @CustomerName,
            @CustomerPhone,
            @CustomerEmail,
            @NormalizedEmail,
            @Note,
            @CodeSalt,
            @CodeHash,
            @ExpiresAtUtc
        );

        COMMIT TRANSACTION;

        SELECT
            CONVERT(TINYINT, 2) AS OutcomeCode,
            @VerificationId AS VerificationId,
            @ExpiresAtUtc AS ExpiresAtUtc;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Appointment_Create
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @ServiceId BIGINT,
    @AppointmentDate DATE,
    @StartsAt TIME(0),
    @StartsAtUtc DATETIME2(0),
    @EndsAtUtc DATETIME2(0),
    @ExpectedDurationMinutes SMALLINT,
    @ExpectedLocationTimeZoneId NVARCHAR(100),
    @CustomerName NVARCHAR(120),
    @CustomerPhone NVARCHAR(32),
    @CustomerEmail NVARCHAR(254) = NULL,
    @Note NVARCHAR(500) = NULL,
    @ReturnResult BIT = 1,
    @CreatedAppointmentId BIGINT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @AppointmentDate IS NULL OR @StartsAt IS NULL
    BEGIN
        ;THROW 51181, 'Appointment date and start time are required.', 1;
    END;

    DECLARE @ServiceName NVARCHAR(120);
    DECLARE @DurationMinutes SMALLINT;
    DECLARE @Price DECIMAL(10,2);
    DECLARE @LocationTimeZoneId NVARCHAR(100);
    DECLARE @StartsAtLocal DATETIME2(0) =
        DATEADD
        (
            SECOND,
            DATEDIFF(SECOND, CONVERT(TIME(0), '00:00:00'), @StartsAt),
            CONVERT(DATETIME2(0), @AppointmentDate)
        );
    DECLARE @DayOfWeek TINYINT =
        ((DATEPART(WEEKDAY, @AppointmentDate) + @@DATEFIRST - 2) % 7) + 1;
    DECLARE @LockResult INT;
    DECLARE @LockResource NVARCHAR(255) =
        CONCAT(N'appointment:', @OrganizationId, N':', @StaffUserId);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Users AS manager WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.OrganizationUsers AS managerMembership WITH (UPDLOCK, HOLDLOCK)
                ON managerMembership.UserId = manager.UserId
            INNER JOIN dbo.Organizations AS organization WITH (UPDLOCK, HOLDLOCK)
                ON organization.OrganizationId = managerMembership.OrganizationId
            INNER JOIN dbo.Users AS staff WITH (UPDLOCK, HOLDLOCK)
                ON staff.UserId = @StaffUserId
            INNER JOIN dbo.OrganizationUsers AS staffMembership WITH (UPDLOCK, HOLDLOCK)
                ON staffMembership.UserId = staff.UserId
               AND staffMembership.OrganizationId = organization.OrganizationId
            INNER JOIN dbo.StaffLocationAssignments AS assignment WITH (UPDLOCK, HOLDLOCK)
                ON assignment.OrganizationId = organization.OrganizationId
               AND assignment.UserId = staff.UserId
               AND assignment.LocationId = @LocationId
            INNER JOIN dbo.Locations AS location WITH (UPDLOCK, HOLDLOCK)
                ON location.OrganizationId = organization.OrganizationId
               AND location.LocationId = assignment.LocationId
            INNER JOIN dbo.Services AS service WITH (UPDLOCK, HOLDLOCK)
                ON service.OrganizationId = organization.OrganizationId
               AND service.ServiceId = @ServiceId
            INNER JOIN dbo.ServiceLocationOffers AS offer WITH (UPDLOCK, HOLDLOCK)
                ON offer.OrganizationId = service.OrganizationId
               AND offer.ServiceId = service.ServiceId
               AND offer.LocationId = location.LocationId
            WHERE manager.UserId = @UserId
              AND managerMembership.OrganizationId = @OrganizationId
              AND manager.IsActive = 1
              AND managerMembership.IsActive = 1
              AND managerMembership.RoleCode IN ('Owner', 'Admin')
              AND organization.IsActive = 1
              AND staff.IsActive = 1
              AND staffMembership.IsActive = 1
              AND staffMembership.RoleCode IN ('Staff', 'Admin')
              AND assignment.IsActive = 1
              AND location.IsActive = 1
              AND service.IsActive = 1
              AND offer.IsActive = 1
        )
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        SELECT
            @ServiceName = service.Name,
            @DurationMinutes = offer.DurationMinutes,
            @Price = offer.Price,
            @LocationTimeZoneId = location.TimeZoneId
        FROM dbo.Services AS service
        INNER JOIN dbo.ServiceLocationOffers AS offer
            ON offer.OrganizationId = service.OrganizationId
           AND offer.ServiceId = service.ServiceId
        INNER JOIN dbo.Locations AS location
            ON location.OrganizationId = offer.OrganizationId
           AND location.LocationId = offer.LocationId
        WHERE service.OrganizationId = @OrganizationId
          AND service.ServiceId = @ServiceId
          AND offer.LocationId = @LocationId;

        DECLARE @EndsAtLocal DATETIME2(0) =
            DATEADD(MINUTE, @DurationMinutes, @StartsAtLocal);
        DECLARE @EndsAt TIME(0) = CONVERT(TIME(0), @EndsAtLocal);

        IF @DurationMinutes <> @ExpectedDurationMinutes
           OR @LocationTimeZoneId <> @ExpectedLocationTimeZoneId
           OR DATEDIFF(SECOND, @StartsAtUtc, @EndsAtUtc) <> @DurationMinutes * 60
        BEGIN
            ;THROW 51180, 'The requested appointment slot is no longer available.', 1;
        END;

        IF CONVERT(DATE, @EndsAtLocal) <> @AppointmentDate
        BEGIN
            ;THROW 51180, 'The requested appointment slot is no longer available.', 1;
        END;

        EXEC @LockResult = sys.sp_getapplock
            @Resource = @LockResource,
            @LockMode = 'Exclusive',
            @LockOwner = 'Transaction',
            @LockTimeout = 10000;

        IF @LockResult < 0
        BEGIN
            ;THROW 51180, 'The requested appointment slot is no longer available.', 1;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.LocationBusinessHours AS hours WITH (UPDLOCK, HOLDLOCK)
            WHERE hours.LocationId = @LocationId
              AND hours.DayOfWeek = @DayOfWeek
              AND @StartsAt >= hours.OpensAt
              AND @EndsAt <= hours.ClosesAt
        )
        OR NOT EXISTS
        (
            SELECT 1
            FROM dbo.StaffWorkSchedules AS schedule WITH (UPDLOCK, HOLDLOCK)
            WHERE schedule.OrganizationId = @OrganizationId
              AND schedule.UserId = @StaffUserId
              AND schedule.LocationId = @LocationId
              AND schedule.DayOfWeek = @DayOfWeek
              AND @StartsAt >= schedule.OpensAt
              AND @EndsAt <= schedule.ClosesAt
        )
        OR EXISTS
        (
            SELECT 1
            FROM dbo.StaffTimeOff AS timeOff WITH (UPDLOCK, HOLDLOCK)
            WHERE timeOff.OrganizationId = @OrganizationId
              AND timeOff.UserId = @StaffUserId
              AND timeOff.LocationId = @LocationId
              AND timeOff.IsActive = 1
              AND timeOff.StartDate <= @AppointmentDate
              AND timeOff.EndDate >= @AppointmentDate
              AND
              (
                  timeOff.StartTime IS NULL
                  OR
                  (
                      timeOff.StartTime < @EndsAt
                      AND @StartsAt < timeOff.EndTime
                  )
              )
        )
        OR EXISTS
        (
            SELECT 1
            FROM dbo.Appointments AS existing WITH (UPDLOCK, HOLDLOCK)
            WHERE existing.OrganizationId = @OrganizationId
              AND existing.StaffUserId = @StaffUserId
              AND existing.StatusCode = 'Scheduled'
              AND existing.StartsAtUtc < @EndsAtUtc
              AND existing.EndsAtUtc > @StartsAtUtc
        )
        BEGIN
            ;THROW 51180, 'The requested appointment slot is no longer available.', 1;
        END;

        INSERT INTO dbo.Appointments
        (
            OrganizationId,
            StaffUserId,
            LocationId,
            ServiceId,
            AppointmentDate,
            StartsAtLocal,
            EndsAtLocal,
            StartsAtUtc,
            EndsAtUtc,
            DurationMinutes,
            Price,
            ServiceName,
            LocationTimeZoneId,
            CustomerName,
            CustomerPhone,
            CustomerEmail,
            Note,
            CreatedByUserId
        )
        VALUES
        (
            @OrganizationId,
            @StaffUserId,
            @LocationId,
            @ServiceId,
            @AppointmentDate,
            @StartsAtLocal,
            @EndsAtLocal,
            @StartsAtUtc,
            @EndsAtUtc,
            @DurationMinutes,
            @Price,
            @ServiceName,
            @LocationTimeZoneId,
            @CustomerName,
            @CustomerPhone,
            @CustomerEmail,
            @Note,
            @UserId
        );

        DECLARE @AppointmentId BIGINT = CONVERT(BIGINT, SCOPE_IDENTITY());
        SET @CreatedAppointmentId = @AppointmentId;

        COMMIT TRANSACTION;

        IF @ReturnResult = 1
        BEGIN
            SELECT
                AppointmentId,
                StaffUserId,
                LocationId,
                ServiceId,
                ServiceName,
                LocationTimeZoneId,
                AppointmentDate,
                StartsAtLocal,
                EndsAtLocal,
                StartsAtUtc,
                EndsAtUtc,
                DurationMinutes,
                Price,
                CustomerName,
                CustomerPhone,
                CustomerEmail,
                Note,
                StatusCode,
                CreatedAtUtc
            FROM dbo.Appointments
            WHERE AppointmentId = @AppointmentId;
        END;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_PublicBooking_ConfirmVerification
    @PublicSlug NVARCHAR(32),
    @VerificationId UNIQUEIDENTIFIER,
    @CodeHash VARBINARY(32)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OrganizationId BIGINT;
    DECLARE @StaffUserId BIGINT;
    DECLARE @LocationId BIGINT;
    DECLARE @ServiceId BIGINT;
    DECLARE @AppointmentDate DATE;
    DECLARE @StartsAt TIME(0);
    DECLARE @StartsAtUtc DATETIME2(0);
    DECLARE @EndsAtUtc DATETIME2(0);
    DECLARE @ExpectedDurationMinutes SMALLINT;
    DECLARE @ExpectedPrice DECIMAL(10,2);
    DECLARE @ExpectedLocationTimeZoneId NVARCHAR(100);
    DECLARE @CustomerName NVARCHAR(120);
    DECLARE @CustomerPhone NVARCHAR(32);
    DECLARE @CustomerEmail NVARCHAR(254);
    DECLARE @Note NVARCHAR(500);
    DECLARE @StoredCodeHash VARBINARY(32);
    DECLARE @ExpiresAtUtc DATETIME2(3);
    DECLARE @ConsumedAtUtc DATETIME2(3);
    DECLARE @AttemptCount SMALLINT;
    DECLARE @ManagerUserId BIGINT;
    DECLARE @CreatedAppointmentId BIGINT;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT
            @OrganizationId = OrganizationId,
            @StaffUserId = StaffUserId,
            @LocationId = LocationId,
            @ServiceId = ServiceId,
            @AppointmentDate = AppointmentDate,
            @StartsAt = StartsAt,
            @StartsAtUtc = StartsAtUtc,
            @EndsAtUtc = EndsAtUtc,
            @ExpectedDurationMinutes = ExpectedDurationMinutes,
            @ExpectedPrice = ExpectedPrice,
            @ExpectedLocationTimeZoneId = ExpectedLocationTimeZoneId,
            @CustomerName = CustomerName,
            @CustomerPhone = CustomerPhone,
            @CustomerEmail = CustomerEmail,
            @Note = Note,
            @StoredCodeHash = CodeHash,
            @ExpiresAtUtc = ExpiresAtUtc,
            @ConsumedAtUtc = ConsumedAtUtc,
            @AttemptCount = AttemptCount
        FROM dbo.GuestBookingVerifications WITH (UPDLOCK, HOLDLOCK)
        WHERE VerificationId = @VerificationId;

        IF @OrganizationId IS NULL
           OR @ConsumedAtUtc IS NOT NULL
           OR @ExpiresAtUtc <= SYSUTCDATETIME()
           OR @AttemptCount >= 5
           OR NOT EXISTS
           (
               SELECT 1
               FROM dbo.Organizations
               WHERE OrganizationId = @OrganizationId
                 AND PublicSlug = @PublicSlug
                 AND IsActive = 1
                 AND PublicBookingEnabled = 1
           )
        BEGIN
            COMMIT TRANSACTION;
            SELECT CONVERT(TINYINT, 0) AS OutcomeCode;
            RETURN;
        END;

        IF @StoredCodeHash <> @CodeHash
        BEGIN
            UPDATE dbo.GuestBookingVerifications
            SET AttemptCount = AttemptCount + 1
            WHERE VerificationId = @VerificationId;

            COMMIT TRANSACTION;
            SELECT CONVERT(TINYINT, 1) AS OutcomeCode;
            RETURN;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Organizations AS organization WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.Locations AS location WITH (UPDLOCK, HOLDLOCK)
                ON location.OrganizationId = organization.OrganizationId
               AND location.LocationId = @LocationId
            INNER JOIN dbo.Services AS service WITH (UPDLOCK, HOLDLOCK)
                ON service.OrganizationId = organization.OrganizationId
               AND service.ServiceId = @ServiceId
            INNER JOIN dbo.ServiceLocationOffers AS offer WITH (UPDLOCK, HOLDLOCK)
                ON offer.OrganizationId = organization.OrganizationId
               AND offer.ServiceId = service.ServiceId
               AND offer.LocationId = location.LocationId
            WHERE organization.OrganizationId = @OrganizationId
              AND organization.PublicSlug = @PublicSlug
              AND organization.IsActive = 1
              AND organization.PublicBookingEnabled = 1
              AND location.IsActive = 1
              AND service.IsActive = 1
              AND offer.IsActive = 1
              AND offer.DurationMinutes = @ExpectedDurationMinutes
              AND offer.Price = @ExpectedPrice
              AND location.TimeZoneId = @ExpectedLocationTimeZoneId
        )
        BEGIN
            ;THROW 51180, 'The requested appointment details changed before confirmation.', 1;
        END;

        IF @StartsAtUtc <= SYSUTCDATETIME()
        BEGIN
            ;THROW 51180, 'The requested appointment slot is no longer available.', 1;
        END;

        SELECT TOP (1) @ManagerUserId = membership.UserId
        FROM dbo.OrganizationUsers AS membership
        INNER JOIN dbo.Users AS ownerUser
            ON ownerUser.UserId = membership.UserId
           AND ownerUser.IsActive = 1
        INNER JOIN dbo.Organizations AS organization
            ON organization.OrganizationId = membership.OrganizationId
           AND organization.IsActive = 1
           AND organization.PublicBookingEnabled = 1
        WHERE membership.OrganizationId = @OrganizationId
          AND membership.RoleCode IN ('Owner', 'Admin')
          AND membership.IsActive = 1
        ORDER BY CASE WHEN membership.RoleCode = 'Owner' THEN 0 ELSE 1 END,
                 membership.CreatedAtUtc,
                 membership.UserId;

        IF @ManagerUserId IS NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT CONVERT(TINYINT, 0) AS OutcomeCode;
            RETURN;
        END;

        EXEC dbo.usp_Appointment_Create
            @UserId = @ManagerUserId,
            @OrganizationId = @OrganizationId,
            @StaffUserId = @StaffUserId,
            @LocationId = @LocationId,
            @ServiceId = @ServiceId,
            @AppointmentDate = @AppointmentDate,
            @StartsAt = @StartsAt,
            @StartsAtUtc = @StartsAtUtc,
            @EndsAtUtc = @EndsAtUtc,
            @ExpectedDurationMinutes = @ExpectedDurationMinutes,
            @ExpectedLocationTimeZoneId = @ExpectedLocationTimeZoneId,
            @CustomerName = @CustomerName,
            @CustomerPhone = @CustomerPhone,
            @CustomerEmail = @CustomerEmail,
            @Note = @Note,
            @ReturnResult = 0,
            @CreatedAppointmentId = @CreatedAppointmentId OUTPUT;

        IF @CreatedAppointmentId IS NULL
        BEGIN
            IF XACT_STATE() <> 0
            BEGIN
                ROLLBACK TRANSACTION;
            END;

            SELECT CONVERT(TINYINT, 0) AS OutcomeCode;
            RETURN;
        END;

        UPDATE appointment
        SET CreatedByUserId = NULL
        FROM dbo.Appointments AS appointment
        WHERE appointment.AppointmentId = @CreatedAppointmentId;

        UPDATE dbo.Appointments
        SET BookingSource = 'Guest'
        WHERE AppointmentId = @CreatedAppointmentId;

        UPDATE dbo.GuestBookingVerifications
        SET ConsumedAtUtc = SYSUTCDATETIME()
        WHERE VerificationId = @VerificationId
          AND ConsumedAtUtc IS NULL;

        COMMIT TRANSACTION;

        SELECT CONVERT(TINYINT, 2) AS OutcomeCode;

        SELECT
            AppointmentId,
            StaffUserId,
            LocationId,
            ServiceId,
            ServiceName,
            LocationTimeZoneId,
            AppointmentDate,
            StartsAtLocal,
            EndsAtLocal,
            StartsAtUtc,
            EndsAtUtc,
            DurationMinutes,
            Price,
            CustomerName,
            CustomerPhone,
            CustomerEmail,
            Note,
            StatusCode,
            CreatedAtUtc
        FROM dbo.Appointments
        WHERE AppointmentId = @CreatedAppointmentId;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO
