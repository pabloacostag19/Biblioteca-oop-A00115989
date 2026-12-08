-- ===== LIMPIEZA (permite ejecutar el script varias veces) =====
DROP TABLE IF EXISTS prestamos;
DROP TABLE IF EXISTS libros;
DROP TABLE IF EXISTS socios;
DROP TABLE IF EXISTS autores;

-- ===== 1. TABLAS =====

-- Autores de los libros
CREATE TABLE autores (
    id SERIAL PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL UNIQUE,
    nacionalidad VARCHAR(50) NOT NULL,
    anio_nacimiento INT NOT NULL CHECK (anio_nacimiento BETWEEN 1000 AND 2100)
);

-- Libros (cada libro tiene un autor)
CREATE TABLE libros (
    id SERIAL PRIMARY KEY,
    titulo VARCHAR(150) NOT NULL,
    isbn VARCHAR(20) NOT NULL UNIQUE,
    categoria VARCHAR(50) NOT NULL,
    anio_publicacion INT NOT NULL CHECK (anio_publicacion BETWEEN 1000 AND 2100),
    copias INT NOT NULL CHECK (copias >= 0),
    autor_id INT NOT NULL REFERENCES autores(id)
);

-- Socios de la biblioteca
CREATE TABLE socios (
    id SERIAL PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    email VARCHAR(100) NOT NULL UNIQUE,
    telefono VARCHAR(20) NOT NULL,
    ciudad VARCHAR(50) NOT NULL,
    fecha_registro DATE NOT NULL DEFAULT CURRENT_DATE
);

-- Tabla intermedia: relación muchos a muchos entre socios y libros
CREATE TABLE prestamos (
    id SERIAL PRIMARY KEY,
    libro_id INT NOT NULL REFERENCES libros(id),
    socio_id INT NOT NULL REFERENCES socios(id),
    fecha_prestamo DATE NOT NULL DEFAULT CURRENT_DATE,
    fecha_devolucion DATE,
    CHECK (fecha_devolucion IS NULL OR fecha_devolucion >= fecha_prestamo),
    UNIQUE (libro_id, socio_id, fecha_prestamo)
);

-- ===== 2. DATOS (mínimo 8 por tabla) =====

INSERT INTO autores (nombre, nacionalidad, anio_nacimiento) VALUES
('Gabriel García Márquez', 'Colombiana', 1927),
('Julia Alvarez', 'Dominicana', 1950),
('Isabel Allende', 'Chilena', 1942),
('Jorge Luis Borges', 'Argentina', 1899),
('Miguel de Cervantes', 'Española', 1547),
('Mario Vargas Llosa', 'Peruana', 1936),
('Juan Bosch', 'Dominicana', 1909),
('Julio Cortázar', 'Argentina', 1914),
('Pablo Neruda', 'Chilena', 1904);

INSERT INTO libros (titulo, isbn, categoria, anio_publicacion, copias, autor_id) VALUES
('Cien años de soledad', 'ISBN-0001', 'Novela', 1967, 5, 1),
('El amor en los tiempos del cólera', 'ISBN-0002', 'Novela', 1985, 4, 1),
('En el tiempo de las mariposas', 'ISBN-0003', 'Novela histórica', 1994, 3, 2),
('La casa de los espíritus', 'ISBN-0004', 'Novela', 1982, 4, 3),
('Ficciones', 'ISBN-0005', 'Cuentos', 1944, 3, 4),
('Don Quijote de la Mancha', 'ISBN-0006', 'Clásico', 1605, 6, 5),
('La ciudad y los perros', 'ISBN-0007', 'Novela', 1963, 3, 6),
('La Mañosa', 'ISBN-0008', 'Novela', 1936, 2, 7),
('Rayuela', 'ISBN-0009', 'Novela', 1963, 3, 8),
('El Aleph', 'ISBN-0010', 'Cuentos', 1949, 2, 4);

INSERT INTO socios (nombre, email, telefono, ciudad, fecha_registro) VALUES
('Diomar', 'diomar@mail.com', '809-555-0101', 'Santo Domingo', '2026-09-01'),
('Ana Pérez', 'ana@mail.com', '809-555-0102', 'Santiago', '2026-09-03'),
('Carlos Gómez', 'carlos@mail.com', '809-555-0103', 'Santo Domingo', '2026-09-10'),
('María Rodríguez', 'maria@mail.com', '809-555-0104', 'La Vega', '2026-09-15'),
('José Martínez', 'jose@mail.com', '809-555-0105', 'Santiago', '2026-09-20'),
('Laura Fernández', 'laura@mail.com', '809-555-0106', 'Santo Domingo', '2026-10-01'),
('Pedro Díaz', 'pedro@mail.com', '809-555-0107', 'La Vega', '2026-10-05'),
('Sofía Ramírez', 'sofia@mail.com', '809-555-0108', 'Santiago', '2026-10-12'),
('Luis Castillo', 'luis@mail.com', '809-555-0109', 'Santo Domingo', '2026-10-20');

INSERT INTO prestamos (libro_id, socio_id, fecha_prestamo, fecha_devolucion) VALUES
(1, 1, '2026-10-01', '2026-10-10'),
(2, 2, '2026-10-03', '2026-10-15'),
(1, 3, '2026-10-05', NULL),
(3, 1, '2026-10-12', NULL),
(5, 4, '2026-10-14', '2026-10-25'),
(6, 5, '2026-10-20', NULL),
(4, 2, '2026-10-22', NULL),
(7, 6, '2026-11-01', '2026-11-09'),
(1, 7, '2026-11-03', NULL),
(9, 3, '2026-11-05', NULL),
(10, 8, '2026-11-10', NULL),
(2, 1, '2026-11-15', NULL);

-- ===== 3. CONSULTAS SELECT (10) =====

-- 1. ORDER BY: libros por título
SELECT id, titulo, categoria, copias FROM libros ORDER BY titulo;

-- 2. WHERE: novelas publicadas después de 1980
SELECT titulo, anio_publicacion FROM libros
WHERE categoria = 'Novela' AND anio_publicacion > 1980;

-- 3. INNER JOIN: cada libro con su autor
SELECT l.titulo, a.nombre AS autor
FROM libros l INNER JOIN autores a ON a.id = l.autor_id
ORDER BY a.nombre;

-- 4. LEFT JOIN + GROUP BY: autores y su cantidad de libros (incluye los que tienen 0)
SELECT a.nombre, COUNT(l.id) AS total_libros
FROM autores a LEFT JOIN libros l ON l.autor_id = a.id
GROUP BY a.nombre ORDER BY total_libros DESC;

-- 5. GROUP BY: libros y copias por categoría
SELECT categoria, COUNT(*) AS titulos, SUM(copias) AS copias_totales
FROM libros GROUP BY categoria ORDER BY titulos DESC;

-- 6. HAVING: autores con más de un libro
SELECT a.nombre, COUNT(*) AS total
FROM autores a INNER JOIN libros l ON l.autor_id = a.id
GROUP BY a.nombre HAVING COUNT(*) > 1;

-- 7. INNER JOIN + GROUP BY: préstamos por socio
SELECT s.nombre, COUNT(*) AS prestamos
FROM socios s INNER JOIN prestamos p ON p.socio_id = s.id
GROUP BY s.nombre ORDER BY prestamos DESC;

-- 8. Subconsulta: libros con más copias que el promedio
SELECT titulo, copias FROM libros
WHERE copias > (SELECT AVG(copias) FROM libros);

-- 9. JOIN de tres tablas + WHERE: préstamos pendientes de devolver
SELECT s.nombre AS socio, l.titulo, p.fecha_prestamo
FROM prestamos p
INNER JOIN socios s ON s.id = p.socio_id
INNER JOIN libros l ON l.id = p.libro_id
WHERE p.fecha_devolucion IS NULL
ORDER BY p.fecha_prestamo;

-- 10. LEFT JOIN: socios que nunca han pedido un libro
SELECT s.nombre, s.ciudad
FROM socios s LEFT JOIN prestamos p ON p.socio_id = s.id
WHERE p.id IS NULL;
