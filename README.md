# Reserva de estoque em .NET

Uma loja tem um cabo em estoque e recebe dois pedidos quase ao mesmo tempo. Qual deles pode ser confirmado? Esta API resolve a disputa em uma simulação local e mostra onde ficam a regra de negócio, o controle de concorrência e o contrato HTTP.

## Rode no seu computador

Instale o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) e execute na raiz do repositório:

```sh
dotnet run --project ReservaEstoque --urls http://127.0.0.1:5080
```

Os dados são fictícios. A API começa com uma unidade de `CABO-USB` e cinco de `SUPORTE-MESA`. O estado fica em memória e volta ao saldo inicial a cada reinício. A aplicação usa apenas o ASP.NET Core incluído no SDK.

Em outro terminal, consulte o saldo e faça a primeira reserva:

```sh
curl -i http://127.0.0.1:5080/estoque/CABO-USB

curl -i -X PUT http://127.0.0.1:5080/reservas/aaaaaaaa-0000-4000-8000-000000000001 \
  -H 'Content-Type: application/json' \
  -d '{"sku":"CABO-USB","quantidade":1}'
```

O `201 Created` traz o endereço da reserva no cabeçalho `Location`. Repita o mesmo `PUT` e confira o `200 OK` com a mesma reserva. Troque o último dígito do ID para `2` e confira o `409 Conflict` por saldo insuficiente.

| Rota | Resultado |
| --- | --- |
| `GET /estoque/{sku}` | `200` com o saldo ou `404` para produto desconhecido. |
| `GET /reservas/{id}` | `200` com a reserva ou `404` para ID desconhecido. |
| `PUT /reservas/{id}` | `201` na criação, `200` na repetição, `400` para pedido inválido, `404` para produto desconhecido ou `409` em caso de conflito. |

## Leia a arquitetura na ordem de uma requisição

1. [API](ReservaEstoque/Program.cs) recebe o JSON, chama a aplicação e traduz o resultado para HTTP.
2. [Aplicação](ReservaEstoque/Aplicacao/ReservasEmMemoria.cs) mantém uma instância do estoque no processo e coordena o acesso concorrente. A mesma trava cobre a operação inteira, da consulta à baixa e ao registro.
3. [Domínio](ReservaEstoque/Dominio/Estoque.cs) decide se o pedido é válido, se o saldo cobre a quantidade e se o ID já representa aquela reserva. O domínio usa apenas tipos do .NET.

Um único projeto ASP.NET Core reúne essas partes. O teste chama a API pelo mesmo contrato que o `curl`. Caso o serviço precise de várias instâncias, a proteção teria de ficar no armazenamento compartilhado, com a baixa condicional e o registro do ID na mesma transação.

## Confira o comportamento

```sh
dotnet test
```

Os testes sobem a API em memória e cobrem pedidos concorrentes, repetição de uma reserva, reaproveitamento indevido de ID e recusas sem alteração de saldo. Na primeira execução, o SDK restaura as dependências de teste pelo NuGet.

Experimente disputar a última unidade com dois pedidos diferentes. Qual resposta o seu checkout mostraria para quem chegou depois?
