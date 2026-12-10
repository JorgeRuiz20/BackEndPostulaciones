-- PROPUESTA PARA REVISION. NO EJECUTAR SIN AUTORIZACION ESPECIFICA.
-- Destino previsto: servidor HIALPESA103, base HIALPESA_EVALUACIONES.
-- No modifica el script original de creacion de esquema.
USE [HIALPESA_EVALUACIONES];
GO

IF DB_NAME() <> N'HIALPESA_EVALUACIONES'
    THROW 50000, 'Base de datos inesperada.', 1;
GO

IF OBJECT_ID(N'dbo.Postulantes', N'U') IS NULL
    THROW 50001, 'No existe dbo.Postulantes.', 1;
GO

IF COL_LENGTH(N'dbo.Postulantes', N'TipoPostulante') IS NULL
    ALTER TABLE dbo.Postulantes ADD TipoPostulante NVARCHAR(30) NULL;
IF COL_LENGTH(N'dbo.Postulantes', N'AreaTrabajo') IS NULL
    ALTER TABLE dbo.Postulantes ADD AreaTrabajo NVARCHAR(150) NULL;
IF COL_LENGTH(N'dbo.Postulantes', N'FuenteReclutamiento') IS NULL
    ALTER TABLE dbo.Postulantes ADD FuenteReclutamiento NVARCHAR(80) NULL;
GO
