using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MongoDB.Bson;
using TrabalhoBan.Helpers;

namespace TrabalhoBan.Telas.Auxiliares
{
    public partial class frmConsumo : Form
    {
        Sessoes sessoes;
        long codigoSessao;

        public frmConsumo(Sessoes sessoes, long codigoSessao)
        {
            InitializeComponent();
            this.sessoes = sessoes;
            this.codigoSessao = codigoSessao;

            Text = $"Adicionar Consumo - Sessão #{codigoSessao}";
        }

        private async void frmConsumo_Load(object sender, EventArgs e)
        {
            BsonDocument filtro = new BsonDocument
            {
                { "estoque", new BsonDocument("$gt", 0) },
                { "preco", new BsonDocument("$ne", BsonNull.Value) }
            };

            DataTable produtos = await Database.LerAsync("produto", filtro, new BsonDocument("nome", 1));

            if (produtos.Rows.Count == 0)
            {
                MessageBox.Show("Nenhum produto com estoque.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.Close();
                return;
            }

            produtos.Columns.Add("descricao", typeof(string));

            foreach (DataRow row in produtos.Rows)
                row["descricao"] = $"{row["nome"]}  ({Convert.ToDecimal(row["preco"]):C2} - estoque: {row["estoque"]})";

            campoProduto.Carregar(produtos, "descricao", "codigo");
            AtualizarTotal();
        }

        private void AtualizarTotal()
        {
            DataRow produto = campoProduto.LinhaSelecionada;

            if (produto == null)
                return;

            decimal total = Convert.ToDecimal(produto["preco"]) * campoQuantidade.Valor;

            lblTotal.Text = $"Total: {total:C2}";
        }

        private async Task SalvarConsumo()
        {
            DataRow produto = campoProduto.LinhaSelecionada;
            long codigoProduto = Convert.ToInt64(produto["codigo"]);
            int quantidade = (int)campoQuantidade.Valor;

            BsonDocument filtroEstoque = new BsonDocument
            {
                { "codigo", codigoProduto },
                { "estoque", new BsonDocument("$gte", quantidade) }
            };

            var baixa = await Database.Colecao("produto").UpdateOneAsync(filtroEstoque, new BsonDocument("$inc", new BsonDocument("estoque", -quantidade)));

            if (baixa.ModifiedCount == 0)
                throw new Exception("O estoque desse produto mudou, abra a tela de novo.");

            BsonDocument item = new BsonDocument
            {
                { "codigo", await Database.ProximoCodigo("consumo") },
                { "codigo_produto", codigoProduto },
                { "nome_produto", produto["nome"].ToString() },
                { "preco", Convert.ToDecimal(produto["preco"]) },
                { "quantidade", quantidade },
                { "data", DateTime.Now }
            };

            await Database.Colecao("sessao").UpdateOneAsync(
                new BsonDocument("codigo", codigoSessao),
                new BsonDocument("$push", new BsonDocument("consumo", item)));
        }

        private async void btnAdicionar_Click(object sender, EventArgs e)
        {
            DataRow produto = campoProduto.LinhaSelecionada;

            if (produto == null)
                return;

            int estoque = Convert.ToInt32(produto["estoque"]);

            if (campoQuantidade.Valor > estoque)
            {
                MessageBox.Show($"So tem {estoque} unidade(s) desse produto no estoque.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                await SalvarConsumo();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao adicionar o consumo: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await sessoes.PopularSessoes();
            this.Close();
        }

        private void campoProduto_ItemSelecionado(object sender, EventArgs e)
        {
            AtualizarTotal();
        }

        private void campoQuantidade_ValorAlterado(object sender, EventArgs e)
        {
            AtualizarTotal();
        }
    }
}
