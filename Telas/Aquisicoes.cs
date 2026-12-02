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

namespace TrabalhoBan.Telas
{
    public partial class Aquisicoes : UserControl
    {
        public Aquisicoes()
        {
            InitializeComponent();
        }
        public async Task PopularAquisicoes()
        {
            BsonDocument filtro = new BsonDocument();

            string pesquisa = textBox1.Text.Trim();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                filtro.Add("$or", new BsonArray
                {
                    new BsonDocument("fornecedor", Database.Contem(pesquisa)),
                    new BsonDocument("$expr", new BsonDocument("$regexMatch", new BsonDocument
                    {
                        { "input", new BsonDocument("$toString", "$nota_fiscal") },
                        { "regex", Database.Contem(pesquisa) }
                    }))
                });
            }

            ViewAquisicoes.SetDataSource(await Database.LerAsync("aquisicao", filtro, new BsonDocument("data", -1)));

            lblTotal.Text = $"Total investido: {SomarValores():C2}   |   {ViewAquisicoes.Rows.Count} aquisições";
        }

        private decimal SomarValores()
        {
            decimal total = 0;

            foreach (DataGridViewRow row in ViewAquisicoes.Rows)
            {
                if (row.Cells["valor"].Value != null && row.Cells["valor"].Value != DBNull.Value)
                    total += Convert.ToDecimal(row.Cells["valor"].Value);
            }

            return total;
        }

        private async void Aquisicoes_Load(object sender, EventArgs e)
        {
            await PopularAquisicoes();
        }

        private void textBox1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                btnPesquisar.PerformClick();
        }
        public async Task RemoverAquisição(long codigo)
        {
            await Database.Colecao("aquisicao").DeleteOneAsync(new BsonDocument("codigo", codigo));
            await PopularAquisicoes();
        }

        private async void btnPesquisar_Click(object sender, EventArgs e)
        {
            await PopularAquisicoes();
        }

        private async void btnRemover_Click(object sender, EventArgs e)
        {
            var row = ViewAquisicoes.CurrentRow;

            if (row == null)
                return;

            long codigo = Convert.ToInt64(row.Cells["codigo"].Value);

            if (MessageBox.Show($"Deletar a aquisição #{codigo}", "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                await RemoverAquisição(codigo);
        }

        private async void ViewAquisicoes_Salvou(object sender, EventArgs e)
        {
            await PopularAquisicoes();
        }
    }
}
