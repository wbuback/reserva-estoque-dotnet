using ReservaEstoque.Dominio;

namespace ReservaEstoque.Aplicacao;

internal sealed class ReservasEmMemoria
{
    // A mesma trava protege a leitura, a baixa e o registro da reserva no processo.
    private readonly Lock _trava = new();
    private readonly Estoque _estoque = new(new Dictionary<string, int>
    {
        ["CABO-USB"] = 1,
        ["SUPORTE-MESA"] = 5
    });

    public Produto? ConsultarProduto(string sku)
    {
        lock (_trava)
            return _estoque.ConsultarProduto(sku);
    }

    public Reserva? ConsultarReserva(Guid id)
    {
        lock (_trava)
            return _estoque.ConsultarReserva(id);
    }

    public ResultadoReserva Reservar(Guid id, string? sku, int quantidade)
    {
        lock (_trava)
            return _estoque.Reservar(id, sku, quantidade);
    }
}
