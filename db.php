<?php
function db_connect() {
    $host = '127.0.0.1';
    $user = 'root';
    $password = '';
    $database = 'mi_banco_db';

    $connection = mysqli_connect($host, $user, $password, $database);
    if (!$connection) {
        die('Error de conexión: ' . mysqli_connect_error());
    }

    mysqli_set_charset($connection, 'utf8mb4');
    return $connection;
}

function db_close($connection) {
    if ($connection) {
        mysqli_close($connection);
    }
}
