-- Datos iniciales opcionales para probar MySQL (ejecutar después de database/farmacia.sql).
USE farmacia_utc;

INSERT INTO clientes (cedula, nombre, telefono, correo, fecha_registro) VALUES
('1-1234-0567', 'Ana Rodríguez', '8888-1234', 'ana.rodriguez@correo.com', CURDATE()),
('2-0456-0789', 'Carlos Jiménez', '8777-5678', 'carlos.jimenez@correo.com', CURDATE()),
('1-0987-0654', 'María Fernández', '8666-9012', 'maria.fernandez@correo.com', CURDATE());

INSERT INTO productos (tipo, codigo, nombre, descripcion, precio, stock,
    principio_activo, concentracion, presentacion, laboratorio, condicion_venta, fecha_vencimiento,
    marca, categoria) VALUES
('MEDICAMENTO', 'M001', 'Acetaminofén 500 mg', 'Analgésico', 1500.00, 100, 'Acetaminofén', '500 mg', 'Tabletas x 10', 'Stein', 0, DATE_ADD(CURDATE(), INTERVAL 2 YEAR), NULL, NULL),
('MEDICAMENTO', 'M002', 'Ibuprofeno 400 mg', 'Antiinflamatorio', 2200.00, 80, 'Ibuprofeno', '400 mg', 'Tabletas x 10', 'Stein', 0, DATE_ADD(CURDATE(), INTERVAL 18 MONTH), NULL, NULL),
('MEDICAMENTO', 'M003', 'Amoxicilina 500 mg', 'Antibiótico', 6500.00, 25, 'Amoxicilina', '500 mg', 'Cápsulas x 21', 'Gutis', 1, DATE_ADD(CURDATE(), INTERVAL 1 YEAR), NULL, NULL),
('MEDICAMENTO', 'M008', 'Diclofenaco gel 1 %', 'Lote vencido', 3900.00, 12, 'Diclofenaco', '1 %', 'Tubo 60 g', 'Stein', 0, DATE_SUB(CURDATE(), INTERVAL 10 DAY), NULL, NULL),
('ARTICULO', 'A001', 'Bloqueador solar FPS 50', 'Uso diario', 9500.00, 20, NULL, NULL, NULL, NULL, NULL, NULL, 'SolarMax', 'Protección solar'),
('ARTICULO', 'A002', 'Alcohol en gel 250 ml', 'Antibacterial', 2500.00, 50, NULL, NULL, NULL, NULL, NULL, NULL, 'CleanHands', 'Higiene');
