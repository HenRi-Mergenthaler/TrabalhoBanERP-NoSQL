# LanHouse M - Fase 2 (NoSQL / MongoDB)

Sistema desktop de gerenciamento de lan house feito em **C# com Windows Forms (.NET 8)**.

Na Fase 1 o sistema usava PostgreSQL (Supabase). Nesta Fase 2 o banco foi substituído pelo **MongoDB Atlas**, e todas as consultas da aplicação foram reescritas para o MongoDB usando o driver oficial `MongoDB.Driver`.

## Entregáveis

| Item | Onde está |
|---|---|
| (a) Código-fonte da aplicação | este repositório (`TrabalhoBan.sln`) |
| (b) Script de criação do banco | [`Banco/criar_banco.js`](Banco/criar_banco.js) |
| (c) Instruções de compilação e execução | [`INSTRUCOES.txt`](INSTRUCOES.txt) |

## Testar rápido

O arquivo [`conexao.txt`](conexao.txt) já vem com a connection string de um cluster de teste no MongoDB Atlas, com os dados de exemplo carregados. É só abrir o `TrabalhoBan.sln`, apertar F5 e entrar com **admin / admin**.

> **Atenção:** essa credencial é **temporária** e foi publicada só para facilitar os testes da avaliação. O usuário e a senha serão excluídos do Atlas depois. Para usar o seu próprio banco, siga o [`INSTRUCOES.txt`](INSTRUCOES.txt).

## Funcionalidades

- Login de funcionários
- Dashboard com computadores livres, sessões abertas, faturamento do dia e estoque baixo
- Sessões: iniciar sessão em um computador, adicionar consumo, encerrar e receber o pagamento
- Cadastro de computadores (com a compra/aquisição), clientes, funcionários e produtos
- Reposição de estoque e colocação de computadores em manutenção
- Relatórios: pagamentos, faturamento por forma de pagamento, produtos mais vendidos, uso dos computadores e clientes que mais gastaram

## Modelo NoSQL

Banco `lanhouse` com as coleções:

| Coleção | Origem na Fase 1 | Observação |
|---|---|---|
| `computador` | tabela `computador` | |
| `cliente` | tabela `cliente` | `cpf` com índice único |
| `funcionario` | tabela `funcionario` | `login` com índice único |
| `produto` | tabela `produto` | |
| `aquisicao` | tabela `aquisicao` | referencia `computador.codigo` |
| `sessao` | tabelas `sessao` + `consumo` + `pagamento` | consumo e pagamento ficam **embutidos** no documento da sessão |
| `contadores` | sequências (identity) | gera os códigos numéricos (`codigo`) |

Exemplo de documento da coleção `sessao`:

```json
{
  "codigo": 1,
  "hora_inicio": "2026-12-01T14:00:00Z",
  "hora_fim": "2026-12-01T16:00:00Z",
  "cpf_cliente": 12345678901,
  "codigo_computador": 1,
  "consumo": [
    { "codigo": 1, "codigo_produto": 1, "nome_produto": "Refrigerante Lata", "preco": 6.00, "quantidade": 2, "data": "2026-12-01T14:30:00Z" }
  ],
  "pagamento": { "codigo": 1, "data": "2026-12-01T16:00:00Z", "valor": 32.50, "forma_de_pagamento": 1 }
}
```

O consumo e o pagamento só existem dentro de uma sessão e são sempre lidos junto com ela, por isso foram embutidos. Os itens de consumo guardam o nome e o preço do produto no momento da venda, então o histórico não muda se o preço do produto mudar depois.

As regras que no PostgreSQL ficavam nas chaves estrangeiras (não apagar produto já consumido, cliente com sessões etc.) agora são verificadas na aplicação. A estrutura dos documentos é validada pelo `$jsonSchema` de cada coleção.

## Tecnologias

- C# / .NET 8 / Windows Forms
- MongoDB Atlas
- MongoDB.Driver
