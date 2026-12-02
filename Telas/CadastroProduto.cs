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
using TrabalhoBan.Telas.Auxiliares;

namespace TrabalhoBan.Telas
{
    public partial class CadastroProduto : UserControl
    {
        public CadastroProduto()
        {
            InitializeComponent();

            cabecalho1.AdicionarBotao("Adicionar Produto", btnAdicionar_Click);
            cabecalho1.AdicionarBotao("Editar", btnEditar_Click);
            cabecalho1.AdicionarBotao("Repor Estoque", btnReporEstoque_Click);
            cabecalho1.AdicionarBotao("Remover", btnRemover_Click);
        }

        public async Task PopularProdutos()
        {
            string filtro = "{}";

            if (!string.IsNullOrWhiteSpace(cabecalho1.TextoPesquisa))
                filtro = $"{{ nome: {Database.Json(Database.Contem(cabecalho1.TextoPesquisa))} }}";

            string pipeline = $@"[
                {{ $match: {filtro} }},
                {{ $sort: {{ nome: 1 }} }},
                {{ $project: {{
                    _id: 0,
                    Codigo: '$codigo',
                    Nome: '$nome',
                    Categoria: '$categoria',
                    Preco: '$preco',
                    Estoque: '$estoque'
                }} }}
            ]";

            await ViewProdutos.Carregar("produto", pipeline, "Codigo", "Nome", "Categoria", "Preco", "Estoque");
            ViewProdutos.FormatarMoeda("Preco");
        }

        public async Task RemoverProduto(long codigo)
        {
            if (await Database.ExisteAsync("sessao", new BsonDocument("consumo.codigo_produto", codigo)))
                MessageBox.Show("Esse produto ja foi consumido em alguma sessão, não da pra remover.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                await Database.Colecao("produto").DeleteOneAsync(new BsonDocument("codigo", codigo));

            await PopularProdutos();
        }

        public async Task ReporEstoque(long codigo, int quantidade)
        {
            await Database.Colecao("produto").UpdateOneAsync(
                new BsonDocument("codigo", codigo),
                new BsonDocument("$inc", new BsonDocument("estoque", quantidade)));

            await PopularProdutos();
        }

        private void EditarProduto()
        {
            object codigo = ViewProdutos.ValorSelecionado("Codigo");

            if (codigo == null)
                return;

            frmCadastroProduto frm = new frmCadastroProduto(this, Convert.ToInt64(codigo));

            frm.ShowDialog();
        }

        private async void CadastroProduto_Load(object sender, EventArgs e)
        {
            await PopularProdutos();
        }

        private async void cabecalho1_Pesquisar(object sender, EventArgs e)
        {
            await PopularProdutos();
        }

        private void btnAdicionar_Click(object sender, EventArgs e)
        {
            frmCadastroProduto frm = new frmCadastroProduto(this);

            frm.ShowDialog();
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            EditarProduto();
        }

        private async void btnReporEstoque_Click(object sender, EventArgs e)
        {
            object codigo = ViewProdutos.ValorSelecionado("Codigo");

            if (codigo == null)
                return;

            string nome = ViewProdutos.ValorSelecionado("Nome").ToString();
            int? quantidade = frmQuantidade.Perguntar("Repor Estoque", $"Quantas unidades de {nome} chegaram?");

            if (quantidade != null)
                await ReporEstoque(Convert.ToInt64(codigo), quantidade.Value);
        }

        private async void btnRemover_Click(object sender, EventArgs e)
        {
            object codigo = ViewProdutos.ValorSelecionado("Codigo");

            if (codigo == null)
                return;

            string nome = ViewProdutos.ValorSelecionado("Nome").ToString();

            if (MessageBox.Show($"Deletar o produto {nome}", "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                await RemoverProduto(Convert.ToInt64(codigo));
        }

        private void ViewProdutos_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                EditarProduto();
        }

        private void ViewProdutos_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            string coluna = ViewProdutos.Columns[e.ColumnIndex].Name;

            if (e.Value == null || e.Value == DBNull.Value)
                return;

            if (coluna == "Categoria")
            {
                e.Value = ((eCategoriaProduto)Convert.ToInt32(e.Value)).ToString();
                e.FormattingApplied = true;
            }

            if (coluna == "Estoque" && Convert.ToInt32(e.Value) < 5)
                e.CellStyle.BackColor = Color.DarkRed;
        }
    }
}
