db = db.getSiblingDB("lanhouse");

["computador", "cliente", "funcionario", "produto", "aquisicao", "sessao", "contadores"].forEach(function (nome) {
    db.getCollection(nome).drop();
});

db.createCollection("computador", {
    validator: {
        $jsonSchema: {
            bsonType: "object",
            required: ["codigo", "processador", "status", "valor_hora", "valor_corujao"],
            properties: {
                codigo: { bsonType: "long", description: "Codigo do computador" },
                processador: { bsonType: "string" },
                placa_de_video: { bsonType: ["string", "null"] },
                memoria_ram: { bsonType: ["int", "long", "null"] },
                status: { bsonType: ["int", "long"], enum: [0, 1, 2], description: "0 = Livre, 1 = Ocupado, 2 = Indisponivel" },
                valor_hora: { bsonType: "number", minimum: 0 },
                valor_corujao: { bsonType: "number", minimum: 0 }
            }
        }
    }
});

db.createCollection("cliente", {
    validator: {
        $jsonSchema: {
            bsonType: "object",
            required: ["cpf", "nome"],
            properties: {
                cpf: { bsonType: "long", description: "CPF sem ponto e traco" },
                nome: { bsonType: "string" },
                telefone: { bsonType: ["long", "null"] },
                email: { bsonType: ["string", "null"] }
            }
        }
    }
});

db.createCollection("funcionario", {
    validator: {
        $jsonSchema: {
            bsonType: "object",
            required: ["codigo", "nome", "login", "senha"],
            properties: {
                codigo: { bsonType: "long" },
                nome: { bsonType: "string" },
                login: { bsonType: "string" },
                senha: { bsonType: "string", minLength: 4 }
            }
        }
    }
});

db.createCollection("produto", {
    validator: {
        $jsonSchema: {
            bsonType: "object",
            required: ["codigo", "nome", "categoria", "preco", "estoque"],
            properties: {
                codigo: { bsonType: "long" },
                nome: { bsonType: "string" },
                categoria: { bsonType: ["int", "long"], enum: [0, 1, 2, 3], description: "0 = Bebida, 1 = Comida, 2 = Doce, 3 = Outros" },
                preco: { bsonType: "number", minimum: 0 },
                estoque: { bsonType: ["int", "long"], minimum: 0 }
            }
        }
    }
});

db.createCollection("aquisicao", {
    validator: {
        $jsonSchema: {
            bsonType: "object",
            required: ["codigo", "data", "valor", "codigo_computador"],
            properties: {
                codigo: { bsonType: "long" },
                data: { bsonType: "date" },
                valor: { bsonType: "number", minimum: 0 },
                fornecedor: { bsonType: ["string", "null"] },
                nota_fiscal: { bsonType: ["long", "null"] },
                codigo_computador: { bsonType: "long", description: "Referencia computador.codigo" }
            }
        }
    }
});

db.createCollection("sessao", {
    validator: {
        $jsonSchema: {
            bsonType: "object",
            required: ["codigo", "hora_inicio", "codigo_computador", "consumo"],
            properties: {
                codigo: { bsonType: "long" },
                hora_inicio: { bsonType: "date" },
                hora_fim: { bsonType: ["date", "null"] },
                cpf_cliente: { bsonType: ["long", "null"], description: "Referencia cliente.cpf (null = avulso)" },
                codigo_computador: { bsonType: "long", description: "Referencia computador.codigo" },
                consumo: {
                    bsonType: "array",
                    description: "Produtos consumidos na sessao (embutido)",
                    items: {
                        bsonType: "object",
                        required: ["codigo", "codigo_produto", "nome_produto", "preco", "quantidade", "data"],
                        properties: {
                            codigo: { bsonType: "long" },
                            codigo_produto: { bsonType: "long", description: "Referencia produto.codigo" },
                            nome_produto: { bsonType: "string" },
                            preco: { bsonType: "number", description: "Preco no momento do consumo" },
                            quantidade: { bsonType: ["int", "long"], minimum: 1 },
                            data: { bsonType: "date" }
                        }
                    }
                },
                pagamento: {
                    bsonType: ["object", "null"],
                    description: "Pagamento da sessao (embutido, preenchido ao encerrar)",
                    required: ["codigo", "data", "valor", "forma_de_pagamento"],
                    properties: {
                        codigo: { bsonType: "long" },
                        data: { bsonType: "date" },
                        valor: { bsonType: "number", minimum: 0 },
                        forma_de_pagamento: { bsonType: ["int", "long"], enum: [0, 1, 2, 3], description: "0 = Dinheiro, 1 = Pix, 2 = Debito, 3 = Credito" }
                    }
                }
            }
        }
    }
});

db.computador.createIndex({ codigo: 1 }, { unique: true });
db.computador.createIndex({ status: 1 });
db.cliente.createIndex({ cpf: 1 }, { unique: true });
db.cliente.createIndex({ nome: 1 });
db.funcionario.createIndex({ codigo: 1 }, { unique: true });
db.funcionario.createIndex({ login: 1 }, { unique: true });
db.produto.createIndex({ codigo: 1 }, { unique: true });
db.produto.createIndex({ nome: 1 });
db.aquisicao.createIndex({ codigo: 1 }, { unique: true });
db.aquisicao.createIndex({ data: -1 });
db.sessao.createIndex({ codigo: 1 }, { unique: true });
db.sessao.createIndex({ hora_fim: 1 });
db.sessao.createIndex({ codigo_computador: 1 });
db.sessao.createIndex({ cpf_cliente: 1 });
db.sessao.createIndex({ "consumo.codigo": 1 });
db.sessao.createIndex({ "pagamento.data": -1 });

db.funcionario.insertMany([
    { codigo: NumberLong("1"), nome: "Administrador", login: "admin", senha: "admin" },
    { codigo: NumberLong("2"), nome: "Atendente", login: "atendente", senha: "1234" }
]);

db.cliente.insertMany([
    { cpf: NumberLong("12345678901"), nome: "Ana Souza", telefone: NumberLong("47999990001"), email: "ana@email.com" },
    { cpf: NumberLong("23456789012"), nome: "Bruno Lima", telefone: NumberLong("47999990002"), email: "bruno@email.com" },
    { cpf: NumberLong("34567890123"), nome: "Carla Mendes", telefone: null, email: null }
]);

db.computador.insertMany([
    { codigo: NumberLong("1"), processador: "Ryzen 5 5600", placa_de_video: "RTX 3060", memoria_ram: NumberInt(16), status: NumberInt(0), valor_hora: NumberDecimal("6.00"), valor_corujao: NumberDecimal("30.00") },
    { codigo: NumberLong("2"), processador: "Ryzen 5 5600", placa_de_video: "RTX 3060", memoria_ram: NumberInt(16), status: NumberInt(0), valor_hora: NumberDecimal("6.00"), valor_corujao: NumberDecimal("30.00") },
    { codigo: NumberLong("3"), processador: "Core i7 12700", placa_de_video: "RTX 4070", memoria_ram: NumberInt(32), status: NumberInt(0), valor_hora: NumberDecimal("9.00"), valor_corujao: NumberDecimal("45.00") },
    { codigo: NumberLong("4"), processador: "Core i3 10100", placa_de_video: "GTX 1650", memoria_ram: NumberInt(8), status: NumberInt(2), valor_hora: NumberDecimal("4.00"), valor_corujao: NumberDecimal("20.00") }
]);

db.produto.insertMany([
    { codigo: NumberLong("1"), nome: "Refrigerante Lata", categoria: NumberInt(0), preco: NumberDecimal("6.00"), estoque: NumberInt(30) },
    { codigo: NumberLong("2"), nome: "Energetico", categoria: NumberInt(0), preco: NumberDecimal("12.00"), estoque: NumberInt(15) },
    { codigo: NumberLong("3"), nome: "Salgadinho", categoria: NumberInt(1), preco: NumberDecimal("8.50"), estoque: NumberInt(20) },
    { codigo: NumberLong("4"), nome: "Chocolate", categoria: NumberInt(2), preco: NumberDecimal("5.00"), estoque: NumberInt(3) },
    { codigo: NumberLong("5"), nome: "Fone de Ouvido", categoria: NumberInt(3), preco: NumberDecimal("35.00"), estoque: NumberInt(4) }
]);

db.aquisicao.insertMany([
    { codigo: NumberLong("1"), data: new Date("2026-02-10T10:00:00Z"), valor: NumberDecimal("4500.00"), fornecedor: "Kabum", nota_fiscal: NumberLong("10001"), codigo_computador: NumberLong("1") },
    { codigo: NumberLong("2"), data: new Date("2026-02-10T10:00:00Z"), valor: NumberDecimal("4500.00"), fornecedor: "Kabum", nota_fiscal: NumberLong("10002"), codigo_computador: NumberLong("2") },
    { codigo: NumberLong("3"), data: new Date("2026-03-05T14:30:00Z"), valor: NumberDecimal("8200.00"), fornecedor: "Pichau", nota_fiscal: NumberLong("20010"), codigo_computador: NumberLong("3") },
    { codigo: NumberLong("4"), data: new Date("2026-01-20T09:00:00Z"), valor: NumberDecimal("2300.00"), fornecedor: "Terabyte", nota_fiscal: NumberLong("30500"), codigo_computador: NumberLong("4") }
]);

var ontem = new Date();
ontem.setDate(ontem.getDate() - 1);
ontem.setHours(14, 0, 0, 0);

function horas(data, h) {
    return new Date(data.getTime() + h * 3600000);
}

db.sessao.insertMany([
    {
        codigo: NumberLong("1"),
        hora_inicio: ontem,
        hora_fim: horas(ontem, 2),
        cpf_cliente: NumberLong("12345678901"),
        codigo_computador: NumberLong("1"),
        consumo: [
            { codigo: NumberLong("1"), codigo_produto: NumberLong("1"), nome_produto: "Refrigerante Lata", preco: NumberDecimal("6.00"), quantidade: NumberInt(2), data: horas(ontem, 0.5) },
            { codigo: NumberLong("2"), codigo_produto: NumberLong("3"), nome_produto: "Salgadinho", preco: NumberDecimal("8.50"), quantidade: NumberInt(1), data: horas(ontem, 1) }
        ],
        pagamento: { codigo: NumberLong("1"), data: horas(ontem, 2), valor: NumberDecimal("32.50"), forma_de_pagamento: NumberInt(1) }
    },
    {
        codigo: NumberLong("2"),
        hora_inicio: horas(ontem, 1),
        hora_fim: horas(ontem, 4),
        cpf_cliente: NumberLong("23456789012"),
        codigo_computador: NumberLong("3"),
        consumo: [
            { codigo: NumberLong("3"), codigo_produto: NumberLong("2"), nome_produto: "Energetico", preco: NumberDecimal("12.00"), quantidade: NumberInt(1), data: horas(ontem, 2) }
        ],
        pagamento: { codigo: NumberLong("2"), data: horas(ontem, 4), valor: NumberDecimal("39.00"), forma_de_pagamento: NumberInt(3) }
    },
    {
        codigo: NumberLong("3"),
        hora_inicio: horas(ontem, 3),
        hora_fim: horas(ontem, 4),
        cpf_cliente: null,
        codigo_computador: NumberLong("2"),
        consumo: [],
        pagamento: { codigo: NumberLong("3"), data: horas(ontem, 4), valor: NumberDecimal("6.00"), forma_de_pagamento: NumberInt(0) }
    }
]);

db.contadores.insertMany([
    { _id: "computador", valor: NumberLong("4") },
    { _id: "funcionario", valor: NumberLong("2") },
    { _id: "produto", valor: NumberLong("5") },
    { _id: "aquisicao", valor: NumberLong("4") },
    { _id: "sessao", valor: NumberLong("3") },
    { _id: "consumo", valor: NumberLong("3") },
    { _id: "pagamento", valor: NumberLong("3") }
]);

print("Banco lanhouse criado com sucesso.");
