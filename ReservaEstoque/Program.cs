using ReservaEstoque.Aplicacao;
using ReservaEstoque.Dominio;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ReservasEmMemoria>();

var app = builder.Build();

app.MapGet("/estoque/{sku}", IResult (string sku, ReservasEmMemoria reservas) =>
    reservas.ConsultarProduto(sku) is { } produto
        ? TypedResults.Ok(produto)
        : TypedResults.NotFound());

app.MapGet("/reservas/{id:guid}", IResult (Guid id, ReservasEmMemoria reservas) =>
    reservas.ConsultarReserva(id) is { } reserva
        ? TypedResults.Ok(reserva)
        : TypedResults.NotFound())
    .WithName("ConsultarReserva");

app.MapPut("/reservas/{id:guid}", IResult (Guid id, PedidoReserva pedido, ReservasEmMemoria reservas) =>
    reservas.Reservar(id, pedido.Sku, pedido.Quantidade) switch
    {
        { Estado: EstadoReserva.Criada, Reserva: { } reserva } =>
            TypedResults.CreatedAtRoute(reserva, "ConsultarReserva", new { id }),
        { Estado: EstadoReserva.Repetida, Reserva: { } reserva } => TypedResults.Ok(reserva),
        { Estado: EstadoReserva.PedidoInvalido } => TypedResults.Problem(
            statusCode: 400, title: "Informe um ID, um SKU e uma quantidade positiva."),
        { Estado: EstadoReserva.ProdutoInexistente } => TypedResults.Problem(
            statusCode: 404, title: "Produto inexistente."),
        { Estado: EstadoReserva.SaldoInsuficiente } => TypedResults.Problem(
            statusCode: 409, title: "Saldo insuficiente."),
        { Estado: EstadoReserva.IdEmUso } => TypedResults.Problem(
            statusCode: 409, title: "O ID já pertence a uma reserva com outros dados."),
        _ => throw new InvalidOperationException("Resultado de reserva inválido.")
    });

app.Run();

internal sealed record PedidoReserva(string? Sku, int Quantidade);

public partial class Program;
