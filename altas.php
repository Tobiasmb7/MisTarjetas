<?php
session_start();
require_once 'db.php';

function mostrarMensaje($titulo, $mensaje, $link)
{
    echo '<!DOCTYPE html>';
    echo '<html lang="es">';
    echo '<head><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1.0"><title>' . htmlspecialchars($titulo) . '</title><script src="https://cdn.tailwindcss.com"></script></head>';
    echo '<body class="bg-gray-100 min-h-screen flex items-center justify-center p-6">';
    echo '<div class="bg-white rounded-xl shadow-xl max-w-xl w-full p-8 text-center">';
    echo '<h1 class="text-2xl font-bold text-[#004691] mb-4">' . htmlspecialchars($titulo) . '</h1>';
    echo '<p class="text-gray-700 mb-6">' . $mensaje . '</p>';
    echo '<a href="' . htmlspecialchars($link) . '" class="inline-block bg-[#004691] hover:bg-blue-800 text-white font-semibold py-3 px-6 rounded-lg">Continuar</a>';
    echo '</div>';
    echo '</body></html>';
}

if ($_SERVER['REQUEST_METHOD'] !== 'POST' || !isset($_POST['registrar'])) {
    header('Location: registro.html');
    exit;
}

$tipo_doc        = trim($_POST['tipo_doc'] ?? '');
$documento       = trim($_POST['documento'] ?? '');
$nombre          = trim($_POST['nombre'] ?? '');
$apellido        = trim($_POST['apellido'] ?? '');   // BUG CORREGIDO: faltaba el $
$fecha_nacimiento = trim($_POST['fecha_nacimiento'] ?? '');
$email           = trim($_POST['email'] ?? '');
$usuario         = trim($_POST['usuario'] ?? '');
$passwordA       = trim($_POST['passwordA'] ?? '');
$passwordB       = trim($_POST['passwordB'] ?? '');

$errors = [];

if (!in_array($tipo_doc, ['DNI', 'PASAPORTE'], true)) {
    $errors[] = 'El tipo de documento no es válido.';
}

if ($documento === '' || $nombre === '' || $apellido === '' || $fecha_nacimiento === '' || $email === '' || $usuario === '') {
    $errors[] = 'Todos los campos son obligatorios.';
}

if ($passwordA === '' || $passwordB === '') {
    $errors[] = 'Debe ingresar ambas contraseñas.';
} elseif ($passwordA !== $passwordB) {
    $errors[] = 'Las contraseñas no coinciden.';
} elseif (strlen($passwordA) < 4) {
    $errors[] = 'La contraseña debe tener al menos 4 caracteres.';
}

if (!filter_var($email, FILTER_VALIDATE_EMAIL)) {
    $errors[] = 'El correo electrónico no tiene un formato válido.';
}

if (!DateTime::createFromFormat('Y-m-d', $fecha_nacimiento)) {
    $errors[] = 'La fecha de nacimiento no tiene un formato válido.';
}

if (!empty($errors)) {
    mostrarMensaje('Error al activar la cuenta', implode('<br>', $errors), 'registro.html');
    exit;
}

$connection = db_connect();

// Verificar que el documento tenga una tarjeta cargada por el banco
$query = "SELECT u.usuario FROM usuarios u JOIN tarjetas t ON u.documento = t.dni_titular WHERE u.documento = ? AND u.tipo_doc = ?";
$stmt = mysqli_prepare($connection, $query);
mysqli_stmt_bind_param($stmt, 'ss', $documento, $tipo_doc);
mysqli_stmt_execute($stmt);
mysqli_stmt_store_result($stmt);

if (mysqli_stmt_num_rows($stmt) === 0) {
    mysqli_stmt_close($stmt);
    db_close($connection);
    mostrarMensaje('Activación fallida', 'No existe una tarjeta registrada para ese documento en el sistema.', 'registro.html');
    exit;
}

mysqli_stmt_bind_result($stmt, $usuarioExistente);
mysqli_stmt_fetch($stmt);
mysqli_stmt_close($stmt);

// Verificar que la cuenta no haya sido activada ya
if ($usuarioExistente !== null && $usuarioExistente !== '') {
    db_close($connection);
    mostrarMensaje('Usuario ya activado', 'La cuenta web ya fue activada. Inicie sesión o utilice otro documento.', 'ingreso.html');
    exit;
}

// Verificar que el nombre de usuario no esté tomado por otro cliente
$queryUser = "SELECT COUNT(*) FROM usuarios WHERE usuario = ? AND documento != ?";
$stmtUser  = mysqli_prepare($connection, $queryUser);
mysqli_stmt_bind_param($stmtUser, 'ss', $usuario, $documento);
mysqli_stmt_execute($stmtUser);
mysqli_stmt_bind_result($stmtUser, $countUser);
mysqli_stmt_fetch($stmtUser);
mysqli_stmt_close($stmtUser);

if ($countUser > 0) {
    db_close($connection);
    mostrarMensaje('Usuario no disponible', 'El nombre de usuario elegido ya está en uso. Por favor elija otro.', 'registro.html');
    exit;
}

// Activar la cuenta: actualizar datos personales + credenciales
$updateSql  = "UPDATE usuarios SET nombre = ?, apellido = ?, fecha_nacimiento = ?, email = ?, usuario = ?, password = ? WHERE documento = ? AND tipo_doc = ?";
$updateStmt = mysqli_prepare($connection, $updateSql);
mysqli_stmt_bind_param($updateStmt, 'ssssssss', $nombre, $apellido, $fecha_nacimiento, $email, $usuario, $passwordA, $documento, $tipo_doc);
$success = mysqli_stmt_execute($updateStmt);
mysqli_stmt_close($updateStmt);
db_close($connection);

if ($success) {
    mostrarMensaje('Cuenta activada', 'Su usuario web ha sido activado correctamente. Ya puede ingresar con sus credenciales.', 'ingreso.html');
} else {
    mostrarMensaje('Error', 'Ocurrió un problema al guardar los datos. Intente nuevamente más tarde.', 'registro.html');
}
