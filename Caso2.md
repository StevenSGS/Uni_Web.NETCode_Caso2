# Caso 2

## 1. Las reservas se pierden

En `Reservas.Datos/RegistroDatos.cs` el repositorio de reservas estaba registrado como `Transient`, mientras que los de salas y usuarios eran `Singleton`. Cada petición arrancaba con una lista nueva: la reserva se guardaba, el sistema redirigía a "Mis reservas" y no aparecía nada. Además, la comprobación de horarios siempre revisaba una lista vacía, así que no podía detectar choques. Lo dejé como `Singleton`, igual que los otros dos repositorios en memoria.

## 2. Cualquiera podía ver todas las reservas

`AdminController` no tenía `[Authorize(Roles = "Admin")]`. El enlace del menú solo se le mostraba al administrador, pero esconder el enlace no protege la ruta: entrando a `/Admin/Reservas` con la sesión de un estudiante, la página cargaba igual y mostraba las reservas de todos. Le agregué el atributo con el rol; ahora el estudiante cae en "Acceso denegado".

## 3. Reservas de otros usuarios

`Detalle` y `Cancelar` trabajaban solo con el id de la reserva. Con la sesión de un estudiante bastaba cambiar el número en `/Reservas/Detalle/2` para ver la reserva de otra persona, y el POST de cancelar tampoco revisaba de quién era. Pasé la comprobación a `ServicioReservas`: si no es el dueño ni un administrador, lanza `AccesoDenegadoException` y el controlador responde con el acceso denegado. El administrador sigue viendo y cancelando todo desde su listado.

## 4. La contraseña quedaba en el log

En `CuentaController.Ingresar` el registro del intento incluía la contraseña: `_logger.LogInformation("... usuario {Correo}, contraseña {Clave}", vm.Correo, vm.Clave)`. En la consola del servidor se leía la clave completa de cada usuario que intentaba entrar, correcta o no. Cualquiera con acceso a los logs se quedaba con credenciales válidas. Dejé el mensaje solo con el correo.

## 5. Formularios sin validación antiforgery

Todas las acciones POST (`Ingresar`, `Salir`, `Crear`, `Cancelar`) aceptaban la petición sin revisar el token. Los formularios sí traían el `__RequestVerificationToken` porque el tag helper lo agrega solo, pero al servidor nunca le importaba: mandé el POST sin ese campo y pasaba igual. Así, una página externa podía crear o cancelar reservas con la sesión de la víctima. Puse `[ValidateAntiForgeryToken]` en las cuatro acciones.

## 6. Reservas que se traslapaban

La comprobación comparaba solo la hora de inicio de la reserva nueva contra las existentes (`reserva.Inicio >= r.Inicio && reserva.Inicio < r.Fin`). Si la sala estaba ocupada de 10 a 11 y alguien pedía de 9 a 12, o de 9:30 a 10:30, no encontraba choque y dejaba pasar las dos. La condición correcta es la de intervalos: `inicio < r.Fin && fin > r.Inicio`. Además moví la creación a `ServicioReservas`, porque esa regla no pertenece al controlador.

## 7. Fechas sin validar

El formulario aceptaba cualquier fecha. Se podía reservar con la hora de fin antes que la de inicio, por ejemplo de 12:00 a 11:00, o en un día que ya había pasado, y la reserva se guardaba igual. Una duración negativa además rompe cualquier cálculo que se haga después con esos horarios. Agregué las dos comprobaciones en `ServicioReservas.Crear`, antes del solapamiento.

## 8. Error 500 con una reserva que no existe

Al abrir `/Reservas/Detalle/999` con un id que no existía, el controlador seguía con un `null` y la vista fallaba. El navegador recibía un 500 con el stack trace completo y las rutas del proyecto. Ahora la reserva no encontrada devuelve 404, tanto en el detalle como al cancelar, y la página de errores detallada quedó solo para Development; en producción se muestra la vista de error normal.
