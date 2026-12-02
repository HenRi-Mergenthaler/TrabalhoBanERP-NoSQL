using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace TrabalhoBan.Helpers
{
    internal class Database
    {
        private static IMongoDatabase _banco;

        public static readonly Dictionary<string, Dictionary<string, Type>> Esquema = new Dictionary<string, Dictionary<string, Type>>
        {
            {
                "computador", new Dictionary<string, Type>
                {
                    { "codigo", typeof(long) },
                    { "processador", typeof(string) },
                    { "placa_de_video", typeof(string) },
                    { "memoria_ram", typeof(int) },
                    { "status", typeof(int) },
                    { "valor_hora", typeof(decimal) },
                    { "valor_corujao", typeof(decimal) }
                }
            },
            {
                "cliente", new Dictionary<string, Type>
                {
                    { "cpf", typeof(long) },
                    { "nome", typeof(string) },
                    { "telefone", typeof(long) },
                    { "email", typeof(string) }
                }
            },
            {
                "funcionario", new Dictionary<string, Type>
                {
                    { "codigo", typeof(long) },
                    { "nome", typeof(string) },
                    { "login", typeof(string) },
                    { "senha", typeof(string) }
                }
            },
            {
                "produto", new Dictionary<string, Type>
                {
                    { "codigo", typeof(long) },
                    { "nome", typeof(string) },
                    { "categoria", typeof(int) },
                    { "preco", typeof(decimal) },
                    { "estoque", typeof(int) }
                }
            },
            {
                "aquisicao", new Dictionary<string, Type>
                {
                    { "codigo", typeof(long) },
                    { "data", typeof(DateTime) },
                    { "valor", typeof(decimal) },
                    { "fornecedor", typeof(string) },
                    { "nota_fiscal", typeof(long) },
                    { "codigo_computador", typeof(long) }
                }
            }
        };

        public static IMongoDatabase Banco
        {
            get
            {
                if (_banco == null)
                {
                    MongoUrl url = new MongoUrl(LerConexao());
                    MongoClient cliente = new MongoClient(url);

                    _banco = cliente.GetDatabase(string.IsNullOrWhiteSpace(url.DatabaseName) ? "lanhouse" : url.DatabaseName);
                }

                return _banco;
            }
        }

        private static string LerConexao()
        {
            string variavel = Environment.GetEnvironmentVariable("LANHOUSE_MONGODB");

            if (!string.IsNullOrWhiteSpace(variavel))
                return variavel.Trim();

            string path = Path.Combine(AppContext.BaseDirectory, "conexao.txt");

            if (!File.Exists(path))
                throw new Exception("Arquivo conexao.txt não encontrado. Copie o conexao.exemplo.txt para conexao.txt e coloque a connection string do MongoDB Atlas.");

            string conexao = File.ReadAllLines(path).FirstOrDefault(l => !string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("#"));

            if (string.IsNullOrWhiteSpace(conexao))
                throw new Exception("O arquivo conexao.txt esta vazio.");

            return conexao.Trim();
        }

        public static IMongoCollection<BsonDocument> Colecao(string nome)
        {
            return Banco.GetCollection<BsonDocument>(nome);
        }

        public static async Task<DataTable> LerAsync(string colecao, BsonDocument filtro = null, BsonDocument ordem = null)
        {
            var busca = Colecao(colecao).Find(filtro ?? new BsonDocument())
                                        .Project(new BsonDocument("_id", 0));

            if (ordem != null)
                busca = busca.Sort(ordem);

            List<BsonDocument> documentos = await busca.ToListAsync();

            return ParaTabela(documentos, Esquema.ContainsKey(colecao) ? Esquema[colecao] : null);
        }

        public static async Task<DataTable> AgregarAsync(string colecao, string pipeline, params string[] colunas)
        {
            BsonDocument[] etapas = BsonSerializer.Deserialize<BsonArray>(pipeline)
                                                  .Select(e => e.AsBsonDocument)
                                                  .ToArray();

            List<BsonDocument> documentos = await Colecao(colecao).Aggregate<BsonDocument>(etapas).ToListAsync();

            Dictionary<string, Type> campos = new Dictionary<string, Type>();

            foreach (string coluna in colunas)
                campos[coluna] = null;

            return ParaTabela(documentos, campos);
        }

        public static async Task<BsonDocument> BuscarAsync(string colecao, BsonDocument filtro)
        {
            return await Colecao(colecao).Find(filtro).FirstOrDefaultAsync();
        }

        public static async Task<bool> ExisteAsync(string colecao, BsonDocument filtro)
        {
            return await Colecao(colecao).CountDocumentsAsync(filtro, new CountOptions { Limit = 1 }) > 0;
        }

        public static async Task<long> ProximoCodigo(string colecao)
        {
            BsonDocument contador = await Colecao("contadores").FindOneAndUpdateAsync(
                new BsonDocument("_id", colecao),
                new BsonDocument("$inc", new BsonDocument("valor", 1L)),
                new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After });

            return contador["valor"].ToInt64();
        }

        public static BsonRegularExpression Contem(string texto)
        {
            return new BsonRegularExpression(Regex.Escape(texto), "i");
        }

        public static string Json(object valor)
        {
            return BsonValue.Create(valor).ToJson();
        }

        public static DataTable ParaTabela(List<BsonDocument> documentos, Dictionary<string, Type> campos = null)
        {
            DataTable tabela = new DataTable();
            List<string> nomes = new List<string>();

            if (campos != null)
                nomes.AddRange(campos.Keys);

            foreach (BsonDocument documento in documentos)
            {
                foreach (BsonElement elemento in documento)
                {
                    if (elemento.Name != "_id" && !nomes.Contains(elemento.Name) && !elemento.Value.IsBsonDocument && !elemento.Value.IsBsonArray)
                        nomes.Add(elemento.Name);
                }
            }

            foreach (string nome in nomes)
            {
                Type tipo = campos != null && campos.ContainsKey(nome) ? campos[nome] : null;

                if (tipo == null)
                {
                    BsonDocument comValor = documentos.FirstOrDefault(d => d.Contains(nome) && !d[nome].IsBsonNull);
                    tipo = comValor == null ? typeof(string) : ParaValor(comValor[nome]).GetType();
                }

                tabela.Columns.Add(nome, tipo);
            }

            foreach (BsonDocument documento in documentos)
            {
                DataRow row = tabela.NewRow();

                foreach (DataColumn coluna in tabela.Columns)
                {
                    if (!documento.Contains(coluna.ColumnName))
                        continue;

                    object valor = ParaValor(documento[coluna.ColumnName]);

                    if (valor != DBNull.Value && valor.GetType() != coluna.DataType)
                        valor = Convert.ChangeType(valor, coluna.DataType);

                    row[coluna] = valor;
                }

                tabela.Rows.Add(row);
            }

            return tabela;
        }

        public static object ParaValor(BsonValue valor)
        {
            switch (valor.BsonType)
            {
                case BsonType.Null:
                    return DBNull.Value;
                case BsonType.Int32:
                    return valor.AsInt32;
                case BsonType.Int64:
                    return valor.AsInt64;
                case BsonType.Double:
                    return valor.AsDouble;
                case BsonType.Decimal128:
                    return (decimal)valor.AsDecimal128;
                case BsonType.DateTime:
                    return valor.ToUniversalTime().ToLocalTime();
                case BsonType.Boolean:
                    return valor.AsBoolean;
                default:
                    return valor.ToString();
            }
        }
    }
}
