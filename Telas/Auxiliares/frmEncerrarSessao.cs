using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MongoDB.Bson;
using TrabalhoBan.Helpers;
using TrabalhoBan.Tabelas;
using static TrabalhoBan.Telas.Auxiliares.frmComprarComputador;

namespace TrabalhoBan.Telas.Auxiliares
{
    public partial class frmEncerrarSessao : Form
    {
        Sessoes sessoes;
        long codigoSessao;
        long codigoComputador;
        string cliente = "";
        DateTime inicio;
        DateTime fim;
        decimal valorHora;
        decimal valorCorujao;
        decimal valorConsumo;

        public frmEncerrarSessao(Sessoes sessoes, long codigoSessao)
        {
            InitializeComponent();
            this.sessoes = sessoes;
            this.codigoSessao = codigoSessao;

            Text = $"Encerrar Sessão #{codigoSessao}";
            campoPagamento.CarregarEnum<eFormaPagamento>();
        }

        private async void frmEncerrarSessao_Load(object sender, EventArgs e)
        {
            BsonDocument sessao = await Database.BuscarAsync("sessao", new BsonDocument("codigo", codigoSessao));
            BsonDocument computador = await Database.BuscarAsync("computador", new BsonDocument("codigo", sessao["codigo_computador"]));
            BsonDocument dadosCliente = sessao["cpf_cliente"].IsBsonNull ? null : await Database.BuscarAsync("cliente", new BsonDocument("cpf", sessao["cpf_cliente"]));

            inicio = Convert.ToDateTime(Database.ParaValor(sessao["hora_inicio"]));
            fim = DateTime.Now;
            codigoComputador = sessao["codigo_computador"].ToInt64();
            cliente = dadosCliente == null ? "Avulso" : dadosCliente["nome"].AsString;
            valorHora = computador == null ? 0 : Convert.ToDecimal(Database.ParaValor(computador["valor_hora"]));
            valorCorujao = computador == null ? 0 : Convert.ToDecimal(Database.ParaValor(computador["valor_corujao"]));
            valorConsumo = 0;

            foreach (BsonValue item in sessao.GetValue("consumo", new BsonArray()).AsBsonArray)
                valorConsumo += Convert.ToDecimal(Database.ParaValor(item["preco"])) * item["quantidade"].ToInt32();

            chkCorujao.Text = $"Cobrar como Corujão (valor fixo de {valorCorujao:C2})";
            chkCorujao.Checked = Cobranca.EhCorujao(inicio);

            AtualizarResumo();
            btnConfirmar.Enabled = true;
        }

        private decimal ValorTempo()
        {
            if (chkCorujao.Checked)
                return valorCorujao;

            return Cobranca.ValorTempo(inicio, fim, valorHora);
        }

        private decimal ValorTotal()
        {
            return ValorTempo() + valorConsumo;
        }

        private void AtualizarResumo()
        {
            lblResumo.Text = $"Cliente: {cliente}\n" +
                             $"Computador: {codigoComputador}\n" +
                             $"Inicio: {inicio:dd/MM/yyyy HH:mm}\n" +
                             $"Fim: {fim:dd/MM/yyyy HH:mm}\n" +
                             $"Tempo de uso: {Cobranca.FormatarTempo(fim - inicio)}\n\n" +
                             $"Valor do tempo: {ValorTempo():C2}  ({valorHora:C2}/hora, minimo 30 min)\n" +
                             $"Consumo: {valorConsumo:C2}";

            lblTotal.Text = $"Total: {ValorTotal():C2}";
        }

        private async Task SalvarPagamento()
        {
            int forma = Convert.ToInt32(campoPagamento.ValorSelecionado);

            BsonDocument pagamento = new BsonDocument
            {
                { "codigo", await Database.ProximoCodigo("pagamento") },
                { "data", fim },
                { "valor", ValorTotal() },
                { "forma_de_pagamento", forma }
            };

            BsonDocument alteracao = new BsonDocument("$set", new BsonDocument
            {
                { "hora_fim", fim },
                { "pagamento", pagamento }
            });

            await Database.Colecao("sessao").UpdateOneAsync(new BsonDocument("codigo", codigoSessao), alteracao);

            await Database.Colecao("computador").UpdateOneAsync(
                new BsonDocument("codigo", codigoComputador),
                new BsonDocument("$set", new BsonDocument("status", (int)eStatus.Livre)));
        }

        private async void btnConfirmar_Click(object sender, EventArgs e)
        {
            try
            {
                await SalvarPagamento();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao encerrar a sessão: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show($"Sessão encerrada! Recebido {ValorTotal():C2} em {campoPagamento.ValorSelecionado}.", "Pagamento", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await sessoes.PopularSessoes();
            this.Close();
        }

        private void chkCorujao_CheckedChanged(object sender, EventArgs e)
        {
            AtualizarResumo();
        }
    }
}
