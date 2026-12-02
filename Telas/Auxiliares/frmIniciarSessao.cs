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
using static TrabalhoBan.Telas.Auxiliares.frmComprarComputador;

namespace TrabalhoBan.Telas.Auxiliares
{
    public partial class frmIniciarSessao : Form
    {
        Sessoes sessoes;

        public frmIniciarSessao(Sessoes sessoes)
        {
            InitializeComponent();
            this.sessoes = sessoes;
        }

        private async void frmIniciarSessao_Load(object sender, EventArgs e)
        {
            DataTable computadores = await Database.LerAsync("computador", new BsonDocument("status", (int)eStatus.Livre), new BsonDocument("codigo", 1));

            if (computadores.Rows.Count == 0)
            {
                MessageBox.Show("Nenhum computador livre no momento.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.Close();
                return;
            }

            computadores.Columns.Add("descricao", typeof(string));

            foreach (DataRow row in computadores.Rows)
                row["descricao"] = $"PC {row["codigo"]} - {row["processador"]}  ({Convert.ToDecimal(row["valor_hora"]):C2}/hora)";

            DataTable clientes = await Database.LerAsync("cliente", null, new BsonDocument("nome", 1));
            DataRow avulso = clientes.NewRow();
            avulso["cpf"] = 0L;
            avulso["nome"] = "(Avulso - sem cadastro)";
            clientes.Rows.InsertAt(avulso, 0);

            campoComputador.Carregar(computadores, "descricao", "codigo");
            campoCliente.Carregar(clientes, "nome", "cpf");
        }

        private async Task<bool> ClienteJaTemSessao(long cpf)
        {
            BsonDocument filtro = new BsonDocument
            {
                { "cpf_cliente", cpf },
                { "hora_fim", BsonNull.Value }
            };

            BsonDocument sessao = await Database.BuscarAsync("sessao", filtro);

            if (sessao != null)
            {
                MessageBox.Show($"Esse cliente ja esta usando o computador {sessao["codigo_computador"]}.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return true;
            }

            return false;
        }

        private async Task IniciarSessao()
        {
            long cpf = Convert.ToInt64(campoCliente.ValorSelecionado);
            long computador = Convert.ToInt64(campoComputador.ValorSelecionado);
            BsonValue cpfCliente = cpf == 0 ? BsonNull.Value : cpf;

            BsonDocument filtroLivre = new BsonDocument
            {
                { "codigo", computador },
                { "status", (int)eStatus.Livre }
            };

            var ocupar = await Database.Colecao("computador").UpdateOneAsync(filtroLivre, new BsonDocument("$set", new BsonDocument("status", (int)eStatus.Ocupado)));

            if (ocupar.ModifiedCount == 0)
                throw new Exception("Esse computador não esta mais livre.");

            BsonDocument sessao = new BsonDocument
            {
                { "codigo", await Database.ProximoCodigo("sessao") },
                { "hora_inicio", DateTime.Now },
                { "hora_fim", BsonNull.Value },
                { "cpf_cliente", cpfCliente },
                { "codigo_computador", computador },
                { "consumo", new BsonArray() },
                { "pagamento", BsonNull.Value }
            };

            await Database.Colecao("sessao").InsertOneAsync(sessao);
        }

        private async void btnIniciar_Click(object sender, EventArgs e)
        {
            if (campoCliente.ValorSelecionado == null || campoComputador.ValorSelecionado == null)
                return;

            long cpf = Convert.ToInt64(campoCliente.ValorSelecionado);

            if (cpf != 0 && await ClienteJaTemSessao(cpf))
                return;

            try
            {
                await IniciarSessao();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao iniciar a sessão: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await sessoes.PopularSessoes();
            this.Close();
        }
    }
}
