IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51100, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
BEGIN
    ;THROW 51101, 'The appointments migration must be applied first.', 1;
END;
GO

IF COL_LENGTH(N'dbo.Appointments', N'CompletedAtUtc') IS NULL
BEGIN
    ALTER TABLE dbo.Appointments
        ADD CompletedAtUtc DATETIME2(3) NULL;
END;
GO

IF COL_LENGTH(N'dbo.Appointments', N'NoShowAtUtc') IS NULL
BEGIN
    ALTER TABLE dbo.Appointments
        ADD NoShowAtUtc DATETIME2(3) NULL;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Appointments_Status'
      AND parent_object_id = OBJECT_ID(N'dbo.Appointments')
)
BEGIN
    ALTER TABLE dbo.Appointments
        DROP CONSTRAINT CK_Appointments_Status;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Appointments_CancelledAt'
      AND parent_object_id = OBJECT_ID(N'dbo.Appointments')
)
BEGIN
    ALTER TABLE dbo.Appointments
        DROP CONSTRAINT CK_Appointments_CancelledAt;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Appointments_LifecycleTimestamps'
      AND parent_object_id = OBJECT_ID(N'dbo.Appointments')
)
BEGIN
    ALTER TABLE dbo.Appointments
        DROP CONSTRAINT CK_Appointments_LifecycleTimestamps;
END;
GO

ALTER TABLE dbo.Appointments
    ADD CONSTRAINT CK_Appointments_Status
        CHECK (StatusCode IN ('Scheduled', 'Cancelled', 'Completed', 'NoShow'));
GO

ALTER TABLE dbo.Appointments
    ADD CONSTRAINT CK_Appointments_LifecycleTimestamps
        CHECK
        (
            (StatusCode = 'Scheduled'
                AND CancelledAtUtc IS NULL
                AND CompletedAtUtc IS NULL
                AND NoShowAtUtc IS NULL)
            OR (StatusCode = 'Cancelled'
                AND CancelledAtUtc IS NOT NULL
                AND CompletedAtUtc IS NULL
                AND NoShowAtUtc IS NULL)
            OR (StatusCode = 'Completed'
                AND CancelledAtUtc IS NULL
                AND CompletedAtUtc IS NOT NULL
                AND NoShowAtUtc IS NULL)
            OR (StatusCode = 'NoShow'
                AND CancelledAtUtc IS NULL
                AND CompletedAtUtc IS NULL
                AND NoShowAtUtc IS NOT NULL)
        );
GO

CREATE OR ALTER PROCEDURE dbo.usp_Appointment_TransitionStatus
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @AppointmentId BIGINT,
    @TargetStatusCode VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    IF @TargetStatusCode IS NULL
       OR @TargetStatusCode NOT IN ('Cancelled', 'Completed', 'NoShow')
    BEGIN
        ;THROW 51102, 'The requested appointment status transition is not supported.', 1;
    END;

    IF NOT EXISTS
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
        SELECT CONVERT(TINYINT, 0);
        RETURN;
    END;

    UPDATE appointment
    SET StatusCode = @TargetStatusCode,
        CancelledAtUtc = CASE
            WHEN @TargetStatusCode = 'Cancelled' THEN SYSUTCDATETIME()
            ELSE NULL
        END,
        CompletedAtUtc = CASE
            WHEN @TargetStatusCode = 'Completed' THEN SYSUTCDATETIME()
            ELSE NULL
        END,
        NoShowAtUtc = CASE
            WHEN @TargetStatusCode = 'NoShow' THEN SYSUTCDATETIME()
            ELSE NULL
        END
    FROM dbo.Appointments AS appointment
    WHERE appointment.AppointmentId = @AppointmentId
      AND appointment.OrganizationId = @OrganizationId
      AND appointment.StatusCode = 'Scheduled';

    IF @@ROWCOUNT = 1
    BEGIN
        SELECT CONVERT(TINYINT, 1);
        RETURN;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Appointments AS appointment
        WHERE appointment.AppointmentId = @AppointmentId
          AND appointment.OrganizationId = @OrganizationId
    )
    BEGIN
        SELECT CONVERT(TINYINT, 2);
        RETURN;
    END;

    SELECT CONVERT(TINYINT, 0);
END;
GO
