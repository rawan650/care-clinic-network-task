

USE master;
GO

-- Delete the old database completely (with everything inside it) if it exists
IF DB_ID('CareClinicDB') IS NOT NULL
BEGIN
    ALTER DATABASE CareClinicDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE CareClinicDB;
END
GO

CREATE DATABASE CareClinicDB;
GO

USE CareClinicDB;
GO

/* ---------- Users (login) ---------- */
CREATE TABLE dbo.Users
(
    UserID    INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    Username  NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    Password  NVARCHAR(50)  NOT NULL,
    Role      NVARCHAR(20)  NOT NULL
              CONSTRAINT CK_Users_Role CHECK (Role IN (N'Doctor', N'Receptionist'))
);

/* ---------- Patients ---------- */
CREATE TABLE dbo.Patients
(
    PatientID INT IDENTITY(1,1) CONSTRAINT PK_Patients PRIMARY KEY,
    Name      NVARCHAR(100) NOT NULL,
    Phone     VARCHAR(15)   NOT NULL CONSTRAINT UQ_Patients_Phone UNIQUE,
    Age       INT           NOT NULL CONSTRAINT CK_Patients_Age CHECK (Age BETWEEN 0 AND 120),
    Notes     NVARCHAR(250) NULL
);

/* ---------- Appointments (each belongs to one patient) ---------- */
CREATE TABLE dbo.Appointments
(
    AppointmentID INT IDENTITY(1,1) CONSTRAINT PK_Appointments PRIMARY KEY,
    PatientID     INT           NOT NULL
                  CONSTRAINT FK_Appointments_Patients REFERENCES dbo.Patients(PatientID),
    AppDate       DATE          NOT NULL,
    AppTime       TIME(0)       NOT NULL,
    ProcedureName NVARCHAR(100) NOT NULL,
    Status        NVARCHAR(20)  NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT N'Scheduled'
                  CONSTRAINT CK_Appointments_Status CHECK (Status IN (N'Scheduled', N'Done', N'Cancelled')),
    -- the clinic cannot book two appointments in the same slot
    CONSTRAINT UQ_Appointments_Slot UNIQUE (AppDate, AppTime)
);

/* ---------- Bills (each belongs to one patient) ---------- */
CREATE TABLE dbo.Bills
(
    BillID        INT IDENTITY(1,1) CONSTRAINT PK_Bills PRIMARY KEY,
    PatientID     INT           NOT NULL
                  CONSTRAINT FK_Bills_Patients REFERENCES dbo.Patients(PatientID),
    ProcedureName NVARCHAR(100) NOT NULL,
    Amount        DECIMAL(10,2) NOT NULL CONSTRAINT CK_Bills_Amount CHECK (Amount > 0),
    IsPaid        BIT           NOT NULL CONSTRAINT DF_Bills_IsPaid DEFAULT 0,
    BillDate      DATE          NOT NULL CONSTRAINT DF_Bills_BillDate DEFAULT CAST(GETDATE() AS DATE)
);
GO

/* ================= Sample data ================= */
INSERT INTO dbo.Users (Username, Password, Role) VALUES
(N'Martina Nabil', N'12345', N'Doctor'),
(N'Reception',     N'11111', N'Receptionist');

INSERT INTO dbo.Patients (Name, Phone, Age, Notes) VALUES
(N'Ahmed Hassan', '01001234567', 34, N'Allergic to penicillin'),
(N'Mona Said',    '01112345678', 27, NULL),
(N'Omar Khaled',  '01223456789', 45, N'Diabetic'),
(N'Sara Adel',    '01534567890', 22, NULL),
(N'Youssef Ali',  '01045678901', 9,  N'Child - parent must attend'),
(N'Hoda Mahmoud', '01156789012', 63, N'High blood pressure');

INSERT INTO dbo.Appointments (PatientID, AppDate, AppTime, ProcedureName, Status) VALUES
(1, CAST(GETDATE() AS DATE),                 '10:00', N'Checkup',    N'Done'),
(2, CAST(GETDATE() AS DATE),                 '11:30', N'Root Canal', N'Scheduled'),
(3, CAST(GETDATE() AS DATE),                 '13:00', N'Cleaning',   N'Scheduled'),
(4, CAST(GETDATE() AS DATE),                 '15:30', N'Whitening',  N'Scheduled'),
(5, DATEADD(DAY, -3, CAST(GETDATE() AS DATE)),'12:00', N'Filling',   N'Done'),
(6, DATEADD(DAY, -1, CAST(GETDATE() AS DATE)),'09:30', N'Extraction',N'Cancelled'),
(6, DATEADD(DAY,  2, CAST(GETDATE() AS DATE)),'10:30', N'Extraction',N'Scheduled');

INSERT INTO dbo.Bills (PatientID, ProcedureName, Amount, IsPaid, BillDate) VALUES
(1, N'Checkup', 300.00,  1, CAST(GETDATE() AS DATE)),
(5, N'Filling', 850.00,  0, DATEADD(DAY, -3, CAST(GETDATE() AS DATE)));
GO

SELECT 'Users' AS TableName, COUNT(*) AS Rows FROM dbo.Users
UNION ALL SELECT 'Patients', COUNT(*) FROM dbo.Patients
UNION ALL SELECT 'Appointments', COUNT(*) FROM dbo.Appointments
UNION ALL SELECT 'Bills', COUNT(*) FROM dbo.Bills;



SELECT * FROM Users;
SELECT * FROM Patients;
SELECT * FROM Appointments;
SELECT * FROM Bills;