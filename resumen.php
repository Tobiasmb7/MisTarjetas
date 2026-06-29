<?php
session_start();
require_once 'db.php';

if (!isset($_SESSION['documento']) || !isset($_SESSION['tipo_doc'])) {
    header('Location: ingreso.html');
    exit;
}

$documento = $_SESSION['documento'];
$tipo_doc  = $_SESSION['tipo_doc'];

$connection = db_connect();

$sql = "SELECT u.nombre, u.apellido, u.email, u.tipo_doc, u.documento,
               t.num_cuenta, t.numero_tarjeta, t.banco_emisor, t.estado, t.saldo,
               l.periodo, l.fecha_vencimiento, l.total_a_pagar, l.pago_minimo
        FROM usuarios u
        JOIN tarjetas t ON u.documento = t.dni_titular
        LEFT JOIN liquidaciones l ON t.num_cuenta = l.num_cuenta
        WHERE u.documento = ? AND u.tipo_doc = ?
        ORDER BY t.num_cuenta, l.periodo DESC";

$stmt = mysqli_prepare($connection, $sql);
mysqli_stmt_bind_param($stmt, 'ss', $documento, $tipo_doc);
mysqli_stmt_execute($stmt);
$result = mysqli_stmt_get_result($stmt);

$user  = null;
$cards = [];   // BUG CORREGIDO: faltaba el $ en la declaración original

while ($row = mysqli_fetch_assoc($result)) {
    if ($user === null) {
        $user = [
            'nombre'    => $row['nombre'],
            'apellido'  => $row['apellido'],
            'email'     => $row['email'],
            'tipo_doc'  => $row['tipo_doc'],
            'documento' => $row['documento'],
        ];
    }

    $cardId = $row['num_cuenta'];
    if (!isset($cards[$cardId])) {
        $cards[$cardId] = [
            'num_cuenta'     => $row['num_cuenta'],
            'numero_tarjeta' => $row['numero_tarjeta'],
            'banco_emisor'   => $row['banco_emisor'],
            'estado'         => $row['estado'],
            'saldo'          => $row['saldo'],
            'liquidaciones'  => [],
        ];
    }

    if ($row['periodo'] !== null) {
        $cards[$cardId]['liquidaciones'][] = [
            'periodo'          => $row['periodo'],
            'fecha_vencimiento'=> $row['fecha_vencimiento'],
            'total_a_pagar'    => $row['total_a_pagar'],
            'pago_minimo'      => $row['pago_minimo'],
        ];
    }
}

mysqli_stmt_close($stmt);
db_close($connection);

if ($user === null) {
    header('Location: ingreso.html');
    exit;
}

// ── HTML ──────────────────────────────────────────────────────────────────────
echo '<!DOCTYPE html>';
echo '<html lang="es">';
echo '<head>';
echo '<meta charset="UTF-8">';
echo '<meta name="viewport" content="width=device-width, initial-scale=1.0">';
echo '<title>Resumen de Liquidaciones</title>';
echo '<script src="https://cdn.tailwindcss.com"></script>';
echo '</head>';
echo '<body class="bg-gray-100 text-gray-800">';

// Header
echo '<header class="bg-[#004691] text-white py-5 shadow-md">';
echo '<div class="max-w-6xl mx-auto px-6">';
echo '<div class="flex flex-col md:flex-row justify-between items-start md:items-center gap-4">';
echo '<div>';
echo '<h1 class="text-2xl font-bold">Mis Tarjetas</h1>';
echo '<p class="text-sm text-gray-200 mt-1">Bienvenido, ' . htmlspecialchars($user['nombre']) . ' ' . htmlspecialchars($user['apellido']) . '</p>';
echo '</div>';
echo '<a href="logout.php" class="bg-white text-[#004691] font-semibold px-4 py-2 rounded-full hover:bg-gray-100 text-sm">Cerrar sesión</a>';
echo '</div>';
echo '</div>';
echo '</header>';

echo '<main class="max-w-6xl mx-auto px-6 py-8">';

// Datos del titular
echo '<section class="bg-white rounded-3xl shadow-sm p-6 mb-8">';
echo '<h2 class="text-xl font-semibold mb-4">Datos del titular</h2>';
echo '<div class="grid grid-cols-1 md:grid-cols-3 gap-4">';
echo '<div><p class="text-sm text-gray-500">Nombre completo</p><p class="font-medium">' . htmlspecialchars($user['nombre']) . ' ' . htmlspecialchars($user['apellido']) . '</p></div>';
echo '<div><p class="text-sm text-gray-500">Email</p><p class="font-medium">' . htmlspecialchars($user['email']) . '</p></div>';
echo '<div><p class="text-sm text-gray-500">Documento</p><p class="font-medium">' . htmlspecialchars($user['tipo_doc']) . ' ' . htmlspecialchars($user['documento']) . '</p></div>';
echo '</div>';
echo '</section>';

// Tarjetas y liquidaciones
echo '<section class="space-y-10">';

if (empty($cards)) {
    echo '<div class="bg-white rounded-3xl shadow-sm p-6 text-center">';
    echo '<p class="text-gray-600">No se encontraron tarjetas asociadas a este usuario.</p>';
    echo '</div>';
} else {
    foreach ($cards as $card) {
        // Badge de estado
        $estadoColor = $card['estado'] === 'Activa'
            ? 'bg-green-100 text-green-800'
            : 'bg-red-100 text-red-800';

        echo '<div class="bg-white rounded-3xl shadow-sm p-6">';

        // Cabecera de la tarjeta
        echo '<div class="flex flex-col md:flex-row md:justify-between md:items-center gap-4 mb-6 pb-4 border-b border-gray-100">';
        echo '<div><p class="text-xs text-gray-500 uppercase font-semibold">Banco emisor</p><p class="font-semibold text-lg">' . htmlspecialchars($card['banco_emisor']) . '</p></div>';
        echo '<div><p class="text-xs text-gray-500 uppercase font-semibold">Número de tarjeta</p><p class="font-mono font-semibold">' . htmlspecialchars($card['numero_tarjeta']) . '</p></div>';
        echo '<div><p class="text-xs text-gray-500 uppercase font-semibold">Estado</p><span class="inline-block px-3 py-1 rounded-full text-sm font-semibold ' . $estadoColor . '">' . htmlspecialchars($card['estado']) . '</span></div>';
        echo '<div><p class="text-xs text-gray-500 uppercase font-semibold">Saldo disponible</p><p class="font-semibold text-lg">$' . number_format($card['saldo'], 2, ',', '.') . '</p></div>';
        echo '</div>';

        // Liquidaciones
        if (empty($card['liquidaciones'])) {
            echo '<p class="text-gray-500 text-sm">Aún no hay liquidaciones registradas para esta tarjeta.</p>';
        } else {
            echo '<h3 class="text-sm font-semibold text-gray-500 uppercase mb-3">Historial de liquidaciones</h3>';
            echo '<div class="overflow-x-auto">';
            echo '<table class="min-w-full text-left text-sm">';
            echo '<thead>';
            echo '<tr class="border-b border-gray-200">';
            echo '<th class="px-4 py-3 text-gray-500 font-semibold uppercase text-xs">Período</th>';
            echo '<th class="px-4 py-3 text-gray-500 font-semibold uppercase text-xs">Vencimiento</th>';
            echo '<th class="px-4 py-3 text-gray-500 font-semibold uppercase text-xs">Total a pagar</th>';
            echo '<th class="px-4 py-3 text-gray-500 font-semibold uppercase text-xs">Pago mínimo</th>';
            echo '</tr>';
            echo '</thead>';
            echo '<tbody>';

            $esUltima = true;
            foreach ($card['liquidaciones'] as $liquidacion) {
                $rowClass = $esUltima ? 'bg-blue-50' : '';
                $esUltima = false;
                echo '<tr class="border-b border-gray-100 ' . $rowClass . '">';
                echo '<td class="px-4 py-4 font-medium">' . htmlspecialchars($liquidacion['periodo']) . ($rowClass ? ' <span class="ml-2 text-xs bg-[#004691] text-white px-2 py-0.5 rounded-full">Última</span>' : '') . '</td>';
                echo '<td class="px-4 py-4">' . htmlspecialchars($liquidacion['fecha_vencimiento']) . '</td>';
                echo '<td class="px-4 py-4 font-semibold">$' . number_format($liquidacion['total_a_pagar'], 2, ',', '.') . '</td>';
                echo '<td class="px-4 py-4">$' . number_format($liquidacion['pago_minimo'], 2, ',', '.') . '</td>';
                echo '</tr>';
            }

            echo '</tbody></table>';
            echo '</div>';
        }

        echo '</div>';
    }
}

echo '</section>';
echo '</main>';

echo '<footer class="bg-white py-6 shadow-inner mt-10">';
echo '<div class="max-w-6xl mx-auto px-6 text-center text-sm text-gray-500">Portal de consultas Progra3card</div>';
echo '</footer>';
echo '</body></html>';
