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
    public partial class CadastroClientes : UserControl
    {
        public CadastroClientes()
        {
            InitializeComponent();
        }

        private async void btnPesquisar_Click(object sender, EventArgs e)
        {
            await PopularGridClientes();
        }

        public async Task PopularGridClientes()
        {
            BsonDocument filtro = new BsonDocument();

            string pesquisa = textBox1.Text.Trim();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                filtro.Add("$or", new BsonArray
                {
                    new BsonDocument("nome", Database.Contem(pesquisa)),
                    new BsonDocument("$expr", new BsonDocument("$regexMatch", new BsonDocument
                    {
                        { "input", new BsonDocument("$toString", "$cpf") },
                        { "regex", Database.Contem(pesquisa) }
                    }))
                });
            }

            ViewClientes.DataSource = await Database.LerAsync("cliente", filtro, new BsonDocument("nome", 1));
        }

        public async Task RemoverCliente(long cpf)
        {
            if (await Database.ExisteAsync("sessao", new BsonDocument("cpf_cliente", cpf)))
            {
                MessageBox.Show("Esse cliente ja tem sessões registradas, não da pra remover.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await Database.Colecao("cliente").DeleteOneAsync(new BsonDocument("cpf", cpf));
            await PopularGridClientes();
        }

        private void btnAdicionarCliente_Click(object sender, EventArgs e)
        {
            frmCadastroCliente frm = new frmCadastroCliente(this);

            frm.ShowDialog();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            var row = ViewClientes.CurrentRow;

            if (row == null)
                return;

            long cpfToDelete = Convert.ToInt64(row.Cells["cpf"].Value);
            string nomeCliente = row.Cells["nome"].Value.ToString();

            if(MessageBox.Show($"Deletar o cliente {nomeCliente}", "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                await RemoverCliente(cpfToDelete);
        }

        private async void CadastroClientes_Load(object sender, EventArgs e)
        {
            await PopularGridClientes();
        }

        private void EditarCliente()
        {
            var row = ViewClientes.CurrentRow;

            if (row == null)
                return;

            frmCadastroCliente frm = new frmCadastroCliente(this, row);

            frm.ShowDialog();
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            EditarCliente();
        }

        private void ViewClientes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                EditarCliente();
        }

        private void textBox1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                btnPesquisar.PerformClick();
        }
    }
}
