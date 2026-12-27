USE [CinemaManagement];
GO

IF COL_LENGTH(N'dbo.CinemaSettings', N'CloseGateEarly') IS NULL
    ALTER TABLE dbo.CinemaSettings ADD CloseGateEarly bit NOT NULL
        CONSTRAINT DF_CinemaSettings_CloseGateEarly DEFAULT (0);
GO
