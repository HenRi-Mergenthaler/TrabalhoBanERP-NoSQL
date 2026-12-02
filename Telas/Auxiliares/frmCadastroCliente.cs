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
    public partial class frmCadastroCliente : Form
    {
        CadastroClientes clientes;
        long? cpfEdicao = null;

        public frmCadastroCliente(CadastroClientes clientes)
        {
            InitializeComponent();
            this.clientes = clientes;
        }

        public frmCadastroCliente(CadastroClientes clientes, DataGridViewRow row) : this(clientes)
        {
            cpfEdicao = Convert.ToInt64(row.Cells["CPF"].Value);

            txtCpf.Text = cpfEdicao.ToString();
            txtCpf.ReadOnly = true;
            txtNome.Text = row.Cells["Nome"].Value?.ToString();
            txtTelefone.Text = row.Cells["Telefone"].Value?.ToString();
            txtEmail.Text = row.Cells["Email"].Value?.ToString();

            Text = "Editar Cliente";
        }

        private bool ValidarCampos()
        {
            string cpf = txtCpf.Text.Trim();

            if (cpf.Length != 11 || !cpf.All(char.IsDigit))
            {
                MessageBox.Show("O CPF precisa ter 11 numeros (sem ponto e traço).", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtNome.Text))
            {
                MessageBox.Show("Informe o nome do cliente.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!string.IsNullOrWhiteSpace(txtTelefone.Text) && !txtTelefone.Text.Trim().All(char.IsDigit))
            {
                MessageBox.Show("O telefone deve ter so numeros.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private async Task SalvarCliente()
        {
            long cpf;
            long.TryParse(txtCpf.Text, out cpf);
            string nome = txtNome.Text.Trim();
            long telefone;
            BsonValue valorTelefone = long.TryParse(txtTelefone.Text, out telefone) ? telefone : BsonNull.Value;
            string email = txtEmail.Text.Trim();

            BsonDocument cliente = new BsonDocument
            {
                { "cpf", cpf },
                { "nome", nome },
                { "telefone", valorTelefone },
                { "email", email }
            };

            if (cpfEdicao != null)
            {
                cliente.Remove("cpf");
                await Database.Colecao("cliente").UpdateOneAsync(new BsonDocument("cpf", cpfEdicao), new BsonDocument("$set", cliente));
            }
            else
            {
                if (await Database.ExisteAsync("cliente", new BsonDocument("cpf", cpf)))
                    throw new Exception("Ja existe um cliente com esse CPF.");

                await Database.Colecao("cliente").InsertOneAsync(cliente);
            }

            await clientes.PopularGridClientes();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            if (!ValidarCampos())
                return;

            try
            {
                await SalvarCliente();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao salvar o cliente: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            this.Close();
        }
    }
}
