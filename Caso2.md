# Caso 2

## 1. Las reservas se pierden

En `Reservas.Datos/RegistroDatos.cs` el repositorio de reservas estaba registrado como `Transient`, mientras que los de salas y usuarios eran `Singleton`. Cada petición arrancaba con una lista nueva: la reserva se guardaba, el sistema redirigía a "Mis reservas" y no aparecía nada. Además, la comprobación de horarios siempre revisaba una lista vacía, así que no podía detectar choques. Lo dejé como `Singleton`, igual que los otros dos repositorios en memoria.
