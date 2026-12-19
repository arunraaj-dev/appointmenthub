IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51080, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Services', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ServiceLocationOffers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffLocationAssignments', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffWorkSchedules', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffTimeOff', N'U') IS NULL
   OR OBJECT_ID(N'dbo.LocationBusinessHours', N'U') IS NULL
BEGIN
    ;THROW 51081, 'Service, staff, schedule, time-off, business-hours, and availability migrations must be applied first.', 1;
END;
GO

IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
BEGIN
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        CREATE TABLE dbo.Appointments
    (
        AppointmentId BIGINT IDENTITY(1,1) NOT NULL,
        OrganizationId BIGINT NOT NULL,
        StaffUserId BIGINT NOT NULL,
        LocationId BIGINT NOT NULL,
        ServiceId BIGINT NOT NULL,
        AppointmentDate DATE NOT NULL,
        StartsAtLocal DATETIME2(0) NOT NULL,
        EndsAtLocal DATETIME2(0) NOT NULL,
        StartsAtUtc DATETIME2(0) NOT NULL,
        EndsAtUtc DATETIME2(0) NOT NULL,
        DurationMinutes SMALLINT NOT NULL,
        Price DECIMAL(10,2) NOT NULL,
        ServiceName NVARCHAR(120) NOT NULL,
        LocationTimeZoneId NVARCHAR(100) NOT NULL,
        CustomerName NVARCHAR(120) NOT NULL,
        CustomerPhone NVARCHAR(32) NOT NULL,
        CustomerEmail NVARCHAR(254) NULL,
        Note NVARCHAR(500) NULL,
        StatusCode VARCHAR(20) NOT NULL
            CONSTRAINT DF_Appointments_StatusCode DEFAULT ('Scheduled'),
        CreatedByUserId BIGINT NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_Appointments_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CancelledAtUtc DATETIME2(3) NULL,

        CONSTRAINT PK_Appointments PRIMARY KEY CLUSTERED (AppointmentId),
        CONSTRAINT FK_Appointments_Assignments
            FOREIGN KEY (OrganizationId, StaffUserId, LocationId)
            REFERENCES dbo.StaffLocationAssignments (OrganizationId, UserId, LocationId),
        CONSTRAINT FK_Appointments_ServiceOffers
            FOREIGN KEY (OrganizationId, ServiceId, LocationId)
            REFERENCES dbo.ServiceLocationOffers (OrganizationId, ServiceId, LocationId),
        CONSTRAINT FK_Appointments_CreatedBy
            FOREIGN KEY (CreatedByUserId)
            REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_Appointments_DateMatchesLocalStart
            CHECK (CONVERT(DATE, StartsAtLocal) = AppointmentDate),
        CONSTRAINT CK_Appointments_StartBeforeEnd
            CHECK (StartsAtLocal < EndsAtLocal),
        CONSTRAINT CK_Appointments_UtcStartBeforeEnd
            CHECK (StartsAtUtc < EndsAtUtc),
        CONSTRAINT CK_Appointments_Duration
            CHECK (DurationMinutes BETWEEN 1 AND 1440),
        CONSTRAINT CK_Appointments_Price
            CHECK (Price >= 0),
        CONSTRAINT CK_Appointments_Status
            CHECK (StatusCode IN ('Scheduled', 'Cancelled')),
        CONSTRAINT CK_Appointments_CancelledAt
            CHECK
            (
                (StatusCode = 'Scheduled' AND CancelledAtUtc IS NULL)
                OR (StatusCode = 'Cancelled' AND CancelledAtUtc IS NOT NULL)
            )
    );

        CREATE INDEX IX_Appointments_Organization_Staff_Location_Start
            ON dbo.Appointments
            (OrganizationId, StaffUserId, LocationId, AppointmentDate, StartsAtLocal)
            INCLUDE (EndsAtLocal, StartsAtUtc, EndsAtUtc, StatusCode);

        CREATE INDEX IX_Appointments_Organization_Date
            ON dbo.Appointments (OrganizationId, AppointmentDate, AppointmentId)
            INCLUDE
            (
                StaffUserId,
                LocationId,
                ServiceId,
                StartsAtLocal,
                EndsAtLocal,
                StartsAtUtc,
                EndsAtUtc,
                StatusCode
            );

        CREATE INDEX IX_Appointments_Organization_Staff_StartUtc
            ON dbo.Appointments (OrganizationId, StaffUserId, StartsAtUtc)
            INCLUDE (EndsAtUtc, StatusCode, LocationId, AppointmentDate);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Appointment_Get
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @AppointmentId BIGINT = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @StaffUserId BIGINT = NULL,
    @LocationId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAuthorized BIT = 0;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users AS manager
        INNER JOIN dbo.OrganizationUsers AS membership
            ON membership.UserId = manager.UserId
        INNER JOIN dbo.Organizations AS organization
            ON organization.OrganizationId = membership.OrganizationId
        WHERE manager.UserId = @UserId
          AND membership.OrganizationId = @OrganizationId
          AND manager.IsActive = 1
          AND membership.IsActive = 1
          AND membership.RoleCode IN ('Owner', 'Admin')
          AND organization.IsActive = 1
    )
    BEGIN
        SET @IsAuthorized = 1;
    END;

    SELECT @IsAuthorized AS IsAuthorized;

    SELECT
        appointment.AppointmentId,
        appointment.StaffUserId,
        appointment.LocationId,
        appointment.ServiceId,
        appointment.ServiceName,
        appointment.LocationTimeZoneId,
        appointment.AppointmentDate,
        appointment.StartsAtLocal,
        appointment.EndsAtLocal,
        appointment.StartsAtUtc,
        appointment.EndsAtUtc,
        appointment.DurationMinutes,
        appointment.Price,
        appointment.CustomerName,
        appointment.CustomerPhone,
        appointment.CustomerEmail,
        appointment.Note,
        appointment.StatusCode,
        appointment.CreatedAtUtc
    FROM dbo.Appointments AS appointment
    WHERE appointment.OrganizationId = @OrganizationId
      AND @IsAuthorized = 1
      AND
      (
          (@AppointmentId IS NOT NULL AND appointment.AppointmentId = @AppointmentId)
          OR
          (
              @AppointmentId IS NULL
              AND @FromDate IS NOT NULL
              AND @ToDate IS NOT NULL
              AND appointment.AppointmentDate BETWEEN @FromDate AND @ToDate
              AND (@StaffUserId IS NULL OR appointment.StaffUserId = @StaffUserId)
              AND (@LocationId IS NULL OR appointment.LocationId = @LocationId)
          )
      )
    ORDER BY appointment.AppointmentDate, appointment.StartsAtLocal, appointment.AppointmentId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Appointment_GetBookingContext
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @ServiceId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        service.Name AS ServiceName,
        offer.DurationMinutes,
        offer.Price,
        location.TimeZoneId AS LocationTimeZoneId
    FROM dbo.Users AS manager
    INNER JOIN dbo.OrganizationUsers AS managerMembership
        ON managerMembership.UserId = manager.UserId
    INNER JOIN dbo.Organizations AS organization
        ON organization.OrganizationId = managerMembership.OrganizationId
    INNER JOIN dbo.Users AS staff
        ON staff.UserId = @StaffUserId
    INNER JOIN dbo.OrganizationUsers AS staffMembership
        ON staffMembership.UserId = staff.UserId
       AND staffMembership.OrganizationId = organization.OrganizationId
    INNER JOIN dbo.StaffLocationAssignments AS assignment
        ON assignment.OrganizationId = organization.OrganizationId
       AND assignment.UserId = staff.UserId
       AND assignment.LocationId = @LocationId
    INNER JOIN dbo.Locations AS location
        ON location.OrganizationId = organization.OrganizationId
       AND location.LocationId = assignment.LocationId
    INNER JOIN dbo.Services AS service
        ON service.OrganizationId = organization.OrganizationId
       AND service.ServiceId = @ServiceId
    INNER JOIN dbo.ServiceLocationOffers AS offer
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
      AND offer.IsActive = 1;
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
    @Note NVARCHAR(500) = NULL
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

        COMMIT TRANSACTION;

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

CREATE OR ALTER PROCEDURE dbo.usp_Appointment_Cancel
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @AppointmentId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE appointment
    SET StatusCode = 'Cancelled',
        CancelledAtUtc = SYSUTCDATETIME()
    FROM dbo.Appointments AS appointment
    WHERE appointment.AppointmentId = @AppointmentId
      AND appointment.OrganizationId = @OrganizationId
      AND appointment.StatusCode = 'Scheduled'
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS manager
          INNER JOIN dbo.OrganizationUsers AS membership
              ON membership.UserId = manager.UserId
          INNER JOIN dbo.Organizations AS organization
              ON organization.OrganizationId = membership.OrganizationId
          WHERE manager.UserId = @UserId
            AND membership.OrganizationId = @OrganizationId
            AND manager.IsActive = 1
            AND membership.IsActive = 1
            AND membership.RoleCode IN ('Owner', 'Admin')
            AND organization.IsActive = 1
      );

    SELECT CAST(CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_StaffAvailability_Get
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @ServiceId BIGINT,
    @Date DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAccessible BIT = 0;
    DECLARE @ServiceName NVARCHAR(120) = NULL;
    DECLARE @DurationMinutes SMALLINT = NULL;
    DECLARE @LocationTimeZoneId NVARCHAR(100) = NULL;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users AS manager
        INNER JOIN dbo.OrganizationUsers AS managerMembership
            ON managerMembership.UserId = manager.UserId
        INNER JOIN dbo.Organizations AS organization
            ON organization.OrganizationId = managerMembership.OrganizationId
        INNER JOIN dbo.Users AS staff
            ON staff.UserId = @StaffUserId
        INNER JOIN dbo.OrganizationUsers AS staffMembership
            ON staffMembership.UserId = staff.UserId
           AND staffMembership.OrganizationId = organization.OrganizationId
        INNER JOIN dbo.StaffLocationAssignments AS assignment
            ON assignment.OrganizationId = organization.OrganizationId
           AND assignment.UserId = staff.UserId
           AND assignment.LocationId = @LocationId
        INNER JOIN dbo.Locations AS location
            ON location.OrganizationId = organization.OrganizationId
           AND location.LocationId = assignment.LocationId
        INNER JOIN dbo.Services AS service
            ON service.OrganizationId = organization.OrganizationId
           AND service.ServiceId = @ServiceId
        INNER JOIN dbo.ServiceLocationOffers AS offer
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

    SELECT
        DayOfWeek,
        OpensAt,
        ClosesAt
    FROM dbo.LocationBusinessHours
    WHERE LocationId = @LocationId
      AND DayOfWeek = @DayOfWeek
      AND @IsAccessible = 1
    ORDER BY IntervalNumber;

    SELECT
        DayOfWeek,
        OpensAt,
        ClosesAt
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
    ORDER BY StartTime;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_StaffAvailability_GetAppointments
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @FromUtc DATETIME2(0),
    @ToUtc DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        StartsAtUtc,
        EndsAtUtc
    FROM dbo.Appointments
    WHERE OrganizationId = @OrganizationId
      AND StaffUserId = @StaffUserId
      AND StatusCode = 'Scheduled'
      AND StartsAtUtc < @ToUtc
      AND EndsAtUtc > @FromUtc
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS manager
          INNER JOIN dbo.OrganizationUsers AS managerMembership
              ON managerMembership.UserId = manager.UserId
          INNER JOIN dbo.Organizations AS organization
              ON organization.OrganizationId = managerMembership.OrganizationId
          INNER JOIN dbo.Users AS staff
              ON staff.UserId = @StaffUserId
          INNER JOIN dbo.OrganizationUsers AS staffMembership
              ON staffMembership.UserId = staff.UserId
             AND staffMembership.OrganizationId = organization.OrganizationId
          INNER JOIN dbo.StaffLocationAssignments AS assignment
              ON assignment.OrganizationId = organization.OrganizationId
             AND assignment.UserId = staff.UserId
             AND assignment.LocationId = @LocationId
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
      )
    ORDER BY StartsAtUtc;
END;
GO
