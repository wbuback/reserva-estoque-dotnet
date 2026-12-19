using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ReservaEstoque.Tests;

public sealed class ReservasTests
{
    [Fact]
    public async Task Repetir_a_reserva_devolve_o_mesmo_resultado_sem_segunda_baixa()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var cliente = app.CreateClient();
        var rota = $"/reservas/{Guid.NewGuid()}";

        using var criada = await cliente.PutAsJsonAsync(rota, new { Sku = "CABO-USB", Quantidade = 1 });
        using var repetida = await cliente.PutAsJsonAsync(rota, new { Sku = " cabo-usb ", Quantidade = 1 });
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        Assert.Equal(new Uri(cliente.BaseAddress!, rota), criada.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, repetida.StatusCode);

        using var consulta = await cliente.GetAsync(criada.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        var confirmacao = await criada.Content.ReadAsStringAsync();
        Assert.Equal(confirmacao, await repetida.Content.ReadAsStringAsync());
        Assert.Equal(confirmacao, await consulta.Content.ReadAsStringAsync());

        var estoque = await cliente.GetFromJsonAsync<Produto>("/estoque/CABO-USB");
        Assert.Equal(0, estoque?.Saldo);
    }

    [Fact]
    public async Task Dois_pedidos_concorrentes_disputam_uma_unica_unidade()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var cliente = app.CreateClient();
        var pedido = new { Sku = "CABO-USB", Quantidade = 1 };
        var primeira = cliente.PutAsJsonAsync($"/reservas/{Guid.NewGuid()}", pedido);
        var segunda = cliente.PutAsJsonAsync($"/reservas/{Guid.NewGuid()}", pedido);

        await Task.WhenAll(primeira, segunda);
        using var resposta1 = await primeira;
        using var resposta2 = await segunda;

        var codigos = new[] { resposta1.StatusCode, resposta2.StatusCode };
        Assert.Contains(HttpStatusCode.Created, codigos);
        Assert.Contains(HttpStatusCode.Conflict, codigos);
        var estoque = await cliente.GetFromJsonAsync<Produto>("/estoque/CABO-USB");
        Assert.Equal(0, estoque?.Saldo);
    }

    [Fact]
    public async Task Reutilizar_o_id_com_outra_quantidade_nao_altera_o_estoque()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var cliente = app.CreateClient();
        var rota = $"/reservas/{Guid.NewGuid()}";

        using var criada = await cliente.PutAsJsonAsync(rota, new { Sku = "SUPORTE-MESA", Quantidade = 1 });
        using var conflito = await cliente.PutAsJsonAsync(rota, new { Sku = "SUPORTE-MESA", Quantidade = 2 });

        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflito.StatusCode);
        var estoque = await cliente.GetFromJsonAsync<Produto>("/estoque/SUPORTE-MESA");
        Assert.Equal(4, estoque?.Saldo);
    }

    [Theory]
    [InlineData("CABO-USB", 0, HttpStatusCode.BadRequest)]
    [InlineData("CABO-USB", -1, HttpStatusCode.BadRequest)]
    [InlineData(" ", 1, HttpStatusCode.BadRequest)]
    [InlineData("SEM-CADASTRO", 1, HttpStatusCode.NotFound)]
    [InlineData("CABO-USB", 2, HttpStatusCode.Conflict)]
    public async Task Recusar_pedido_preserva_o_saldo_e_deixa_o_id_disponivel(
        string sku, int quantidade, HttpStatusCode statusEsperado)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var cliente = app.CreateClient();
        var rota = $"/reservas/{Guid.NewGuid()}";

        using var recusada = await cliente.PutAsJsonAsync(rota, new { Sku = sku, Quantidade = quantidade });
        Assert.Equal(statusEsperado, recusada.StatusCode);

        using var consulta = await cliente.GetAsync(rota);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
        var estoque = await cliente.GetFromJsonAsync<Produto>("/estoque/CABO-USB");
        Assert.Equal(1, estoque?.Saldo);

        using var criada = await cliente.PutAsJsonAsync(rota, new { Sku = "CABO-USB", Quantidade = 1 });
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
    }

    private sealed record Produto(string Sku, int Saldo);
}
