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
using TrabalhoBan.Telas.Auxiliares;
using static TrabalhoBan.Telas.Auxiliares.frmComprarComputador;

namespace TrabalhoBan.Telas
{
    public partial class Computadores : UserControl
    {
        public Computadores()
        {
            InitializeComponent();
        }

        public async Task PopularComputadores()
        {
            BsonDocument filtro = new BsonDocument();

            string pesquisa = textBox1.Text.Trim();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                BsonArray ou = new BsonArray
                {
                    new BsonDocument("processador", Database.Contem(pesquisa)),
                    new BsonDocument("placa_de_video", Database.Contem(pesquisa))
                };

                if (long.TryParse(pesquisa, out long codigo))
                    ou.Add(new BsonDocument("codigo", codigo));

                filtro.Add("$or", ou);
            }

            ViewComputadores.DataSource = await Database.LerAsync("computador", filtro, new BsonDocument("codigo", 1));
            await PopularResumo();
        }

        public async Task PopularResumo()
        {
            string pipeline = @"[
                { $group: {
                    _id: null,
                    livres: { $sum: { $cond: [ { $eq: [ '$status', 0 ] }, 1, 0 ] } },
                    ocupados: { $sum: { $cond: [ { $eq: [ '$status', 1 ] }, 1, 0 ] } },
                    indisponiveis: { $sum: { $cond: [ { $eq: [ '$status', 2 ] }, 1, 0 ] } }
                } }
            ]";

            DataTable tabela = await Database.AgregarAsync("computador", pipeline);

            if (tabela.Rows.Count == 0)
            {
                lblResumo.Text = "Livres: 0   |   Ocupados: 0   |   Indisponiveis: 0";
                return;
            }

            DataRow row = tabela.Rows[0];

            lblResumo.Text = $"Livres: {row["livres"]}   |   Ocupados: {row["ocupados"]}   |   Indisponiveis: {row["indisponiveis"]}";
        }

        public async Task AlterarStatus(long codigo, eStatus status)
        {
            await Database.Colecao("computador").UpdateOneAsync(
                new BsonDocument("codigo", codigo),
                new BsonDocument("$set", new BsonDocument("status", (int)status)));

            await PopularComputadores();
        }
        public async Task RemoverComputador(long codigo)
        {
            if (await Database.ExisteAsync("sessao", new BsonDocument("codigo_computador", codigo)))
            {
                MessageBox.Show("Esse computador ja tem sessões registradas, não da pra remover. Coloque ele em manutenção.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await Database.Colecao("computador").DeleteOneAsync(new BsonDocument("codigo", codigo));
            await PopularComputadores();
        }

        private void btnAdicionar_Click(object sender, EventArgs e)
        {
            frmComprarComputador frm = new frmComprarComputador(this);

            frm.Show();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            await PopularComputadores();
        }

        private async void btnRemover_Click(object sender, EventArgs e)
        {
            var row = ViewComputadores.CurrentRow;

            if (row == null)
                return;

            long codigo = Convert.ToInt64(row.Cells["codigo"].Value);

            if (MessageBox.Show($"Deletar o computador #{codigo}", "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                await RemoverComputador(codigo);
        }

        private async void Computadores_Load(object sender, EventArgs e)
        {
            await PopularComputadores();
        }

        private async void btnManutencao_Click(object sender, EventArgs e)
        {
            var row = ViewComputadores.CurrentRow;

            if (row == null)
                return;

            long codigo = Convert.ToInt64(row.Cells["codigo"].Value);
            eStatus status = (eStatus)Convert.ToInt32(row.Cells["status"].Value);

            if (status == eStatus.Ocupado)
            {
                MessageBox.Show("Esse computador esta em uso. Encerre a sessão antes.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (status == eStatus.Livre)
            {
                if (MessageBox.Show($"Colocar o computador #{codigo} em manutenção?", "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    await AlterarStatus(codigo, eStatus.Indisponivel);
            }
            else
            {
                if (MessageBox.Show($"Liberar o computador #{codigo}?", "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    await AlterarStatus(codigo, eStatus.Livre);
            }
        }

        private void ViewComputadores_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (ViewComputadores.Columns[e.ColumnIndex].Name == "status")
                FormatarStatus(e);
        }

        public static void FormatarStatus(DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value)
                return;

            eStatus status = (eStatus)Convert.ToInt32(e.Value);

            e.Value = status.ToString();
            e.FormattingApplied = true;

            if (status == eStatus.Livre)
                e.CellStyle.BackColor = Color.SeaGreen;
            else if (status == eStatus.Ocupado)
                e.CellStyle.BackColor = Color.DarkOrange;
            else
                e.CellStyle.BackColor = Color.DimGray;
        }

        private void textBox1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                button1.PerformClick();
        }

        private async void ViewComputadores_Salvou(object sender, EventArgs e)
        {
            await PopularComputadores();
        }
    }
}
