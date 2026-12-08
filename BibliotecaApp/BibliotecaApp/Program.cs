using Npgsql;

// Conexión a la base de datos
const string connString = "Host=localhost;Port=5432;Database=biblioteca;Username=postgres;Password=TU_CONTRASEÑA_BRO";

await using var conn = new NpgsqlConnection(connString);
try
{
    await conn.OpenAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"No se pudo conectar a PostgreSQL: {ex.Message}");
    return;
}

// Menú de opciones (se repite hasta elegir 0)
bool salir = false;
while (!salir)
{
    Console.Clear();
    Console.WriteLine("==============================");
    Console.WriteLine("       SISTEMA BIBLIOTECA");
    Console.WriteLine("==============================");
    Console.WriteLine(" 1. Listar libros");
    Console.WriteLine(" 2. Buscar libro por categoría");
    Console.WriteLine(" 3. Ver préstamos (JOIN)");
    Console.WriteLine(" 4. Estadística por categoría");
    Console.WriteLine(" 5. Agregar libro");
    Console.WriteLine(" 6. Actualizar copias de un libro");
    Console.WriteLine(" 7. Eliminar libro");
    Console.WriteLine(" 0. Salir");
    Console.WriteLine("==============================");
    Console.Write("Seleccione una opción: ");

    string? opcion = Console.ReadLine()?.Trim();
    Console.WriteLine();

    try
    {
        switch (opcion)
        {
            case "1": await ListarLibros(); break;
            case "2": await BuscarPorCategoria(); break;
            case "3": await VerPrestamos(); break;
            case "4": await Estadistica(); break;
            case "5": await AgregarLibro(); break;
            case "6": await ActualizarCopias(); break;
            case "7": await EliminarLibro(); break;
            case "0": salir = true; Console.WriteLine("¡Hasta luego!"); break;
            default: Console.WriteLine("Opción inválida. Elija un número del menú."); break;
        }
    }
    catch (PostgresException ex)
    {
        Console.WriteLine($"Error de base de datos: {MensajeAmigable(ex)}");
    }
    catch (NpgsqlException ex)
    {
        Console.WriteLine($"Error de conexión con la base de datos: {ex.Message}");
    }

    if (!salir)
    {
        Console.WriteLine("\nPresione una tecla para continuar...");
        Console.ReadKey();
    }
}

// 1. Listar libros
async Task ListarLibros()
{
    Console.WriteLine("--- Libros ---");
    await using var cmd = new NpgsqlCommand(
        "SELECT id, titulo, categoria, anio_publicacion, copias FROM libros ORDER BY id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        Console.WriteLine($"{reader.GetInt32(0),3}. {reader.GetString(1),-35} {reader.GetString(2),-18} {reader.GetInt32(3)} - {reader.GetInt32(4)} copias");
    }
}

// 2. Buscar libros por categoría (consulta con parámetro)
async Task BuscarPorCategoria()
{
    string categoria = Pedir("Categoría (ej. Novela, Cuentos): ");
    await using var cmd = new NpgsqlCommand(
        "SELECT titulo, categoria, copias FROM libros WHERE categoria ILIKE @cat ORDER BY titulo", conn);
    cmd.Parameters.AddWithValue("cat", $"%{categoria}%");
    await using var reader = await cmd.ExecuteReaderAsync();
    int total = 0;
    while (await reader.ReadAsync())
    {
        Console.WriteLine($"- {reader.GetString(0),-35} {reader.GetString(1),-18} {reader.GetInt32(2)} copias");
        total++;
    }
    if (total == 0) Console.WriteLine("No hay libros en esa categoría.");
}

// 3. Ver préstamos con JOIN (socio, libro y fechas)
async Task VerPrestamos()
{
    Console.WriteLine("Socio              Libro                               Prestado     Devolución");
    const string sql = """
        SELECT s.nombre AS socio, l.titulo, p.fecha_prestamo::text AS prestado,
               COALESCE(p.fecha_devolucion::text, 'Pendiente') AS devolucion
        FROM prestamos p
        JOIN socios s ON s.id = p.socio_id
        JOIN libros l ON l.id = p.libro_id
        ORDER BY p.fecha_prestamo
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine($"{reader["socio"],-18} {reader["titulo"],-35} {reader["prestado"],-12} {reader["devolucion"]}");
}

// 4. Estadística: títulos y copias por categoría (COUNT, SUM, GROUP BY)
async Task Estadistica()
{
    Console.WriteLine("Categoría          Títulos  Copias");
    const string sql = """
        SELECT categoria, COUNT(*) AS titulos, SUM(copias) AS copias_totales
        FROM libros
        GROUP BY categoria
        ORDER BY titulos DESC
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine($"{reader["categoria"],-18} {reader["titulos"],-8} {reader["copias_totales"]}");
}

// Muestra los autores para elegir su id al agregar un libro
async Task MostrarAutores()
{
    Console.WriteLine("--- Autores disponibles ---");
    await using var cmd = new NpgsqlCommand("SELECT id, nombre FROM autores ORDER BY id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine($"{reader.GetInt32(0),3}. {reader.GetString(1)}");
    Console.WriteLine();
}

// 5. Agregar libro (INSERT)
async Task AgregarLibro()
{
    await MostrarAutores();
    string titulo = Pedir("Título: ");
    string isbn = Pedir("ISBN: ");
    string categoria = Pedir("Categoría: ");
    int anio = PedirEntero("Año de publicación: ", 1000);
    int copias = PedirEntero("Número de copias: ");
    int autorId = PedirEntero("Id del autor: ", 1);

    await using var cmd = new NpgsqlCommand(
        "INSERT INTO libros (titulo, isbn, categoria, anio_publicacion, copias, autor_id) VALUES (@t, @i, @c, @a, @co, @au) RETURNING id", conn);
    cmd.Parameters.AddWithValue("t", titulo);
    cmd.Parameters.AddWithValue("i", isbn);
    cmd.Parameters.AddWithValue("c", categoria);
    cmd.Parameters.AddWithValue("a", anio);
    cmd.Parameters.AddWithValue("co", copias);
    cmd.Parameters.AddWithValue("au", autorId);

    var id = await cmd.ExecuteScalarAsync();
    Console.WriteLine($"Libro agregado con id {id}.");
}

// 6. Actualizar copias de un libro (UPDATE)
async Task ActualizarCopias()
{
    int id = PedirEntero("Id del libro: ", 1);
    int copias = PedirEntero("Nuevo número de copias: ");

    await using var cmd = new NpgsqlCommand("UPDATE libros SET copias = @c WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("c", copias);
    cmd.Parameters.AddWithValue("id", id);

    int filas = await cmd.ExecuteNonQueryAsync();
    Console.WriteLine(filas > 0 ? "Copias actualizadas." : "No existe un libro con ese id.");
}

// 7. Eliminar libro con confirmación (DELETE)
async Task EliminarLibro()
{
    int id = PedirEntero("Id del libro a eliminar: ", 1);
    if (Pedir("¿Seguro? (s/n): ").ToLower() != "s")
    {
        Console.WriteLine("Cancelado.");
        return;
    }

    await using var cmd = new NpgsqlCommand("DELETE FROM libros WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("id", id);

    int filas = await cmd.ExecuteNonQueryAsync();
    Console.WriteLine(filas > 0 ? "Libro eliminado." : "No existe un libro con ese id.");
}

// Traduce los errores de PostgreSQL a mensajes claros
string MensajeAmigable(PostgresException ex) => ex.SqlState switch
{
    "23505" => "Ya existe un registro con ese valor único (por ejemplo, el ISBN).",
    "23503" => "No se puede completar: hay datos relacionados (autor inexistente o libro con préstamos).",
    "23514" => "Un valor no cumple las reglas de la tabla (revise el año y las copias).",
    "23502" => "Falta un dato obligatorio.",
    _ => ex.MessageText
};

// Validación de entradas del usuario
string Pedir(string mensaje)
{
    while (true)
    {
        Console.Write(mensaje);
        string? valor = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(valor)) return valor;
        Console.WriteLine("El valor no puede estar vacío.");
    }
}

int PedirEntero(string mensaje, int minimo = 0)
{
    while (true)
    {
        if (int.TryParse(Pedir(mensaje), out int numero) && numero >= minimo) return numero;
        Console.WriteLine($"Debe ser un número entero mayor o igual a {minimo}.");
    }
}
