-- =====================================================================
-- Sistema de Mesa de Ayuda - Proyecto Final (Programación III)
-- Script de creación de la base de datos y datos ficticios de muestra
-- Motor: MySQL 8.0 o superior
-- Uso:   abrir en MySQL Workbench y ejecutar el script completo
--        (o:  mysql -u <usuario> -p < database/mesa_ayuda.sql)
-- ATENCIÓN: el script elimina y vuelve a crear la base "mesa_ayuda".
-- =====================================================================

SET NAMES utf8mb4;

DROP DATABASE IF EXISTS mesa_ayuda;
CREATE DATABASE mesa_ayuda CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE mesa_ayuda;

-- ---------------------------------------------------------------------
-- Catálogos
-- ---------------------------------------------------------------------

-- Categorías: se pueden registrar y renombrar sin tocar los tickets,
-- porque el ticket guarda solo el id de la categoría.
CREATE TABLE categorias (
    id      INT AUTO_INCREMENT PRIMARY KEY,
    nombre  VARCHAR(80) NOT NULL,
    CONSTRAINT uq_categorias_nombre UNIQUE (nombre),
    CONSTRAINT ck_categorias_nombre CHECK (CHAR_LENGTH(TRIM(nombre)) > 0)
) ENGINE=InnoDB;

CREATE TABLE prioridades (
    id      INT AUTO_INCREMENT PRIMARY KEY,
    nombre  VARCHAR(30) NOT NULL,
    orden   INT NOT NULL,
    CONSTRAINT uq_prioridades_nombre UNIQUE (nombre)
) ENGINE=InnoDB;

-- Estados definidos por el equipo.
--   es_inicial : estado con el que nace todo ticket nuevo y al que vuelve
--                un ticket reabierto.
--   es_cerrado : estado que representa una solicitud concluida.
--   Los demás estados se consideran "pendientes de resolución".
CREATE TABLE estados (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    nombre      VARCHAR(30) NOT NULL,
    es_inicial  TINYINT(1) NOT NULL DEFAULT 0,
    es_cerrado  TINYINT(1) NOT NULL DEFAULT 0,
    CONSTRAINT uq_estados_nombre UNIQUE (nombre)
) ENGINE=InnoDB;

-- Técnicos: nunca se eliminan, solo se desactivan (activo = 0).
-- El id los distingue aunque dos personas tengan el mismo nombre.
CREATE TABLE tecnicos (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    nombre        VARCHAR(100) NOT NULL,
    especialidad  VARCHAR(80)  NOT NULL,
    activo        TINYINT(1)   NOT NULL DEFAULT 1,
    CONSTRAINT ck_tecnicos_nombre CHECK (CHAR_LENGTH(TRIM(nombre)) > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Tickets
-- ---------------------------------------------------------------------

-- tecnico_id NULL significa "sin asignar".
-- fecha_cierre es la fecha del cierre vigente; es NULL cuando el ticket
-- está pendiente o fue reabierto (los cierres anteriores quedan en 'cierres').
CREATE TABLE tickets (
    id              INT AUTO_INCREMENT PRIMARY KEY,
    titulo          VARCHAR(150) NOT NULL,
    descripcion     TEXT         NOT NULL,
    categoria_id    INT          NOT NULL,
    prioridad_id    INT          NOT NULL,
    estado_id       INT          NOT NULL,
    tecnico_id      INT          NULL,
    fecha_creacion  DATETIME     NOT NULL,
    fecha_cierre    DATETIME     NULL,
    CONSTRAINT fk_tickets_categoria FOREIGN KEY (categoria_id) REFERENCES categorias(id),
    CONSTRAINT fk_tickets_prioridad FOREIGN KEY (prioridad_id) REFERENCES prioridades(id),
    CONSTRAINT fk_tickets_estado    FOREIGN KEY (estado_id)    REFERENCES estados(id),
    CONSTRAINT fk_tickets_tecnico   FOREIGN KEY (tecnico_id)   REFERENCES tecnicos(id),
    CONSTRAINT ck_tickets_titulo      CHECK (CHAR_LENGTH(TRIM(titulo)) > 0),
    CONSTRAINT ck_tickets_descripcion CHECK (CHAR_LENGTH(TRIM(descripcion)) > 0),
    CONSTRAINT ck_tickets_fechas      CHECK (fecha_cierre IS NULL OR fecha_cierre >= fecha_creacion)
) ENGINE=InnoDB;

CREATE INDEX ix_tickets_estado    ON tickets(estado_id);
CREATE INDEX ix_tickets_tecnico   ON tickets(tecnico_id);
CREATE INDEX ix_tickets_categoria ON tickets(categoria_id);

-- Historial de cambios de estado: solo se agregan filas, nunca se editan.
-- Sin ON DELETE CASCADE: un ticket con historial no puede eliminarse.
CREATE TABLE cambios_estado (
    id                 INT AUTO_INCREMENT PRIMARY KEY,
    ticket_id          INT          NOT NULL,
    estado_anterior_id INT          NOT NULL,
    estado_nuevo_id    INT          NOT NULL,
    fecha              DATETIME     NOT NULL,
    motivo             VARCHAR(500) NOT NULL,
    CONSTRAINT fk_cambios_ticket    FOREIGN KEY (ticket_id)          REFERENCES tickets(id),
    CONSTRAINT fk_cambios_anterior  FOREIGN KEY (estado_anterior_id) REFERENCES estados(id),
    CONSTRAINT fk_cambios_nuevo     FOREIGN KEY (estado_nuevo_id)    REFERENCES estados(id),
    CONSTRAINT ck_cambios_motivo    CHECK (CHAR_LENGTH(TRIM(motivo)) > 0),
    CONSTRAINT ck_cambios_distintos CHECK (estado_anterior_id <> estado_nuevo_id)
) ENGINE=InnoDB;

CREATE INDEX ix_cambios_ticket ON cambios_estado(ticket_id, fecha);

-- Comentarios de atención: solo se agregan, no se editan ni se borran.
CREATE TABLE comentarios (
    id         INT AUTO_INCREMENT PRIMARY KEY,
    ticket_id  INT      NOT NULL,
    texto      TEXT     NOT NULL,
    fecha      DATETIME NOT NULL,
    CONSTRAINT fk_comentarios_ticket FOREIGN KEY (ticket_id) REFERENCES tickets(id),
    CONSTRAINT ck_comentarios_texto  CHECK (CHAR_LENGTH(TRIM(texto)) > 0)
) ENGINE=InnoDB;

CREATE INDEX ix_comentarios_ticket ON comentarios(ticket_id, fecha);

-- Cierres: un ticket puede cerrarse varias veces (cierre, reapertura,
-- nuevo cierre). Cada cierre conserva su fecha, su explicación y el
-- técnico que lo resolvió, sin sobrescribir los anteriores.
CREATE TABLE cierres (
    id                      INT AUTO_INCREMENT PRIMARY KEY,
    ticket_id               INT      NOT NULL,
    tecnico_id              INT      NOT NULL,
    fecha_cierre            DATETIME NOT NULL,
    explicacion_resolucion  TEXT     NOT NULL,
    CONSTRAINT fk_cierres_ticket  FOREIGN KEY (ticket_id)  REFERENCES tickets(id),
    CONSTRAINT fk_cierres_tecnico FOREIGN KEY (tecnico_id) REFERENCES tecnicos(id),
    CONSTRAINT ck_cierres_explicacion CHECK (CHAR_LENGTH(TRIM(explicacion_resolucion)) > 0)
) ENGINE=InnoDB;

CREATE INDEX ix_cierres_ticket ON cierres(ticket_id, fecha_cierre);

-- =====================================================================
-- DATOS FICTICIOS DE MUESTRA (no contienen información personal real)
-- =====================================================================

INSERT INTO categorias (id, nombre) VALUES
    (1, 'Hardware'),
    (2, 'Software'),
    (3, 'Redes'),
    (4, 'Cuentas y accesos'),
    (5, 'Impresoras');

INSERT INTO prioridades (id, nombre, orden) VALUES
    (1, 'Baja', 1),
    (2, 'Media', 2),
    (3, 'Alta', 3),
    (4, 'Crítica', 4);

INSERT INTO estados (id, nombre, es_inicial, es_cerrado) VALUES
    (1, 'Pendiente',   1, 0),
    (2, 'En atención', 0, 0),
    (3, 'Cerrado',     0, 1);

-- Los técnicos 1 y 4 tienen el mismo nombre; se distinguen por id.
-- El técnico 4 está inactivo pero conserva tickets asignados.
INSERT INTO tecnicos (id, nombre, especialidad, activo) VALUES
    (1, 'Carlos Mendoza', 'Redes',           1),
    (2, 'Ana Rodríguez',  'Software',        1),
    (3, 'Luis Pérez',     'Hardware',        1),
    (4, 'Carlos Mendoza', 'Soporte general', 0);

INSERT INTO tickets
    (id, titulo, descripcion, categoria_id, prioridad_id, estado_id, tecnico_id, fecha_creacion, fecha_cierre) VALUES
    (1,  'Sin red en la oficina 2',
         'Ninguna computadora de la oficina 2 tiene acceso a la red interna.',
         3, 3, 3, 1, '2026-12-01 08:15:00', '2026-12-02 10:00:00'),
    (2,  'Error al abrir el sistema de facturación',
         'Al iniciar el sistema aparece un mensaje de error de conexión.',
         2, 4, 3, 2, '2026-12-03 09:00:00', '2026-12-08 15:00:00'),
    (3,  'La computadora no enciende',
         'El equipo del área de ventas no enciende al presionar el botón.',
         1, 2, 2, 3, '2026-12-10 10:00:00', NULL),
    (4,  'Solicitud de acceso a carpeta compartida',
         'Se requiere acceso de lectura a la carpeta de contabilidad.',
         4, 1, 1, NULL, '2026-12-15 09:00:00', NULL),
    (5,  'Impresora atascada en el piso 3',
         'La impresora del piso 3 queda atascada al imprimir por ambos lados.',
         5, 2, 2, 3, '2026-12-11 14:00:00', NULL),
    (6,  'Restablecer contraseña del correo',
         'El usuario olvidó su contraseña y no puede ingresar al correo institucional.',
         4, 3, 3, 2, '2026-12-05 08:00:00', '2026-12-05 08:40:00'),
    (7,  'Instalación de paquete de oficina',
         'Se necesita instalar el paquete de oficina en un equipo nuevo.',
         2, 1, 1, 2, '2026-12-16 10:00:00', NULL),
    (8,  'Wi-Fi lento en la sala de reuniones',
         'La conexión inalámbrica se vuelve muy lenta durante las videollamadas.',
         3, 2, 2, 1, '2026-12-14 13:00:00', NULL),
    (9,  'Monitor parpadea',
         'El monitor de recepción parpadea cada pocos segundos.',
         1, 2, 3, 4, '2026-11-20 09:00:00', '2026-11-21 16:00:00'),
    (10, 'Teclado dañado',
         'Varias teclas del teclado del puesto 7 no responden.',
         1, 1, 2, 4, '2026-12-02 10:00:00', NULL),
    (11, 'Error 500 en el portal de clientes',
         'El portal muestra error 500 al consultar el estado de cuenta.',
         2, 4, 2, 2, '2026-12-17 08:00:00', NULL),
    (12, 'La VPN no conecta',
         'Un usuario remoto no logra conectarse a la VPN desde su casa.',
         3, 3, 1, NULL, '2026-12-18 16:00:00', NULL);

-- Historial de cambios de estado (1 Pendiente, 2 En atención, 3 Cerrado).
-- Los tickets 4, 7 y 12 no tienen cambios; el 4 y el 7 tampoco tienen
-- comentarios, por lo que se pueden eliminar para probar esa regla.
INSERT INTO cambios_estado (ticket_id, estado_anterior_id, estado_nuevo_id, fecha, motivo) VALUES
    (1, 1, 2, '2026-12-01 09:00:00', 'Inicio del diagnóstico de red'),
    (1, 2, 3, '2026-12-02 10:00:00', 'Cable de red dañado reemplazado; servicio restablecido'),
    (2, 1, 2, '2026-12-03 09:30:00', 'Se comenzó la revisión de la configuración'),
    (2, 2, 3, '2026-12-04 11:00:00', 'Se corrigió la cadena de conexión del sistema'),
    (2, 3, 1, '2026-12-07 08:30:00', 'El error volvió a aparecer después de reiniciar el servidor'),
    (2, 1, 2, '2026-12-07 09:00:00', 'Se retomó la atención del ticket reabierto'),
    (2, 2, 3, '2026-12-08 15:00:00', 'Corrección definitiva aplicada y verificada con el usuario'),
    (3, 1, 2, '2026-12-10 11:00:00', 'Se inició la revisión de la fuente de poder'),
    (5, 1, 2, '2026-12-11 14:30:00', 'Se inició la revisión de los rodillos'),
    (6, 1, 2, '2026-12-05 08:10:00', 'Se validó la identidad del usuario'),
    (6, 2, 3, '2026-12-05 08:40:00', 'Contraseña restablecida y confirmada por el usuario'),
    (8, 1, 2, '2026-12-14 13:20:00', 'Se comenzó a medir la señal en la sala'),
    (9, 1, 2, '2026-11-20 09:30:00', 'Se revisó el cable de video'),
    (9, 2, 3, '2026-11-21 16:00:00', 'Cable cambiado; el monitor funciona con normalidad'),
    (10, 1, 2, '2026-12-03 09:00:00', 'Se pidió un teclado de reemplazo'),
    (11, 1, 2, '2026-12-17 08:15:00', 'Se revisan los registros del servidor');

-- Comentarios de atención
INSERT INTO comentarios (ticket_id, texto, fecha) VALUES
    (1,  'Se verificó que el switch del piso funciona correctamente.',        '2026-12-01 09:20:00'),
    (1,  'El cable principal estaba dañado; se instaló uno nuevo.',          '2026-12-02 09:40:00'),
    (2,  'La base de datos responde; el problema está en la configuración.', '2026-12-03 10:15:00'),
    (2,  'El usuario confirma que el sistema abre sin errores.',             '2026-12-04 10:50:00'),
    (2,  'Se recibió un nuevo reporte del mismo error.',                     '2026-12-07 08:20:00'),
    (3,  'Se descartó el cable de alimentación; se prueba otra fuente.',     '2026-12-10 12:00:00'),
    (5,  'El proveedor indicó que el repuesto llega en tres días.',          '2026-12-12 09:10:00'),
    (6,  'Se envió el enlace de restablecimiento al usuario.',               '2026-12-05 08:30:00'),
    (8,  'La señal es débil en la esquina norte de la sala.',                '2026-12-14 14:00:00'),
    (9,  'Comentario agregado después del cierre: el usuario agradece la atención.', '2026-11-22 09:00:00'),
    (10, 'El técnico asignado está inactivo; pendiente de reasignar.',       '2026-12-10 08:00:00'),
    (11, 'Se detectó un error de memoria en el servicio del portal.',        '2026-12-17 09:00:00'),
    (12, 'Se solicitó al usuario una captura del mensaje de error.',         '2026-12-18 16:30:00');

-- Cierres (el ticket 2 tiene dos cierres: el original y el posterior a la reapertura)
INSERT INTO cierres (ticket_id, tecnico_id, fecha_cierre, explicacion_resolucion) VALUES
    (1, 1, '2026-12-02 10:00:00', 'Cable de red dañado reemplazado; conectividad restablecida en toda la oficina.'),
    (2, 2, '2026-12-04 11:00:00', 'Se corrigió la cadena de conexión del sistema de facturación.'),
    (2, 2, '2026-12-08 15:00:00', 'Corrección definitiva aplicada y verificada con el usuario.'),
    (6, 2, '2026-12-05 08:40:00', 'Contraseña restablecida y confirmada por el usuario.'),
    (9, 4, '2026-11-21 16:00:00', 'Cable de video reemplazado; el monitor ya no parpadea.');
