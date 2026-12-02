using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TrabalhoBan.Helpers;

namespace TrabalhoBan.Telas
{
    public partial class ctrlRelatorios : UserControl
    {
        public ctrlRelatorios()
        {
            InitializeComponent();

            cabecalho1.AdicionarBotao("Gerar Relatório", btnGerar_Click);

            campoRelatorio.CarregarItens("Pagamentos recebidos",
                                         "Faturamento por forma de pagamento",
                                         "Produtos mais vendidos",
                                         "Uso dos computadores",
                                         "Clientes que mais gastaram");

            campoDe.Valor = DateTime.Today.AddDays(-30);
            campoAte.Valor = DateTime.Today;
        }

        private string FormaPagamento(string campo)
        {
            return $@"{{ $switch: {{
                branches: [
                    {{ case: {{ $eq: [ '{campo}', 0 ] }}, then: 'Dinheiro' }},
                    {{ case: {{ $eq: [ '{campo}', 1 ] }}, then: 'Pix' }},
                    {{ case: {{ $eq: [ '{campo}', 2 ] }}, then: 'Cartão de Débito' }},
                    {{ case: {{ $eq: [ '{campo}', 3 ] }}, then: 'Cartão de Crédito' }}
                ],
                default: ''
            }} }}";
        }

        public async Task GerarRelatorio()
        {
            if (campoDe.Valor.Date > campoAte.Valor.Date)
            {
                MessageBox.Show("A data inicial é maior que a final.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string de = Database.Json(campoDe.Valor.Date);
            string ate = Database.Json(campoAte.Valor.Date.AddDays(1));

            string colecao = "sessao";
            string pipeline = "";
            string[] colunas = { };
            string colunaTotal = "";

            switch (campoRelatorio.IndiceSelecionado)
            {
                case 0:
                    pipeline = $@"[
                        {{ $match: {{ 'pagamento.data': {{ $gte: {de}, $lt: {ate} }} }} }},
                        {{ $lookup: {{ from: 'cliente', localField: 'cpf_cliente', foreignField: 'cpf', as: 'cliente' }} }},
                        {{ $project: {{
                            _id: 0,
                            Codigo: '$pagamento.codigo',
                            Data: '$pagamento.data',
                            Cliente: {{ $ifNull: [ {{ $first: '$cliente.nome' }}, 'Avulso' ] }},
                            Computador: '$codigo_computador',
                            'Forma de Pagamento': {FormaPagamento("$pagamento.forma_de_pagamento")},
                            Valor: '$pagamento.valor'
                        }} }},
                        {{ $sort: {{ Data: -1 }} }}
                    ]";
                    colunas = new[] { "Codigo", "Data", "Cliente", "Computador", "Forma de Pagamento", "Valor" };
                    colunaTotal = "Valor";
                    break;

                case 1:
                    pipeline = $@"[
                        {{ $match: {{ 'pagamento.data': {{ $gte: {de}, $lt: {ate} }} }} }},
                        {{ $group: {{
                            _id: '$pagamento.forma_de_pagamento',
                            quantidade: {{ $sum: 1 }},
                            media: {{ $avg: '$pagamento.valor' }},
                            total: {{ $sum: '$pagamento.valor' }}
                        }} }},
                        {{ $project: {{
                            _id: 0,
                            'Forma de Pagamento': {FormaPagamento("$_id")},
                            Quantidade: '$quantidade',
                            'Ticket Medio': {{ $round: [ '$media', 2 ] }},
                            Total: '$total'
                        }} }},
                        {{ $sort: {{ Total: -1 }} }}
                    ]";
                    colunas = new[] { "Forma de Pagamento", "Quantidade", "Ticket Medio", "Total" };
                    colunaTotal = "Total";
                    break;

                case 2:
                    pipeline = $@"[
                        {{ $unwind: '$consumo' }},
                        {{ $match: {{ 'consumo.data': {{ $gte: {de}, $lt: {ate} }} }} }},
                        {{ $group: {{
                            _id: '$consumo.codigo_produto',
                            produto: {{ $first: '$consumo.nome_produto' }},
                            quantidade: {{ $sum: '$consumo.quantidade' }},
                            total: {{ $sum: {{ $multiply: [ '$consumo.quantidade', '$consumo.preco' ] }} }}
                        }} }},
                        {{ $project: {{ _id: 0, Produto: '$produto', Quantidade: '$quantidade', Total: '$total' }} }},
                        {{ $sort: {{ Quantidade: -1 }} }}
                    ]";
                    colunas = new[] { "Produto", "Quantidade", "Total" };
                    colunaTotal = "Total";
                    break;

                case 3:
                    colecao = "computador";
                    pipeline = $@"[
                        {{ $lookup: {{
                            from: 'sessao',
                            localField: 'codigo',
                            foreignField: 'codigo_computador',
                            pipeline: [ {{ $match: {{ hora_fim: {{ $ne: null }}, hora_inicio: {{ $gte: {de}, $lt: {ate} }} }} }} ],
                            as: 'sessoes'
                        }} }},
                        {{ $project: {{
                            _id: 0,
                            Computador: '$codigo',
                            Processador: '$processador',
                            Sessoes: {{ $size: '$sessoes' }},
                            'Horas de Uso': {{ $round: [ {{ $divide: [
                                {{ $sum: {{ $map: {{ input: '$sessoes', as: 's', in: {{ $subtract: [ '$$s.hora_fim', '$$s.hora_inicio' ] }} }} }} }},
                                3600000
                            ] }}, 2 ] }},
                            Faturamento: {{ $sum: '$sessoes.pagamento.valor' }}
                        }} }},
                        {{ $sort: {{ 'Horas de Uso': -1, Computador: 1 }} }}
                    ]";
                    colunas = new[] { "Computador", "Processador", "Sessoes", "Horas de Uso", "Faturamento" };
                    colunaTotal = "Faturamento";
                    break;

                case 4:
                    pipeline = $@"[
                        {{ $match: {{ cpf_cliente: {{ $ne: null }}, 'pagamento.data': {{ $gte: {de}, $lt: {ate} }} }} }},
                        {{ $group: {{ _id: '$cpf_cliente', sessoes: {{ $sum: 1 }}, total: {{ $sum: '$pagamento.valor' }} }} }},
                        {{ $lookup: {{ from: 'cliente', localField: '_id', foreignField: 'cpf', as: 'cliente' }} }},
                        {{ $project: {{
                            _id: 0,
                            Cliente: {{ $first: '$cliente.nome' }},
                            CPF: '$_id',
                            Sessoes: '$sessoes',
                            'Total Gasto': '$total'
                        }} }},
                        {{ $sort: {{ 'Total Gasto': -1 }} }},
                        {{ $limit: 20 }}
                    ]";
                    colunas = new[] { "Cliente", "CPF", "Sessoes", "Total Gasto" };
                    colunaTotal = "Total Gasto";
                    break;
            }

            await ViewRelatorio.Carregar(colecao, pipeline, colunas);
            ViewRelatorio.FormatarMoeda("Valor", "Total", "Ticket Medio", "Faturamento", "Total Gasto");

            lblTotal.Text = $"{ViewRelatorio.Rows.Count} registro(s)   |   Total: {ViewRelatorio.Somar(colunaTotal):C2}";
        }

        private async void ctrlRelatorios_Load(object sender, EventArgs e)
        {
            await GerarRelatorio();
        }

        private async void btnGerar_Click(object sender, EventArgs e)
        {
            await GerarRelatorio();
        }

        private async void campoRelatorio_ItemSelecionado(object sender, EventArgs e)
        {
            if (Created)
                await GerarRelatorio();
        }
    }
}
