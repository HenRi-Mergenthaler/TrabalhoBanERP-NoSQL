# LanHouse M - Fase 2 (MongoDB)

Video mostrando as mudanças: https://youtu.be/Ogr45ddMqlg
Sistema pra gerenciar uma lan house, feito em C# com Windows Forms (.NET 8).

Na fase 1 a gente usava PostgreSQL no Supabase. Nessa fase 2 trocamos o banco pelo MongoDB Atlas e reescrevemos todas as consultas usando o MongoDB.Driver.

## O que tem no repositorio

- Codigo fonte: `TrabalhoBan.sln` e as pastas do projeto
- Script do banco: `Banco/criar_banco.js`
- Como compilar e rodar: `INSTRUCOES.txt`
- Executavel pronto: na aba **Releases** do GitHub (LanHouseERPNoSQL.zip)

## Pra testar

O `conexao.txt` ja vem com a conexao do nosso cluster de teste no Atlas, com uns dados de exemplo. So abrir o `TrabalhoBan.sln`, dar F5 e entrar com:

- usuario: `admin`
- senha: `admin`

Ou baixar o zip do executavel na aba Releases, extrair e abrir o `TrabalhoBan.exe` (o Windows pode dar aviso de seguranca, so clicar em "Mais informacoes" e "Executar assim mesmo"). Pra rodar o exe precisa ter o .NET 8 Desktop Runtime instalado.

Obs: essa senha do banco e temporaria, deixamos ela aqui so pra facilitar a avaliacao. Depois ela vai ser excluida do Atlas. Pra usar outro banco e so seguir o `INSTRUCOES.txt` e trocar a linha do `conexao.txt`.

## Funcionalidades

- Login dos funcionarios
- Dashboard (pcs livres, sessoes abertas, faturamento do dia, produtos com estoque baixo)
- Sessoes: iniciar sessao num pc, adicionar consumo, encerrar e receber o pagamento
- Cadastro de computadores (junto com a compra), clientes, funcionarios e produtos
- Repor estoque e colocar pc em manutencao
- Relatorios: pagamentos, faturamento por forma de pagamento, produtos mais vendidos, uso dos computadores e clientes que mais gastaram

## Como ficou o banco

Banco `lanhouse`, com essas colecoes:

- `computador`, `cliente`, `funcionario`, `produto` e `aquisicao`: mesma coisa das tabelas da fase 1
- `sessao`: juntamos as tabelas sessao, consumo e pagamento num documento so. O consumo virou uma lista dentro da sessao e o pagamento um objeto dentro dela
- `contadores`: usado pra gerar os codigos (no Postgres era o identity)

Exemplo de uma sessao:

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

Escolhemos colocar o consumo e o pagamento dentro da sessao porque eles so existem junto com ela e a gente sempre busca tudo junto, assim nao precisa de join. O item de consumo guarda o nome e o preco do produto na hora da venda, entao se o preco mudar depois o historico continua certo.

Como o Mongo nao tem chave estrangeira, as regras tipo "nao deixar apagar produto que ja foi vendido" ou "cliente que ja tem sessao" ficaram no codigo. E cada colecao tem um `$jsonSchema` pra validar os campos.

## Tecnologias

- C# / .NET 8 / Windows Forms
- MongoDB Atlas
- MongoDB.Driver
