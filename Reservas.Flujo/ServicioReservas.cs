using Reservas.Abstracciones;

namespace Reservas.Flujo;

public class ServicioReservas : IServicioReservas
{
    private readonly IRepositorioReservas _reservas;
    private readonly IRepositorioSalas _salas;

    public ServicioReservas(IRepositorioReservas reservas, IRepositorioSalas salas)
    {
        _reservas = reservas;
        _salas = salas;
    }

    public IReadOnlyList<Sala> ListarSalas() => _salas.ObtenerTodas();

    public Reserva Crear(int salaId, DateTime inicio, DateTime fin, string motivo, string correo)
    {
        if (fin <= inicio)
            throw new ReglaNegocioException("La hora de fin debe ser posterior a la de inicio.");

        if (inicio < DateTime.Now)
            throw new ReglaNegocioException("No se puede reservar en el pasado.");

        var ocupada = _reservas.ObtenerTodas().Any(r =>
            r.SalaId == salaId
            && r.Estado == EstadoReserva.Confirmada
            && inicio < r.Fin
            && fin > r.Inicio);

        if (ocupada)
            throw new ReglaNegocioException("La sala ya está reservada en ese horario.");

        var reserva = new Reserva
        {
            SalaId = salaId,
            UsuarioCorreo = correo,
            Inicio = inicio,
            Fin = fin,
            Motivo = motivo
        };

        _reservas.Agregar(reserva);
        return reserva;
    }

    public Reserva Obtener(int id, string correo, bool esAdmin)
    {
        var reserva = _reservas.ObtenerPorId(id) ?? throw new NoEncontradoException("Reserva", id);

        if (!esAdmin && !string.Equals(reserva.UsuarioCorreo, correo, StringComparison.OrdinalIgnoreCase))
            throw new AccesoDenegadoException();

        return reserva;
    }

    public void Cancelar(int id, string correo, bool esAdmin)
    {
        var reserva = Obtener(id, correo, esAdmin);
        reserva.Estado = EstadoReserva.Cancelada;
        _reservas.Actualizar(reserva);
    }

    public IReadOnlyList<Reserva> MisReservas(string correo) =>
        _reservas.ObtenerPorUsuario(correo).OrderBy(r => r.Inicio).ToList();

    public IReadOnlyList<Reserva> Todas() => _reservas.ObtenerTodas().OrderBy(r => r.Inicio).ToList();
}
