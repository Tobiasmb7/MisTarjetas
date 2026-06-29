using System;
using System.Globalization;
using MySql.Data.MySqlClient;

namespace Progra3Card.Administrativo
{
    class Program
    {
        private static string connectionString =
            "Server=localhost;Database=mi_banco_db;Uid=root;Pwd=;CharSet=utf8mb4;";

        // ────────────────────────────────────────────────────────────────────
        //  MENÚ PRINCIPAL
        // ────────────────────────────────────────────────────────────────────
        static void Main(string[] args)
        {
            bool salir = false;
            while (!salir)
            {
                Console.Clear();
                Console.WriteLine("========================================");
                Console.WriteLine("   SISTEMA ADMINISTRATIVO PROGRA3CARD  ");
                Console.WriteLine("========================================");
                Console.WriteLine("  1. Emitir Nueva Tarjeta (Alta de Cliente)");
                Console.WriteLine("  2. Listar Tarjetas");
                Console.WriteLine("  3. Ver Detalle de una Tarjeta / Cliente");
                Console.WriteLine("  4. Eliminar Tarjeta (Baja de Sistema)");
                Console.WriteLine("  5. Emitir Nueva Liquidación Mensual");
                Console.WriteLine("  6. Salir");
                Console.WriteLine("========================================");
                Console.Write("Seleccione una opción: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": MenuEmitirTarjeta();     break;
                    case "2": MenuListarTarjetas();    break;
                    case "3": MenuVerDetalleTarjeta(); break;
                    case "4": MenuEliminarTarjeta();   break;
                    case "5": MenuEmitirLiquidacion(); break;
                    case "6": salir = true;            break;
                    default:
                        Console.WriteLine("\nOpción no válida. Presione una tecla para continuar...");
                        Console.ReadKey();
                        break;
                }
            }

            Console.WriteLine("\n¡Hasta luego!");
        }

        // ────────────────────────────────────────────────────────────────────
        //  OPCIÓN 1 — EMITIR NUEVA TARJETA (ALTA DE CLIENTE)
        // ────────────────────────────────────────────────────────────────────
        static void MenuEmitirTarjeta()
        {
            Console.Clear();
            Console.WriteLine("--- EMITIR NUEVA TARJETA (ALTA DE CLIENTE) ---\n");

            Console.Write("Tipo de documento (DNI / PASAPORTE): ");
            string tipoDoc = Console.ReadLine()?.Trim().ToUpper() ?? "";

            if (tipoDoc != "DNI" && tipoDoc != "PASAPORTE")
            {
                MostrarError("Tipo de documento inválido. Debe ser DNI o PASAPORTE.");
                return;
            }

            Console.Write("Número de documento: ");
            string documento = Console.ReadLine()?.Trim() ?? "";

            Console.Write("Nombre: ");
            string nombre = Console.ReadLine()?.Trim() ?? "";

            Console.Write("Apellido: ");
            string apellido = Console.ReadLine()?.Trim() ?? "";

            Console.Write("Fecha de nacimiento (YYYY-MM-DD): ");
            string fechaNacimientoTexto = Console.ReadLine()?.Trim() ?? "";

            Console.Write("Email: ");
            string email = Console.ReadLine()?.Trim() ?? "";

            Console.Write("Número de tarjeta (16 dígitos): ");
            string numeroTarjeta = Console.ReadLine()?.Trim() ?? "";

            Console.WriteLine("\nBanco emisor:");
            Console.WriteLine("  1 - Banco Nación");
            Console.WriteLine("  2 - Banco Provincia");
            Console.WriteLine("  3 - Banco Galicia");
            Console.WriteLine("  4 - Banco Santander");
            Console.WriteLine("  5 - Banco BBVA");
            Console.WriteLine("  6 - Banco Macro");
            Console.Write("Seleccione (1-6): ");
            string bancoOpcion = Console.ReadLine()?.Trim() ?? "";
            string bancoEmisor = ObtenerBancoEmisor(bancoOpcion);

            Console.Write("Saldo inicial (ej: 1500,50): ");
            string saldoTexto = Console.ReadLine()?.Trim() ?? "0";

            // ── Validaciones ──────────────────────────────────────────────
            if (documento == "" || nombre == "" || apellido == "" ||
                fechaNacimientoTexto == "" || email == "" || numeroTarjeta == "")
            {
                MostrarError("Todos los campos son obligatorios.");
                return;
            }

            if (bancoEmisor == null)
            {
                MostrarError("Opción de banco no válida.");
                return;
            }

            if (numeroTarjeta.Length != 16 || !IsAllDigits(numeroTarjeta))
            {
                MostrarError("El número de tarjeta debe tener exactamente 16 dígitos numéricos.");
                return;
            }

            if (!DateTime.TryParseExact(fechaNacimientoTexto, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fechaNacimiento))
            {
                MostrarError("Formato de fecha inválido. Use YYYY-MM-DD (ej: 1990-05-20).");
                return;
            }

            decimal saldo = 0m;
            decimal.TryParse(saldoTexto.Replace(',', '.'),
                NumberStyles.Any, CultureInfo.InvariantCulture, out saldo);

            // ── Inserción en BD ───────────────────────────────────────────
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                // Insertar usuario solo si no existe
                if (!ExisteUsuario(connection, documento, tipoDoc))
                {
                    var insertUser =
                        "INSERT INTO usuarios (documento, tipo_doc, nombre, apellido, fecha_nacimiento, email) " +
                        "VALUES (@documento, @tipo_doc, @nombre, @apellido, @fecha_nacimiento, @email)";

                    using var cmdUser = new MySqlCommand(insertUser, connection);
                    cmdUser.Parameters.AddWithValue("@documento",        documento);
                    cmdUser.Parameters.AddWithValue("@tipo_doc",         tipoDoc);
                    cmdUser.Parameters.AddWithValue("@nombre",           nombre);
                    cmdUser.Parameters.AddWithValue("@apellido",         apellido);
                    cmdUser.Parameters.AddWithValue("@fecha_nacimiento", fechaNacimiento.ToString("yyyy-MM-dd"));
                    cmdUser.Parameters.AddWithValue("@email",            email);
                    cmdUser.ExecuteNonQuery();

                    Console.WriteLine("\n✔ Cliente registrado en el sistema.");
                }
                else
                {
                    Console.WriteLine("\n· El cliente ya existe en el sistema. Se asociará la nueva tarjeta.");
                }

                // Insertar tarjeta
                var insertTarjeta =
                    "INSERT INTO tarjetas (numero_tarjeta, banco_emisor, saldo, dni_titular) " +
                    "VALUES (@numero_tarjeta, @banco_emisor, @saldo, @dni_titular)";

                using var cmdTarjeta = new MySqlCommand(insertTarjeta, connection);
                cmdTarjeta.Parameters.AddWithValue("@numero_tarjeta", numeroTarjeta);
                cmdTarjeta.Parameters.AddWithValue("@banco_emisor",   bancoEmisor);
                cmdTarjeta.Parameters.AddWithValue("@saldo",          saldo);
                cmdTarjeta.Parameters.AddWithValue("@dni_titular",    documento);
                cmdTarjeta.ExecuteNonQuery();

                long numCuenta = cmdTarjeta.LastInsertedId;
                Console.WriteLine($"✔ Tarjeta emitida correctamente. Número de cuenta asignado: {numCuenta}");
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062) // Duplicate entry
                    MostrarError("Ya existe una tarjeta con ese número o ese cliente ya tiene una tarjeta asignada.");
                else
                    MostrarError("Error de base de datos: " + ex.Message);
                return;
            }
            catch (Exception ex)
            {
                MostrarError("Error inesperado: " + ex.Message);
                return;
            }

            Console.WriteLine("\nPresione una tecla para continuar...");
            Console.ReadKey();
        }

        // ────────────────────────────────────────────────────────────────────
        //  OPCIÓN 2 — LISTAR TARJETAS
        // ────────────────────────────────────────────────────────────────────
        static void MenuListarTarjetas()
        {
            Console.Clear();
            Console.WriteLine("--- LISTADO GENERAL DE TARJETAS ---\n");
            Console.WriteLine("{0,-10} {1,-18} {2,-22} {3,-12} {4,-15}",
                "Cta.", "Nro. Tarjeta", "Banco Emisor", "Estado", "DNI Titular");
            Console.WriteLine(new string('-', 82));

            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                var query =
                    "SELECT t.num_cuenta, t.numero_tarjeta, t.banco_emisor, t.estado, t.dni_titular, " +
                    "       u.nombre, u.apellido " +
                    "FROM tarjetas t " +
                    "JOIN usuarios u ON t.dni_titular = u.documento " +
                    "ORDER BY t.num_cuenta";

                using var cmd    = new MySqlCommand(query, connection);
                using var reader = cmd.ExecuteReader();

                bool hayRegistros = false;
                while (reader.Read())
                {
                    hayRegistros = true;
                    Console.WriteLine("{0,-10} {1,-18} {2,-22} {3,-12} {4,-15}  ({5} {6})",
                        reader["num_cuenta"],
                        reader["numero_tarjeta"],
                        reader["banco_emisor"],
                        reader["estado"],
                        reader["dni_titular"],
                        reader["nombre"],
                        reader["apellido"]);
                }

                if (!hayRegistros)
                    Console.WriteLine("No hay tarjetas registradas en el sistema.");
            }
            catch (Exception ex)
            {
                MostrarError("Error al consultar la base de datos: " + ex.Message);
                return;
            }

            Console.WriteLine("\nPresione una tecla para volver al menú...");
            Console.ReadKey();
        }

        // ────────────────────────────────────────────────────────────────────
        //  OPCIÓN 3 — VER DETALLE DE TARJETA / CLIENTE
        // ────────────────────────────────────────────────────────────────────
        static void MenuVerDetalleTarjeta()
        {
            Console.Clear();
            Console.WriteLine("--- DETALLE DE TARJETA Y CLIENTE ---\n");
            Console.Write("Número de cuenta a consultar: ");

            if (!int.TryParse(Console.ReadLine()?.Trim(), out int numCuenta))
            {
                MostrarError("Número de cuenta no válido.");
                return;
            }

            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                // Datos de tarjeta y usuario
                var query = @"
                    SELECT t.num_cuenta, t.numero_tarjeta, t.banco_emisor, t.estado, t.saldo,
                           u.documento, u.tipo_doc, u.nombre, u.apellido, u.email, u.fecha_nacimiento,
                           u.usuario
                    FROM tarjetas t
                    JOIN usuarios u ON t.dni_titular = u.documento
                    WHERE t.num_cuenta = @numCuenta";

                using var cmd    = new MySqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@numCuenta", numCuenta);
                using var reader = cmd.ExecuteReader();

                if (!reader.Read())
                {
                    MostrarError("No se encontró una tarjeta con ese número de cuenta.");
                    return;
                }

                Console.WriteLine("\n┌─ TARJETA ──────────────────────────────────");
                Console.WriteLine($"│  Nro. Cuenta  : {reader["num_cuenta"]}");
                Console.WriteLine($"│  Nro. Tarjeta : {reader["numero_tarjeta"]}");
                Console.WriteLine($"│  Banco Emisor : {reader["banco_emisor"]}");
                Console.WriteLine($"│  Estado       : {reader["estado"]}");
                Console.WriteLine($"│  Saldo        : $ {Convert.ToDecimal(reader["saldo"]):N2}");
                Console.WriteLine("├─ TITULAR ──────────────────────────────────");
                Console.WriteLine($"│  Tipo Doc.    : {reader["tipo_doc"]}");
                Console.WriteLine($"│  Documento    : {reader["documento"]}");
                Console.WriteLine($"│  Nombre       : {reader["nombre"]} {reader["apellido"]}");
                Console.WriteLine($"│  Nacimiento   : {reader["fecha_nacimiento"]}");
                Console.WriteLine($"│  Email        : {reader["email"]}");

                string usuarioWeb = reader["usuario"] == DBNull.Value ? "(no activado)" : reader["usuario"].ToString()!;
                Console.WriteLine($"│  Usuario web  : {usuarioWeb}");
                Console.WriteLine("└────────────────────────────────────────────");

                reader.Close();

                // Liquidaciones asociadas
                var queryLiq = @"
                    SELECT periodo, fecha_vencimiento, total_a_pagar, pago_minimo
                    FROM liquidaciones
                    WHERE num_cuenta = @numCuenta
                    ORDER BY periodo DESC";

                using var cmdLiq    = new MySqlCommand(queryLiq, connection);
                cmdLiq.Parameters.AddWithValue("@numCuenta", numCuenta);
                using var readerLiq = cmdLiq.ExecuteReader();

                Console.WriteLine("\n  LIQUIDACIONES:");
                Console.WriteLine("  {0,-10} {1,-14} {2,-16} {3,-14}",
                    "Período", "Vencimiento", "Total a pagar", "Pago mínimo");
                Console.WriteLine("  " + new string('-', 58));

                bool hayLiq = false;
                while (readerLiq.Read())
                {
                    hayLiq = true;
                    Console.WriteLine("  {0,-10} {1,-14} $ {2,-14:N2} $ {3,-12:N2}",
                        readerLiq["periodo"],
                        readerLiq["fecha_vencimiento"],
                        Convert.ToDecimal(readerLiq["total_a_pagar"]),
                        Convert.ToDecimal(readerLiq["pago_minimo"]));
                }

                if (!hayLiq)
                    Console.WriteLine("  (Sin liquidaciones registradas)");
            }
            catch (Exception ex)
            {
                MostrarError("Error al consultar la base de datos: " + ex.Message);
                return;
            }

            Console.WriteLine("\nPresione una tecla para volver al menú...");
            Console.ReadKey();
        }

        // ────────────────────────────────────────────────────────────────────
        //  OPCIÓN 4 — ELIMINAR TARJETA
        // ────────────────────────────────────────────────────────────────────
        static void MenuEliminarTarjeta()
        {
            Console.Clear();
            Console.WriteLine("--- ELIMINAR TARJETA DEL SISTEMA ---\n");
            Console.Write("Número de cuenta de la tarjeta a dar de baja: ");

            if (!int.TryParse(Console.ReadLine()?.Trim(), out int numCuenta))
            {
                MostrarError("Número de cuenta no válido.");
                return;
            }

            // Mostrar datos antes de confirmar
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                var query =
                    "SELECT t.numero_tarjeta, t.banco_emisor, u.nombre, u.apellido " +
                    "FROM tarjetas t JOIN usuarios u ON t.dni_titular = u.documento " +
                    "WHERE t.num_cuenta = @numCuenta";

                using var cmd    = new MySqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@numCuenta", numCuenta);
                using var reader = cmd.ExecuteReader();

                if (!reader.Read())
                {
                    MostrarError("No se encontró una tarjeta con ese número de cuenta.");
                    return;
                }

                Console.WriteLine($"\n  Tarjeta : {reader["numero_tarjeta"]}");
                Console.WriteLine($"  Banco   : {reader["banco_emisor"]}");
                Console.WriteLine($"  Titular : {reader["nombre"]} {reader["apellido"]}");
                reader.Close();

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n⚠  ADVERTENCIA: Se eliminará la tarjeta y TODAS sus liquidaciones asociadas.");
                Console.ResetColor();
                Console.Write("¿Confirma la baja? (S/N): ");

                if (Console.ReadLine()?.Trim().ToUpper() != "S")
                {
                    Console.WriteLine("\nOperación cancelada.");
                    Console.WriteLine("\nPresione una tecla para volver al menú...");
                    Console.ReadKey();
                    return;
                }

                // El CASCADE en la FK borra las liquidaciones automáticamente
                var delete = "DELETE FROM tarjetas WHERE num_cuenta = @numCuenta";
                using var cmdDel = new MySqlCommand(delete, connection);
                cmdDel.Parameters.AddWithValue("@numCuenta", numCuenta);
                int filas = cmdDel.ExecuteNonQuery();

                if (filas > 0)
                    Console.WriteLine("\n✔ Tarjeta eliminada correctamente del sistema.");
                else
                    Console.WriteLine("\nNo se pudo eliminar la tarjeta.");
            }
            catch (Exception ex)
            {
                MostrarError("Error al eliminar: " + ex.Message);
                return;
            }

            Console.WriteLine("\nPresione una tecla para volver al menú...");
            Console.ReadKey();
        }

        // ────────────────────────────────────────────────────────────────────
        //  OPCIÓN 5 — EMITIR LIQUIDACIÓN MENSUAL
        // ────────────────────────────────────────────────────────────────────
        static void MenuEmitirLiquidacion()
        {
            Console.Clear();
            Console.WriteLine("--- EMITIR NUEVA LIQUIDACIÓN MENSUAL ---\n");
            Console.Write("Número de cuenta: ");

            if (!int.TryParse(Console.ReadLine()?.Trim(), out int numCuenta))
            {
                MostrarError("Número de cuenta no válido.");
                return;
            }

            Console.Write("Período (YYYY-MM, ej: 2026-06): ");
            string periodo = Console.ReadLine()?.Trim() ?? "";

            Console.Write("Fecha de vencimiento (YYYY-MM-DD): ");
            string fechaVencimientoTexto = Console.ReadLine()?.Trim() ?? "";

            Console.Write("Total a pagar (ej: 25000,50): ");
            string totalTexto = Console.ReadLine()?.Trim() ?? "0";

            Console.Write("Pago mínimo (ej: 5000): ");
            string minimoTexto = Console.ReadLine()?.Trim() ?? "0";

            // ── Validaciones ──────────────────────────────────────────────
            if (periodo == "" || fechaVencimientoTexto == "")
            {
                MostrarError("Período y fecha de vencimiento son obligatorios.");
                return;
            }

            // Validar formato YYYY-MM
            if (periodo.Length != 7 || periodo[4] != '-' ||
                !int.TryParse(periodo.Substring(0, 4), out _) ||
                !int.TryParse(periodo.Substring(5, 2), out int mes) ||
                mes < 1 || mes > 12)
            {
                MostrarError("Formato de período inválido. Use YYYY-MM (ej: 2026-06).");
                return;
            }

            if (!DateTime.TryParseExact(fechaVencimientoTexto, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fechaVencimiento))
            {
                MostrarError("Formato de fecha inválido. Use YYYY-MM-DD (ej: 2026-07-10).");
                return;
            }

            if (!decimal.TryParse(totalTexto.Replace(',', '.'),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out decimal totalAPagar) || totalAPagar < 0)
            {
                MostrarError("El total a pagar no es un valor numérico válido.");
                return;
            }

            if (!decimal.TryParse(minimoTexto.Replace(',', '.'),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out decimal pagoMinimo) || pagoMinimo < 0)
            {
                MostrarError("El pago mínimo no es un valor numérico válido.");
                return;
            }

            if (pagoMinimo > totalAPagar)
            {
                MostrarError("El pago mínimo no puede ser mayor al total a pagar.");
                return;
            }

            // ── Inserción en BD ───────────────────────────────────────────
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                if (!ExisteTarjeta(connection, numCuenta))
                {
                    MostrarError("No existe ninguna tarjeta con ese número de cuenta.");
                    return;
                }

                // Verificar que no exista una liquidación para ese período y cuenta
                var queryDup =
                    "SELECT COUNT(*) FROM liquidaciones WHERE num_cuenta = @numCuenta AND periodo = @periodo";
                using var cmdDup = new MySqlCommand(queryDup, connection);
                cmdDup.Parameters.AddWithValue("@numCuenta", numCuenta);
                cmdDup.Parameters.AddWithValue("@periodo",   periodo);
                if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    MostrarError($"Ya existe una liquidación para el período {periodo} en esa cuenta.");
                    return;
                }

                var insert =
                    "INSERT INTO liquidaciones (num_cuenta, periodo, fecha_vencimiento, total_a_pagar, pago_minimo) " +
                    "VALUES (@num_cuenta, @periodo, @fecha_vencimiento, @total_a_pagar, @pago_minimo)";

                using var cmd = new MySqlCommand(insert, connection);
                cmd.Parameters.AddWithValue("@num_cuenta",        numCuenta);
                cmd.Parameters.AddWithValue("@periodo",           periodo);
                cmd.Parameters.AddWithValue("@fecha_vencimiento", fechaVencimiento.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@total_a_pagar",     totalAPagar);
                cmd.Parameters.AddWithValue("@pago_minimo",       pagoMinimo);
                cmd.ExecuteNonQuery();

                Console.WriteLine($"\n✔ Liquidación emitida correctamente.");
                Console.WriteLine($"   Cuenta  : {numCuenta}");
                Console.WriteLine($"   Período : {periodo}");
                Console.WriteLine($"   Total   : $ {totalAPagar:N2}");
                Console.WriteLine($"   Mínimo  : $ {pagoMinimo:N2}");
            }
            catch (Exception ex)
            {
                MostrarError("Error al guardar la liquidación: " + ex.Message);
                return;
            }

            Console.WriteLine("\nPresione una tecla para continuar...");
            Console.ReadKey();
        }

        // ────────────────────────────────────────────────────────────────────
        //  HELPERS
        // ────────────────────────────────────────────────────────────────────
        static bool ExisteUsuario(MySqlConnection conn, string documento, string tipoDoc)
        {
            var query = "SELECT COUNT(*) FROM usuarios WHERE documento = @documento AND tipo_doc = @tipo_doc";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@documento", documento);
            cmd.Parameters.AddWithValue("@tipo_doc",  tipoDoc);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        static bool ExisteTarjeta(MySqlConnection conn, int numCuenta)
        {
            var query = "SELECT COUNT(*) FROM tarjetas WHERE num_cuenta = @numCuenta";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@numCuenta", numCuenta);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        static string? ObtenerBancoEmisor(string opcion) => opcion switch
        {
            "1" => "Banco Nación",
            "2" => "Banco Provincia",
            "3" => "Banco Galicia",
            "4" => "Banco Santander",
            "5" => "Banco BBVA",
            "6" => "Banco Macro",
            _   => null,
        };

        static bool IsAllDigits(string s)
        {
            foreach (char c in s)
                if (!char.IsDigit(c)) return false;
            return true;
        }

        static void MostrarError(string mensaje)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n✖ {mensaje}");
            Console.ResetColor();
            Console.WriteLine("\nPresione una tecla para continuar...");
            Console.ReadKey();
        }
    }
}
