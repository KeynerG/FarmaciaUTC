-- Base poblada para demostración final en MySQL (ejecutar después de database/farmacia.sql).
USE farmacia_utc;

INSERT INTO clientes (cedula, nombre, telefono, correo, fecha_registro) VALUES
('1-1234-0567', 'Ana Rodríguez', '8888-1234', 'ana.rodriguez@correo.com', CURDATE()),
('2-0456-0789', 'Carlos Jiménez', '8777-5678', 'carlos.jimenez@correo.com', CURDATE()),
('1-0987-0654', 'María Fernández', '8666-9012', 'maria.fernandez@correo.com', CURDATE()),
('3-0321-0123', 'José Vargas', '8555-3456', 'jose.vargas@correo.com', CURDATE()),
('4-0111-0222', 'Laura Mora', '8444-7890', 'laura.mora@correo.com', CURDATE());

INSERT INTO productos (tipo, codigo, nombre, descripcion, precio, stock,
    principio_activo, concentracion, presentacion, laboratorio, condicion_venta, fecha_vencimiento, marca, categoria) VALUES
('MEDICAMENTO', 'M001', 'Acetaminofén 500 mg', 'Analgésico', 1500.00, 97, 'Acetaminofén', '500 mg', 'Tabletas x 10', 'Stein', 0, DATE_ADD(CURDATE(), INTERVAL 2 YEAR), NULL, NULL),
('MEDICAMENTO', 'M002', 'Ibuprofeno 400 mg', 'Antiinflamatorio', 2200.00, 77, 'Ibuprofeno', '400 mg', 'Tabletas x 10', 'Stein', 0, DATE_ADD(CURDATE(), INTERVAL 18 MONTH), NULL, NULL),
('MEDICAMENTO', 'M003', 'Amoxicilina 500 mg', 'Antibiótico', 6500.00, 24, 'Amoxicilina', '500 mg', 'Cápsulas x 21', 'Gutis', 1, DATE_ADD(CURDATE(), INTERVAL 1 YEAR), NULL, NULL),
('MEDICAMENTO', 'M005', 'Omeprazol 20 mg', 'Protector gástrico', 3500.00, 4, 'Omeprazol', '20 mg', 'Cápsulas x 14', 'Gutis', 0, DATE_ADD(CURDATE(), INTERVAL 10 MONTH), NULL, NULL),
('MEDICAMENTO', 'M006', 'Clonazepam 2 mg', 'Psicotrópico controlado', 9800.00, 9, 'Clonazepam', '2 mg', 'Tabletas x 30', 'Roche', 2, DATE_ADD(CURDATE(), INTERVAL 1 YEAR), NULL, NULL),
('MEDICAMENTO', 'M007', 'Jarabe para la tos', 'Próximo a vencer', 4200.00, 15, 'Dextrometorfano', '15 mg/5 ml', 'Frasco 120 ml', 'Calox', 0, DATE_ADD(CURDATE(), INTERVAL 20 DAY), NULL, NULL),
('MEDICAMENTO', 'M008', 'Diclofenaco gel 1 %', 'Lote vencido', 3900.00, 12, 'Diclofenaco', '1 %', 'Tubo 60 g', 'Stein', 0, DATE_SUB(CURDATE(), INTERVAL 10 DAY), NULL, NULL),
('ARTICULO', 'A001', 'Bloqueador solar FPS 50', 'Uso diario', 9500.00, 19, NULL, NULL, NULL, NULL, NULL, NULL, 'SolarMax', 'Protección solar'),
('ARTICULO', 'A002', 'Alcohol en gel 250 ml', 'Antibacterial', 2500.00, 49, NULL, NULL, NULL, NULL, NULL, NULL, 'CleanHands', 'Higiene'),
('ARTICULO', 'A003', 'Pañales etapa 3 x 30', 'Stock bajo', 8900.00, 3, NULL, NULL, NULL, NULL, NULL, NULL, 'BebéFeliz', 'Bebé');

INSERT INTO recetas (numero, nombre_medico, codigo_medico, fecha_emision) VALUES
('R-1001', 'Dr. Luis Solís', 'MED-4521', DATE_SUB(CURDATE(), INTERVAL 10 DAY)),
('R-1002', 'Dra. Paula Castro', 'MED-3310', DATE_SUB(CURDATE(), INTERVAL 3 DAY));

INSERT INTO ventas (numero_comprobante, fecha, cliente_id, nombre_cliente, receta_id) VALUES
('F-000001', DATE_SUB(NOW(), INTERVAL 35 DAY), 1, 'Ana Rodríguez', NULL),
('F-000002', DATE_SUB(NOW(), INTERVAL 10 DAY), 2, 'Carlos Jiménez', 1),
('F-000003', DATE_SUB(NOW(), INTERVAL 3 DAY), 4, 'José Vargas', 2);

INSERT INTO detalle_venta (venta_id, producto_id, codigo_producto, nombre_producto, cantidad, precio_unitario, tasa_impuesto, requiere_receta) VALUES
(1, 1, 'M001', 'Acetaminofén 500 mg', 2, 1500.00, 0.0200, FALSE),
(1, 9, 'A002', 'Alcohol en gel 250 ml', 1, 2500.00, 0.1300, FALSE),
(2, 3, 'M003', 'Amoxicilina 500 mg', 1, 6500.00, 0.0200, TRUE),
(2, 1, 'M001', 'Acetaminofén 500 mg', 1, 1500.00, 0.0200, FALSE),
(3, 5, 'M006', 'Clonazepam 2 mg', 1, 9800.00, 0.0200, TRUE),
(3, 8, 'A001', 'Bloqueador solar FPS 50', 1, 9500.00, 0.1300, FALSE);
