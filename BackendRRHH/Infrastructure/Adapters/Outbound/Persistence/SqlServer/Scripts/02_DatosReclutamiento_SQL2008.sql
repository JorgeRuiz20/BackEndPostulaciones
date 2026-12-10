-- Destino autorizado: HIALPESA103 / HIALPESA_EVALUACIONES.
-- Agrega columnas anulables; los datos existentes no se modifican.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HIALPESA_EVALUACIONES' OR UPPER(CAST(SERVERPROPERTY('ServerName') AS NVARCHAR(128))) <> N'HIALPESA103'
BEGIN
    RAISERROR('Servidor o base de datos inesperados; no se aplicaron cambios.', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'dbo.Postulantes', N'U') IS NULL
BEGIN
    RAISERROR('No existe dbo.Postulantes; no se aplicaron cambios.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;
    IF COL_LENGTH(N'dbo.Postulantes', N'TipoPostulante') IS NULL
        ALTER TABLE dbo.Postulantes ADD TipoPostulante NVARCHAR(30) NULL;
    IF COL_LENGTH(N'dbo.Postulantes', N'AreaTrabajo') IS NULL
        ALTER TABLE dbo.Postulantes ADD AreaTrabajo NVARCHAR(150) NULL;
    IF COL_LENGTH(N'dbo.Postulantes', N'FuenteReclutamiento') IS NULL
        ALTER TABLE dbo.Postulantes ADD FuenteReclutamiento NVARCHAR(80) NULL;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @Mensaje NVARCHAR(4000);
    SET @Mensaje = ERROR_MESSAGE();
    RAISERROR('%s', 16, 1, @Mensaje);
END CATCH;
