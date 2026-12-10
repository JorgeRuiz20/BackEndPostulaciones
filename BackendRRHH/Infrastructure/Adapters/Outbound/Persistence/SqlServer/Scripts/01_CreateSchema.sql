-- ============================================================================
-- HIALPESA - PORTAL DE EVALUACIONES DIGITALES
-- Script de Creación de Base de Datos y Esquema Relacional
-- Servidor: HIALPESA103 (192.168.70.103)
-- Base de Datos: HIALPESA_EVALUACIONES
-- ============================================================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'HIALPESA_EVALUACIONES')
BEGIN
    CREATE DATABASE [HIALPESA_EVALUACIONES];
END
GO

USE [HIALPESA_EVALUACIONES];
GO

-- 1. Tabla de Postulantes
IF OBJECT_ID(N'dbo.Postulantes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Postulantes (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Postulantes PRIMARY KEY,
        Dni NVARCHAR(20) NOT NULL,
        Nombres NVARCHAR(120) NOT NULL,
        Apellidos NVARCHAR(120) NOT NULL,
        Email NVARCHAR(180) NOT NULL,
        Puesto NVARCHAR(150) NOT NULL,
        ProcesoId NVARCHAR(80) NOT NULL,
        TokenAcceso NVARCHAR(100) NOT NULL,
        [Password] NVARCHAR(255) NOT NULL,
        FechaEnvioCorreo DATETIME2 NULL,
        EstadoEnvioCorreo NVARCHAR(30) NOT NULL CONSTRAINT DF_Postulantes_EstadoEnvio DEFAULT ('Pendiente'),
        FechaCreacion DATETIME2 NOT NULL CONSTRAINT DF_Postulantes_FechaCreacion DEFAULT (SYSUTCDATETIME()),
        Activo BIT NOT NULL CONSTRAINT DF_Postulantes_Activo DEFAULT (1)
    );

    CREATE UNIQUE INDEX IX_Postulantes_Dni ON dbo.Postulantes(Dni) WHERE Activo = 1;
    CREATE UNIQUE INDEX IX_Postulantes_TokenAcceso ON dbo.Postulantes(TokenAcceso);
END
GO

-- 2. Tabla de Evaluaciones Asignadas
IF OBJECT_ID(N'dbo.EvaluacionesAsignadas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EvaluacionesAsignadas (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_EvaluacionesAsignadas PRIMARY KEY,
        PostulanteId UNIQUEIDENTIFIER NOT NULL,
        CodigoPrueba NVARCHAR(50) NOT NULL,
        TituloPrueba NVARCHAR(200) NOT NULL,
        DescripcionPrueba NVARCHAR(500) NOT NULL,
        TipoPrueba NVARCHAR(50) NOT NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_Evaluaciones_Estado DEFAULT ('Pendiente'),
        MinutosDuracion INT NOT NULL,
        FechaAsignacion DATETIME2 NOT NULL CONSTRAINT DF_Evaluaciones_FechaAsignacion DEFAULT (SYSUTCDATETIME()),
        FechaInicio DATETIME2 NULL,
        FechaFin DATETIME2 NULL,
        MinutosUtilizados FLOAT NOT NULL CONSTRAINT DF_Evaluaciones_MinutosUtilizados DEFAULT (0),
        CondicionFin NVARCHAR(30) NULL,
        RespuestasJson NVARCHAR(MAX) NULL,
        ResultadoResumen NVARCHAR(500) NULL,
        PuntajeTotal INT NULL,

        CONSTRAINT FK_Evaluaciones_Postulantes FOREIGN KEY (PostulanteId)
            REFERENCES dbo.Postulantes(Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_Evaluaciones_Postulante_Estado ON dbo.EvaluacionesAsignadas(PostulanteId, Estado);
END
GO

-- 3. Tabla de Usuarios de Recursos Humanos
IF OBJECT_ID(N'dbo.UsuariosRRHH', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UsuariosRRHH (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_UsuariosRRHH PRIMARY KEY,
        Username NVARCHAR(60) NOT NULL,
        Nombres NVARCHAR(150) NOT NULL,
        [Password] NVARCHAR(255) NOT NULL,
        Rol NVARCHAR(50) NOT NULL CONSTRAINT DF_UsuariosRRHH_Rol DEFAULT ('RecursosHumanos'),
        Activo BIT NOT NULL CONSTRAINT DF_UsuariosRRHH_Activo DEFAULT (1),
        FechaCreacion DATETIME2 NOT NULL CONSTRAINT DF_UsuariosRRHH_FechaCreacion DEFAULT (SYSUTCDATETIME())
    );

    CREATE UNIQUE INDEX IX_UsuariosRRHH_Username ON dbo.UsuariosRRHH(Username);
END
GO

-- 4. Tabla de Auditoría y Trazabilidad (RB-09 / RNF)
IF OBJECT_ID(N'dbo.AuditoriaEventos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditoriaEventos (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditoriaEventos PRIMARY KEY,
        Entidad NVARCHAR(80) NOT NULL,
        EntidadId NVARCHAR(80) NOT NULL,
        Accion NVARCHAR(80) NOT NULL,
        Detalle NVARCHAR(MAX) NULL,
        FechaUtc DATETIME2 NOT NULL CONSTRAINT DF_AuditoriaEventos_FechaUtc DEFAULT (SYSUTCDATETIME())
    );

    CREATE INDEX IX_Auditoria_Entidad ON dbo.AuditoriaEventos(Entidad, EntidadId);
END
GO

-- 5. Datos semilla iniciales (RR. HH. y Postulantes de Prueba)
IF NOT EXISTS (SELECT 1 FROM dbo.UsuariosRRHH WHERE Username = 'rrhh')
BEGIN
    INSERT INTO dbo.UsuariosRRHH (Id, Username, Nombres, [Password], Rol, Activo)
    VALUES ('99999999-9999-9999-9999-999999999999', 'rrhh', 'Administrador RR. HH. Hialpesa', 'admin123', 'RecursosHumanos', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Postulantes WHERE Dni = '12345678')
BEGIN
    DECLARE @P1 UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
    INSERT INTO dbo.Postulantes (Id, Dni, Nombres, Apellidos, Email, Puesto, ProcesoId, TokenAcceso, [Password], FechaEnvioCorreo, EstadoEnvioCorreo, Activo)
    VALUES (@P1, '12345678', 'Carlos', 'Mendoza Quispe', 'carlos.mendoza@ejemplo.com', 'Operario de Costura Industrial', 'PROC-2026-HIALPESA-01', 'token-demo-12345678', '12345678', SYSUTCDATETIME(), 'Enviado', 1);

    INSERT INTO dbo.EvaluacionesAsignadas (Id, PostulanteId, CodigoPrueba, TituloPrueba, DescripcionPrueba, TipoPrueba, Estado, MinutosDuracion)
    VALUES
        ('a1111111-1111-1111-1111-111111111111', @P1, 'DOMINOS-TIG2', 'Prueba de Razonamiento Lógico (Dominós TIG-2)', 'Test de inteligencia general y razonamiento lógico secuencial con 50 ejercicios de fichas de dominó.', 'DominosTIG', 'Pendiente', 30),
        ('a2222222-2222-2222-2222-222222222222', @P1, 'DISC-HIALPESA', 'Sistema de Perfil Personal (Test DISC)', 'Evaluación de tendencias de comportamiento y estilo de comunicación en ambiente laboral (28 grupos).', 'DISC', 'Pendiente', 20),
        ('a3333333-3333-3333-3333-333333333333', @P1, 'WAIS-ANALOGIAS', 'Prueba de Analogías Verbales (WAIS-IV)', 'Evaluación de capacidad de abstracción, conceptualización y razonamiento verbal (18 ítems).', 'AnalogiasWAIS', 'Pendiente', 20),
        ('a4444444-4444-4444-4444-444444444444', @P1, 'WAIS-COMPRENSION', 'Prueba de Comprensión y Juicio Social (WAIS-IV)', 'Evaluación del juicio social, sentido común y comprensión de normas prácticas (17 preguntas).', 'ComprensionWAIS', 'Pendiente', 25),
        ('a5555555-5555-5555-5555-555555555555', @P1, 'WARTEGG-8', 'Test Proyectivo Gráfico de Wartegg (8 Campos)', 'Evaluación de personalidad, dinamismo y resolución mediante dibujo libre en 8 cuadrantes.', 'Wartegg', 'Pendiente', 30);
END
GO
