namespace ReservaEstoque.Dominio;

internal sealed class Estoque(IReadOnlyDictionary<string, int> saldosIniciais)
{
    private readonly Dictionary<string, int> _saldos = new(saldosIniciais, StringComparer.Ordinal);
    private readonly Dictionary<Guid, Reserva> _reservas = [];

    public Produto? ConsultarProduto(string sku)
    {
        sku = NormalizarSku(sku);
        return _saldos.TryGetValue(sku, out var saldo) ? new Produto(sku, saldo) : null;
    }

    public Reserva? ConsultarReserva(Guid id) => _reservas.GetValueOrDefault(id);

    public ResultadoReserva Reservar(Guid id, string? sku, int quantidade)
    {
        if (id == Guid.Empty || string.IsNullOrWhiteSpace(sku) || quantidade <= 0)
            return new(EstadoReserva.PedidoInvalido);

        sku = NormalizarSku(sku);
        if (_reservas.TryGetValue(id, out var existente))
        {
            return existente.Sku == sku && existente.Quantidade == quantidade
                ? new(EstadoReserva.Repetida, existente)
                : new(EstadoReserva.IdEmUso);
        }

        if (!_saldos.TryGetValue(sku, out var saldo))
            return new(EstadoReserva.ProdutoInexistente);

        if (quantidade > saldo)
            return new(EstadoReserva.SaldoInsuficiente);

        var reserva = new Reserva(id, sku, quantidade);
        _reservas.Add(id, reserva);
        _saldos[sku] = saldo - quantidade;

        return new(EstadoReserva.Criada, reserva);
    }

    private static string NormalizarSku(string sku) => sku.Trim().ToUpperInvariant();
}

internal sealed record Produto(string Sku, int Saldo);
internal sealed record Reserva(Guid Id, string Sku, int Quantidade);

internal enum EstadoReserva
{
    PedidoInvalido,
    ProdutoInexistente,
    SaldoInsuficiente,
    IdEmUso,
    Criada,
    Repetida
}

internal sealed record ResultadoReserva(EstadoReserva Estado, Reserva? Reserva = null);
