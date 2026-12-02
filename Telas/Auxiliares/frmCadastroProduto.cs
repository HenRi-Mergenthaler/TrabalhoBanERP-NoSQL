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
using TrabalhoBan.Tabelas;

namespace TrabalhoBan.Telas.Auxiliares
{
    public partial class frmCadastroProduto : Form
    {
        CadastroProduto produtos;
        long? codigoEdicao = null;

        public frmCadastroProduto(CadastroProduto produtos, long? codigo = null)
        {
            InitializeComponent();
            this.produtos = produtos;
            this.codigoEdicao = codigo;

            campoCategoria.CarregarEnum<eCategoriaProduto>();
        }

        private async void frmCadastroProduto_Load(object sender, EventArgs e)
        {
            if (codigoEdicao == null)
                return;

            Text = "Editar Produto";

            DataTable tabela = await Database.LerAsync("produto", new BsonDocument("codigo", codigoEdicao.Value));
            DataRow row = tabela.Rows[0];

            campoNome.Valor = row["nome"].ToString();

            if (row["categoria"] != DBNull.Value)
                campoCategoria.Selecionar((eCategoriaProduto)Convert.ToInt32(row["categoria"]));

            if (row["preco"] != DBNull.Value)
                campoPreco.Valor = Convert.ToDecimal(row["preco"]);

            if (row["estoque"] != DBNull.Value)
                campoEstoque.Valor = Convert.ToInt32(row["estoque"]);
        }

        private async Task SalvarProduto()
        {
            string nome = campoNome.Valor;
            int categoria = Convert.ToInt32(campoCategoria.ValorSelecionado);
            decimal preco = campoPreco.Valor;
            int estoque = (int)campoEstoque.Valor;

            BsonDocument produto = new BsonDocument
            {
                { "nome", nome },
                { "categoria", categoria },
                { "preco", preco },
                { "estoque", estoque }
            };

            if (codigoEdicao != null)
            {
                await Database.Colecao("produto").UpdateOneAsync(new BsonDocument("codigo", codigoEdicao.Value), new BsonDocument("$set", produto));
            }
            else
            {
                produto.InsertAt(0, new BsonElement("codigo", await Database.ProximoCodigo("produto")));
                await Database.Colecao("produto").InsertOneAsync(produto);
            }
        }

        private async void btnSalvar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(campoNome.Valor))
            {
                MessageBox.Show("Informe o nome do produto.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (campoPreco.Valor <= 0)
            {
                MessageBox.Show("Informe o preço do produto.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                await SalvarProduto();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao salvar o produto: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await produtos.PopularProdutos();
            this.Close();
        }
    }
}
