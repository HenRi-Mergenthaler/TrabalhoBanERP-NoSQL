using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using MongoDB.Bson;
using TrabalhoBan.Helpers;

namespace TrabalhoBan.Telas.Auxiliares
{
    public partial class frmComprarComputador : Form
    {
        Computadores computadores;
        public frmComprarComputador(Computadores computadores)
        {
            InitializeComponent();
            this.computadores = computadores;
        }

        private async Task SalvarComputador()
        {
            string processador = txtProcessador.Text;
            string placaDeVideo = txtPlacaDeVideo.Text;
            int memoria = Convert.ToInt32(comboRam.Text);
            int status = (int)eStatus.Livre;
            decimal valorHora = nmValorHora.Value;
            decimal valorCorujao = numValorCorujao.Value;

            long codigo = await Database.ProximoCodigo("computador");

            BsonDocument computador = new BsonDocument
            {
                { "codigo", codigo },
                { "processador", processador },
                { "placa_de_video", placaDeVideo },
                { "memoria_ram", memoria },
                { "status", status },
                { "valor_hora", valorHora },
                { "valor_corujao", valorCorujao }
            };

            await Database.Colecao("computador").InsertOneAsync(computador);
            await SalvarCompra(codigo);

        }

        private async Task SalvarCompra(long codigoComputador)
        {
            DateTime data = dateCompra.Value;
            decimal valor = numValor.Value;
            string fornecedor = txtFornecedor.Text;
            long nf = Convert.ToInt64(txtNota.Text);

            BsonDocument aquisicao = new BsonDocument
            {
                { "codigo", await Database.ProximoCodigo("aquisicao") },
                { "data", data },
                { "valor", valor },
                { "fornecedor", fornecedor },
                { "nota_fiscal", nf },
                { "codigo_computador", codigoComputador }
            };

            await Database.Colecao("aquisicao").InsertOneAsync(aquisicao);
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            await SalvarComputador();
            await computadores.PopularComputadores();
            this.Close();
        }

        public enum eStatus
        {
            Livre = 0,
            Ocupado = 1,
            Indisponivel = 2
        }
    }
}
