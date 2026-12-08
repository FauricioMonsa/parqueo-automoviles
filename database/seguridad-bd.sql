CREATE SEQUENCE IF NOT EXISTS user_08."PRQRol_id_seq" AS BIGINT START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE IF NOT EXISTS user_08."PRQUsuario_id_seq" AS BIGINT START WITH 1 INCREMENT BY 1;

CREATE TABLE IF NOT EXISTS user_08."PRQRol" (
    id BIGINT NOT NULL DEFAULT nextval('user_08."PRQRol_id_seq"'::regclass),
    nombre VARCHAR(80) NOT NULL,
    descripcion VARCHAR(255),
    CONSTRAINT prq_rol_pk PRIMARY KEY (id),
    CONSTRAINT prq_rol_nombre_uq UNIQUE (nombre)
);
ALTER SEQUENCE user_08."PRQRol_id_seq" OWNED BY user_08."PRQRol".id;

CREATE TABLE IF NOT EXISTS user_08."PRQUsuario" (
    id BIGINT NOT NULL DEFAULT nextval('user_08."PRQUsuario_id_seq"'::regclass),
    email VARCHAR(254) NOT NULL,
    nombre VARCHAR(160),
    proveedor VARCHAR(80),
    fecha_registro TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT now(),
    CONSTRAINT prq_usuario_pk PRIMARY KEY (id),
    CONSTRAINT prq_usuario_email_uq UNIQUE (email)
);
ALTER SEQUENCE user_08."PRQUsuario_id_seq" OWNED BY user_08."PRQUsuario".id;

CREATE TABLE IF NOT EXISTS user_08."PRQUsuarioRol" (
    usuario_id BIGINT NOT NULL,
    rol_id BIGINT NOT NULL,
    CONSTRAINT prq_usuario_rol_pk PRIMARY KEY (usuario_id, rol_id),
    CONSTRAINT prq_usuario_rol_usuario_fk FOREIGN KEY (usuario_id)
        REFERENCES user_08."PRQUsuario" (id) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT prq_usuario_rol_rol_fk FOREIGN KEY (rol_id)
        REFERENCES user_08."PRQRol" (id) ON UPDATE CASCADE ON DELETE CASCADE
);

INSERT INTO user_08."PRQRol" (nombre, descripcion)
VALUES
    ('Solo lectura', 'Consulta de la información del sistema.'),
    ('Cajero', 'Registra ingresos, salidas y cobros.'),
    ('Administrador', 'Administración completa del sistema.')
ON CONFLICT (nombre) DO NOTHING;


