-- Base de datos de Farmacia UTC (MySQL 8).
-- Se puede ejecutar varias veces: borra y recrea toda la base.

DROP DATABASE IF EXISTS farmacia_utc;
CREATE DATABASE farmacia_utc CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE farmacia_utc;

CREATE TABLE clientes (
    id             INT AUTO_INCREMENT PRIMARY KEY,
    cedula         VARCHAR(20)  NOT NULL,
    nombre         VARCHAR(100) NOT NULL,
    telefono       VARCHAR(20)  NOT NULL,
    correo         VARCHAR(100) NOT NULL,
    fecha_registro DATE         NOT NULL,
    CONSTRAINT uq_clientes_cedula UNIQUE (cedula)
);

-- Una sola tabla para toda la jerarquía de Producto.
-- La columna "tipo" indica qué clase crear y qué columnas se usan.
CREATE TABLE productos (
    id                INT AUTO_INCREMENT PRIMARY KEY,
    tipo              ENUM('MEDICAMENTO', 'ARTICULO') NOT NULL,
    codigo            VARCHAR(20)   NOT NULL,
    nombre            VARCHAR(100)  NOT NULL,
    descripcion       VARCHAR(255)  NOT NULL DEFAULT '',
    precio            DECIMAL(12,2) NOT NULL,
    stock             INT           NOT NULL,
    -- Solo medicamentos
    principio_activo  VARCHAR(100)  NULL,
    concentracion     VARCHAR(50)   NULL,
    presentacion      VARCHAR(100)  NULL,
    laboratorio       VARCHAR(100)  NULL,
    condicion_venta   TINYINT       NULL,  -- 0 Libre, 1 BajoReceta, 2 Controlado
    fecha_vencimiento DATE          NULL,
    -- Solo artículos de cuidado personal
    marca             VARCHAR(100)  NULL,
    categoria         VARCHAR(100)  NULL,
    CONSTRAINT uq_productos_codigo UNIQUE (codigo),
    CONSTRAINT ck_productos_precio CHECK (precio > 0),
    CONSTRAINT ck_productos_stock CHECK (stock >= 0)
);

CREATE TABLE recetas (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    numero        VARCHAR(30)  NOT NULL,
    nombre_medico VARCHAR(100) NOT NULL,
    codigo_medico VARCHAR(30)  NOT NULL,
    fecha_emision DATE         NOT NULL
);

CREATE TABLE ventas (
    id                 INT AUTO_INCREMENT PRIMARY KEY,
    numero_comprobante VARCHAR(20)  NOT NULL,
    fecha              DATETIME     NOT NULL,
    cliente_id         INT          NOT NULL,
    nombre_cliente     VARCHAR(100) NOT NULL,
    receta_id          INT          NULL,
    CONSTRAINT uq_ventas_numero UNIQUE (numero_comprobante),
    CONSTRAINT fk_ventas_cliente FOREIGN KEY (cliente_id) REFERENCES clientes (id),
    CONSTRAINT fk_ventas_receta FOREIGN KEY (receta_id) REFERENCES recetas (id)
);

-- Guarda una copia de los datos del producto para que el histórico no cambie.
CREATE TABLE detalle_venta (
    id              INT AUTO_INCREMENT PRIMARY KEY,
    venta_id        INT           NOT NULL,
    producto_id     INT           NOT NULL,
    codigo_producto VARCHAR(20)   NOT NULL,
    nombre_producto VARCHAR(100)  NOT NULL,
    cantidad        INT           NOT NULL,
    precio_unitario DECIMAL(12,2) NOT NULL,
    tasa_impuesto   DECIMAL(5,4)  NOT NULL,
    requiere_receta BOOLEAN       NOT NULL,
    CONSTRAINT fk_detalle_venta FOREIGN KEY (venta_id) REFERENCES ventas (id) ON DELETE CASCADE,
    CONSTRAINT fk_detalle_producto FOREIGN KEY (producto_id) REFERENCES productos (id),
    CONSTRAINT ck_detalle_cantidad CHECK (cantidad > 0)
);
