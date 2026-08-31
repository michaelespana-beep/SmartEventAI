/* =========================================================================
   SmartEvent AI — Script de base de datos completo
   Crea la base desde cero, en orden correcto, sin intervención manual.
   Ejecutar con: sqlcmd -S <servidor> -i 00_SmartEventAI.sql
   ========================================================================= */

SET NOCOUNT ON;
GO

IF DB_ID('SmartEventAI') IS NOT NULL
BEGIN
    ALTER DATABASE SmartEventAI SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SmartEventAI;
END
GO

CREATE DATABASE SmartEventAI;
GO
USE SmartEventAI;
GO

/* =========================================================================
   1. ESQUEMAS
   ========================================================================= */
CREATE SCHEMA seg AUTHORIZATION dbo; -- Seguridad
GO
CREATE SCHEMA evt AUTHORIZATION dbo; -- Eventos / negocio
GO
CREATE SCHEMA com AUTHORIZATION dbo; -- Comunicaciones
GO

/* =========================================================================
   2. TABLAS
   ========================================================================= */

-- ---------- seg.Rol ----------
CREATE TABLE seg.Rol (
    IdRol           INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          NVARCHAR(30) NOT NULL,
    CONSTRAINT UQ_Rol_Nombre UNIQUE (Nombre)
);
GO

-- ---------- seg.Usuario ----------
CREATE TABLE seg.Usuario (
    IdUsuario       INT IDENTITY(1,1) PRIMARY KEY,
    NombreUsuario   NVARCHAR(50)  NOT NULL,
    PasswordHash    NVARCHAR(256) NOT NULL,      -- hash + salt (ej. PBKDF2/BCrypt)
    IdRol           INT NOT NULL REFERENCES seg.Rol(IdRol),
    Estado          BIT NOT NULL DEFAULT(1),
    IntentosFallidos INT NOT NULL DEFAULT(0),
    BloqueadoHasta  DATETIME2 NULL,
    FechaCreacion   DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    FechaModificacion DATETIME2 NULL,
    CONSTRAINT UQ_Usuario_NombreUsuario UNIQUE (NombreUsuario)
);
GO

-- ---------- evt.Cliente ----------
CREATE TABLE evt.Cliente (
    IdCliente       INT IDENTITY(1,1) PRIMARY KEY,
    Identificacion  NVARCHAR(20)  NOT NULL,
    Nombres         NVARCHAR(150) NOT NULL,
    Email           NVARCHAR(150) NOT NULL,
    Telefono        NVARCHAR(20)  NULL,
    Estado          BIT NOT NULL DEFAULT(1),
    UsuarioCreacion NVARCHAR(50) NOT NULL,
    FechaCreacion   DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    FechaModificacion DATETIME2 NULL,
    CONSTRAINT UQ_Cliente_Identificacion UNIQUE (Identificacion)
);
GO

-- ---------- evt.Salon ----------
CREATE TABLE evt.Salon (
    IdSalon         INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          NVARCHAR(100) NOT NULL,
    Capacidad       INT NOT NULL CHECK (Capacidad > 0),
    TarifaBase      DECIMAL(12,2) NOT NULL CHECK (TarifaBase >= 0),
    Estado          BIT NOT NULL DEFAULT(1),
    FechaCreacion   DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    FechaModificacion DATETIME2 NULL,
    CONSTRAINT UQ_Salon_Nombre UNIQUE (Nombre)
);
GO

-- ---------- evt.Recurso ----------
CREATE TABLE evt.Recurso (
    IdRecurso       INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          NVARCHAR(100) NOT NULL,
    Tipo            NVARCHAR(50)  NOT NULL,       -- EQUIPO, SERVICIO, MOBILIARIO, etc.
    StockTotal      INT NOT NULL CHECK (StockTotal >= 0),
    PrecioUnitario  DECIMAL(12,2) NOT NULL CHECK (PrecioUnitario >= 0),
    Estado          BIT NOT NULL DEFAULT(1),
    FechaCreacion   DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    FechaModificacion DATETIME2 NULL,
    CONSTRAINT UQ_Recurso_Nombre UNIQUE (Nombre)
);
GO

-- ---------- evt.Reserva ----------
CREATE TABLE evt.Reserva (
    IdReserva       INT IDENTITY(1,1) PRIMARY KEY,
    Codigo          NVARCHAR(20)  NOT NULL,
    IdCliente       INT NOT NULL REFERENCES evt.Cliente(IdCliente),
    IdSalon         INT NOT NULL REFERENCES evt.Salon(IdSalon),
    FechaEvento     DATE NOT NULL,
    HoraInicio      TIME NOT NULL,
    HoraFin         TIME NOT NULL,
    NumeroInvitados INT NOT NULL CHECK (NumeroInvitados > 0),
    Estado          NVARCHAR(20) NOT NULL DEFAULT('BORRADOR')
                        CHECK (Estado IN ('BORRADOR','CONFIRMADA','FINALIZADA','CANCELADA')),
    Subtotal        DECIMAL(12,2) NOT NULL DEFAULT(0),
    DescuentoGlobal DECIMAL(5,2)  NOT NULL DEFAULT(0) CHECK (DescuentoGlobal BETWEEN 0 AND 100),
    Impuesto        DECIMAL(12,2) NOT NULL DEFAULT(0),
    Total           DECIMAL(12,2) NOT NULL DEFAULT(0),
    Observacion     NVARCHAR(500) NULL,
    MotivoCancelacion NVARCHAR(500) NULL,
    UsuarioCreacion NVARCHAR(50) NOT NULL,
    FechaCreacion   DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    UsuarioModificacion NVARCHAR(50) NULL,
    FechaModificacion DATETIME2 NULL,
    CONSTRAINT UQ_Reserva_Codigo UNIQUE (Codigo),
    CONSTRAINT CK_Reserva_Horario CHECK (HoraFin > HoraInicio)
);
GO
CREATE INDEX IX_Reserva_Salon_Fecha ON evt.Reserva(IdSalon, FechaEvento, Estado);
CREATE INDEX IX_Reserva_Cliente ON evt.Reserva(IdCliente);
GO

-- ---------- evt.ReservaDetalle ----------
CREATE TABLE evt.ReservaDetalle (
    IdDetalle       INT IDENTITY(1,1) PRIMARY KEY,
    IdReserva       INT NOT NULL REFERENCES evt.Reserva(IdReserva) ON DELETE CASCADE,
    IdRecurso       INT NOT NULL REFERENCES evt.Recurso(IdRecurso),
    Cantidad        INT NOT NULL CHECK (Cantidad > 0),
    PrecioUnitario  DECIMAL(12,2) NOT NULL CHECK (PrecioUnitario >= 0),
    PorcentajeDescuento DECIMAL(5,2) NOT NULL DEFAULT(0) CHECK (PorcentajeDescuento BETWEEN 0 AND 20),
    SubtotalLinea   DECIMAL(12,2) NOT NULL DEFAULT(0),
    CONSTRAINT UQ_ReservaDetalle_Recurso UNIQUE (IdReserva, IdRecurso)
);
GO
CREATE INDEX IX_ReservaDetalle_Reserva ON evt.ReservaDetalle(IdReserva);
CREATE INDEX IX_ReservaDetalle_Recurso ON evt.ReservaDetalle(IdRecurso);
GO

-- ---------- evt.AnalisisIA ----------
CREATE TABLE evt.AnalisisIA (
    IdAnalisis      INT IDENTITY(1,1) PRIMARY KEY,
    IdReserva       INT NOT NULL REFERENCES evt.Reserva(IdReserva),
    Modelo          NVARCHAR(50) NOT NULL,
    PromptVersion   NVARCHAR(20) NOT NULL,
    RespuestaJson   NVARCHAR(MAX) NULL,
    NivelRiesgo     NVARCHAR(10) NULL CHECK (NivelRiesgo IN ('BAJO','MEDIO','ALTO')),
    TokensEntrada   INT NULL,
    TokensSalida    INT NULL,
    Exitoso         BIT NOT NULL,
    Error           NVARCHAR(500) NULL,
    Fecha           DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME())
);
GO
CREATE INDEX IX_AnalisisIA_Reserva ON evt.AnalisisIA(IdReserva);
GO

-- ---------- com.CorreoEnviado ----------
CREATE TABLE com.CorreoEnviado (
    IdCorreo        INT IDENTITY(1,1) PRIMARY KEY,
    IdReserva       INT NOT NULL REFERENCES evt.Reserva(IdReserva),
    Destinatario    NVARCHAR(150) NOT NULL,
    Asunto          NVARCHAR(200) NOT NULL,
    FechaIntento    DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    Estado          NVARCHAR(10) NOT NULL CHECK (Estado IN ('ENVIADO','ERROR')),
    Error           NVARCHAR(500) NULL
    -- Nunca se almacenan credenciales aquí.
);
GO
CREATE INDEX IX_CorreoEnviado_Reserva ON com.CorreoEnviado(IdReserva);
GO

/* =========================================================================
   3. DATOS SEMILLA
   ========================================================================= */
INSERT INTO seg.Rol (Nombre) VALUES ('ADMINISTRADOR'), ('COORDINADOR');
GO

-- Hashes generados con el mismo algoritmo que PasswordHasher.cs (PBKDF2-HMACSHA256,
-- 100000 iteraciones, formato "iteraciones.saltB64.hashB64"). Password de prueba:
--   admin        -> Admin#2026
--   coordinador1 -> Coord#2026
-- Son SOLO para desarrollo/demo; regenéralos antes de cualquier uso real (docs/USO_IA.md
-- debe declarar que fueron generados con este algoritmo y con qué finalidad).
INSERT INTO seg.Usuario (NombreUsuario, PasswordHash, IdRol, Estado)
VALUES
 ('admin', '100000.5w7ibexL43emvro0MKk1HA==.bzNsspioDVWk1dhwrRO4Q6f5EUOuL/7sHp4JO4I0+hs=',
    (SELECT IdRol FROM seg.Rol WHERE Nombre='ADMINISTRADOR'), 1),
 ('coordinador1', '100000.t6T0nNF0Sq8zgv4NgBCZRw==.Tzl82ceyf0u6vOlL1RDFt9SgnrcTyjKQ6fEDt7wCeOo=',
    (SELECT IdRol FROM seg.Rol WHERE Nombre='COORDINADOR'), 1);
GO

INSERT INTO evt.Salon (Nombre, Capacidad, TarifaBase) VALUES
 ('Salón Aurora', 120, 350.00),
 ('Salón Cedro',   60, 180.00),
 ('Salón Cristal',200, 500.00);
GO

INSERT INTO evt.Recurso (Nombre, Tipo, StockTotal, PrecioUnitario) VALUES
 ('Proyector HD',        'EQUIPO',     10, 25.00),
 ('Sistema de sonido',   'EQUIPO',      5, 60.00),
 ('Silla Tiffany',       'MOBILIARIO', 300,  2.50),
 ('Mesa redonda',        'MOBILIARIO',  40, 15.00),
 ('Servicio de catering','SERVICIO',    20, 12.00),
 ('Decoración temática', 'SERVICIO',    15, 80.00);
GO

INSERT INTO evt.Cliente (Identificacion, Nombres, Email, Telefono, UsuarioCreacion) VALUES
 ('0999999999', 'Constructora Vega S.A.', 'eventos@vega.com', '0991234567', 'admin'),
 ('0988888888', 'Fundación Horizonte',    'contacto@horizonte.org', '0987654321', 'admin');
GO

/* =========================================================================
   4. TYPE para paso de detalle como TVP
   ========================================================================= */
CREATE TYPE evt.ReservaDetalleTVP AS TABLE (
    IdRecurso           INT,
    Cantidad            INT,
    PrecioUnitario      DECIMAL(12,2),
    PorcentajeDescuento DECIMAL(5,2)
);
GO

/* =========================================================================
   5. PROCEDIMIENTOS ALMACENADOS
   ========================================================================= */

-- ---------- seg.sp_Usuario_Autenticar ----------
CREATE OR ALTER PROCEDURE seg.sp_Usuario_Autenticar
    @NombreUsuario NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.IdUsuario, u.NombreUsuario, u.PasswordHash, u.IdRol, r.Nombre AS Rol,
           u.Estado, u.IntentosFallidos, u.BloqueadoHasta
    FROM seg.Usuario u
    JOIN seg.Rol r ON r.IdRol = u.IdRol
    WHERE u.NombreUsuario = @NombreUsuario;
END
GO

-- ---------- evt.sp_Disponibilidad_Validar ----------
CREATE OR ALTER PROCEDURE evt.sp_Disponibilidad_Validar
    @IdSalon        INT,
    @FechaEvento    DATE,
    @HoraInicio     TIME,
    @HoraFin        TIME,
    @IdReservaExcluir INT = NULL,
    @Detalle        evt.ReservaDetalleTVP READONLY
AS
BEGIN
    SET NOCOUNT ON;

    -- Cruce de horario del salón
    IF EXISTS (
        SELECT 1 FROM evt.Reserva r
        WHERE r.IdSalon = @IdSalon
          AND r.FechaEvento = @FechaEvento
          AND r.Estado IN ('BORRADOR','CONFIRMADA')
          AND (@IdReservaExcluir IS NULL OR r.IdReserva <> @IdReservaExcluir)
          AND (@HoraInicio < r.HoraFin AND @HoraFin > r.HoraInicio)
    )
    BEGIN
        SELECT 0 AS Disponible, 'El salón ya tiene una reserva en ese horario.' AS Mensaje;
        RETURN;
    END

    -- Stock de recursos considerando otras reservas activas de la misma fecha
    IF EXISTS (
        SELECT 1
        FROM @Detalle d
        JOIN evt.Recurso rec ON rec.IdRecurso = d.IdRecurso
        WHERE d.Cantidad > rec.StockTotal - ISNULL((
                SELECT SUM(rd.Cantidad)
                FROM evt.ReservaDetalle rd
                JOIN evt.Reserva r2 ON r2.IdReserva = rd.IdReserva
                WHERE rd.IdRecurso = d.IdRecurso
                  AND r2.FechaEvento = @FechaEvento
                  AND r2.Estado IN ('BORRADOR','CONFIRMADA')
                  AND (@IdReservaExcluir IS NULL OR r2.IdReserva <> @IdReservaExcluir)
            ), 0)
    )
    BEGIN
        SELECT 0 AS Disponible, 'Uno o más recursos no tienen stock suficiente para esa fecha.' AS Mensaje;
        RETURN;
    END

    SELECT 1 AS Disponible, 'Disponible.' AS Mensaje;
END
GO

-- ---------- evt.sp_Reserva_Guardar ----------
CREATE OR ALTER PROCEDURE evt.sp_Reserva_Guardar
    @IdReserva       INT = NULL OUTPUT,
    @Codigo          NVARCHAR(20) = NULL OUTPUT,
    @IdCliente       INT,
    @IdSalon         INT,
    @FechaEvento     DATE,
    @HoraInicio      TIME,
    @HoraFin         TIME,
    @NumeroInvitados INT,
    @DescuentoGlobal DECIMAL(5,2),
    @Observacion     NVARCHAR(500) = NULL,
    @Usuario         NVARCHAR(50),
    @Detalle         evt.ReservaDetalleTVP READONLY,
    @Mensaje         NVARCHAR(300) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF DATEDIFF(MINUTE, @HoraInicio, @HoraFin) < 120 OR DATEDIFF(MINUTE, @HoraInicio, @HoraFin) > 720
    BEGIN
        SET @Mensaje = 'La duración del evento debe estar entre 2 y 12 horas.';
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM evt.Salon WHERE IdSalon = @IdSalon AND Capacidad >= @NumeroInvitados)
    BEGIN
        SET @Mensaje = 'El número de invitados supera la capacidad del salón.';
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM @Detalle)
    BEGIN
        SET @Mensaje = 'La reserva debe contener al menos un detalle.';
        RETURN;
    END

    DECLARE @Disponible BIT, @MsgDisp NVARCHAR(300);
    CREATE TABLE #Disp (Disponible BIT, Mensaje NVARCHAR(300));
    INSERT INTO #Disp
    EXEC evt.sp_Disponibilidad_Validar
        @IdSalon = @IdSalon, @FechaEvento = @FechaEvento,
        @HoraInicio = @HoraInicio, @HoraFin = @HoraFin,
        @IdReservaExcluir = @IdReserva, @Detalle = @Detalle;
    SELECT @Disponible = Disponible, @MsgDisp = Mensaje FROM #Disp;

    IF @Disponible = 0
    BEGIN
        SET @Mensaje = @MsgDisp;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @TarifaBase DECIMAL(12,2);
        SELECT @TarifaBase = TarifaBase FROM evt.Salon WHERE IdSalon = @IdSalon;

        DECLARE @SumaLineas DECIMAL(12,2) =
            (SELECT SUM(Cantidad * PrecioUnitario * (1 - PorcentajeDescuento / 100.0)) FROM @Detalle);

        DECLARE @SubtotalBase DECIMAL(12,2) = @TarifaBase + ISNULL(@SumaLineas, 0);
        DECLARE @BaseNeta DECIMAL(12,2) = @SubtotalBase * (1 - @DescuentoGlobal / 100.0);
        DECLARE @Impuesto DECIMAL(12,2) = @BaseNeta * 0.15;
        DECLARE @Total DECIMAL(12,2) = @BaseNeta + @Impuesto;

        IF @IdReserva IS NULL OR @IdReserva = 0
        BEGIN
            SET @Codigo = CONCAT('RES-', FORMAT(SYSUTCDATETIME(), 'yyyyMMddHHmmss'));

            INSERT INTO evt.Reserva
                (Codigo, IdCliente, IdSalon, FechaEvento, HoraInicio, HoraFin, NumeroInvitados,
                 Estado, Subtotal, DescuentoGlobal, Impuesto, Total, Observacion, UsuarioCreacion)
            VALUES
                (@Codigo, @IdCliente, @IdSalon, @FechaEvento, @HoraInicio, @HoraFin, @NumeroInvitados,
                 'BORRADOR', @SubtotalBase, @DescuentoGlobal, @Impuesto, @Total, @Observacion, @Usuario);

            SET @IdReserva = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            IF EXISTS (SELECT 1 FROM evt.Reserva WHERE IdReserva = @IdReserva AND Estado <> 'BORRADOR')
            BEGIN
                ROLLBACK TRANSACTION;
                SET @Mensaje = 'Solo una reserva en BORRADOR puede editarse.';
                RETURN;
            END

            UPDATE evt.Reserva SET
                IdCliente = @IdCliente, IdSalon = @IdSalon, FechaEvento = @FechaEvento,
                HoraInicio = @HoraInicio, HoraFin = @HoraFin, NumeroInvitados = @NumeroInvitados,
                Subtotal = @SubtotalBase, DescuentoGlobal = @DescuentoGlobal, Impuesto = @Impuesto,
                Total = @Total, Observacion = @Observacion,
                UsuarioModificacion = @Usuario, FechaModificacion = SYSUTCDATETIME()
            WHERE IdReserva = @IdReserva;

            SELECT @Codigo = Codigo FROM evt.Reserva WHERE IdReserva = @IdReserva;

            DELETE FROM evt.ReservaDetalle WHERE IdReserva = @IdReserva;
        END

        INSERT INTO evt.ReservaDetalle (IdReserva, IdRecurso, Cantidad, PrecioUnitario, PorcentajeDescuento, SubtotalLinea)
        SELECT @IdReserva, IdRecurso, Cantidad, PrecioUnitario, PorcentajeDescuento,
               Cantidad * PrecioUnitario * (1 - PorcentajeDescuento / 100.0)
        FROM @Detalle;

        COMMIT TRANSACTION;
        SET @Mensaje = 'Reserva guardada correctamente.';
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        SET @Mensaje = 'No se pudo guardar la reserva. Intente nuevamente.';
        -- El detalle técnico se registra en el logging local, no se expone aquí.
    END CATCH
END
GO

-- ---------- evt.sp_Reserva_CambiarEstado ----------
CREATE OR ALTER PROCEDURE evt.sp_Reserva_CambiarEstado
    @IdReserva     INT,
    @NuevoEstado   NVARCHAR(20),
    @Usuario       NVARCHAR(50),
    @Motivo        NVARCHAR(500) = NULL,
    @Mensaje       NVARCHAR(300) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @EstadoActual NVARCHAR(20);
    SELECT @EstadoActual = Estado FROM evt.Reserva WHERE IdReserva = @IdReserva;

    IF @EstadoActual IS NULL
    BEGIN
        SET @Mensaje = 'Reserva no encontrada.'; RETURN;
    END

    IF @EstadoActual IN ('FINALIZADA','CANCELADA')
    BEGIN
        SET @Mensaje = 'La reserva ya se encuentra en un estado terminal.'; RETURN;
    END

    IF @NuevoEstado = 'CONFIRMADA' AND @EstadoActual <> 'BORRADOR'
    BEGIN
        SET @Mensaje = 'Solo una reserva BORRADOR puede confirmarse.'; RETURN;
    END

    IF @NuevoEstado = 'CANCELADA'
    BEGIN
        IF @Motivo IS NULL OR LEN(@Motivo) < 20
        BEGIN
            SET @Mensaje = 'El motivo de cancelación debe tener al menos 20 caracteres.'; RETURN;
        END
    END

    IF @NuevoEstado = 'FINALIZADA' AND @EstadoActual <> 'CONFIRMADA'
    BEGIN
        SET @Mensaje = 'Solo una reserva CONFIRMADA puede finalizarse.'; RETURN;
    END

    UPDATE evt.Reserva
    SET Estado = @NuevoEstado,
        MotivoCancelacion = CASE WHEN @NuevoEstado = 'CANCELADA' THEN @Motivo ELSE MotivoCancelacion END,
        UsuarioModificacion = @Usuario,
        FechaModificacion = SYSUTCDATETIME()
    WHERE IdReserva = @IdReserva;

    SET @Mensaje = 'Estado actualizado correctamente.';
END
GO

-- ---------- evt.sp_Reserva_Consultar ----------
CREATE OR ALTER PROCEDURE evt.sp_Reserva_Consultar
    @Codigo      NVARCHAR(20) = NULL,
    @IdCliente   INT = NULL,
    @IdSalon     INT = NULL,
    @Estado      NVARCHAR(20) = NULL,
    @FechaDesde  DATE = NULL,
    @FechaHasta  DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.IdReserva, r.Codigo, c.Nombres AS Cliente, s.Nombre AS Salon,
           r.FechaEvento, r.HoraInicio, r.HoraFin, r.Estado, r.Total
    FROM evt.Reserva r
    JOIN evt.Cliente c ON c.IdCliente = r.IdCliente
    JOIN evt.Salon s ON s.IdSalon = r.IdSalon
    WHERE (@Codigo IS NULL OR r.Codigo LIKE '%' + @Codigo + '%')
      AND (@IdCliente IS NULL OR r.IdCliente = @IdCliente)
      AND (@IdSalon IS NULL OR r.IdSalon = @IdSalon)
      AND (@Estado IS NULL OR r.Estado = @Estado)
      AND (@FechaDesde IS NULL OR r.FechaEvento >= @FechaDesde)
      AND (@FechaHasta IS NULL OR r.FechaEvento <= @FechaHasta)
    ORDER BY r.FechaEvento DESC;
END
GO

-- ---------- evt.sp_Reserva_ObtenerPorId ----------
CREATE OR ALTER PROCEDURE evt.sp_Reserva_ObtenerPorId
    @IdReserva INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM evt.Reserva WHERE IdReserva = @IdReserva;
    SELECT d.*, r.Nombre AS NombreRecurso
    FROM evt.ReservaDetalle d
    JOIN evt.Recurso r ON r.IdRecurso = d.IdRecurso
    WHERE d.IdReserva = @IdReserva;
END
GO

PRINT 'Base de datos SmartEventAI creada correctamente.';
GO
