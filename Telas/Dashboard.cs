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
    public partial class Dashboard : UserControl
    {
        public Dashboard()
        {
            InitializeComponent();

            cabecalho1.AdicionarBotao("Atualizar", btnAtualizar_Click);
        }

        public async Task PopularCards()
        {
            long livres = await Database.Colecao("computador").CountDocumentsAsync(new BsonDocument("status", 0));
            long computadores = await Database.Colecao("computador").CountDocumentsAsync(new BsonDocument());
            long sessoes = await Database.Colecao("sessao").CountDocumentsAsync(new BsonDocument("hora_fim", BsonNull.Value));
            long estoqueBaixo = await Database.Colecao("produto").CountDocumentsAsync(new BsonDocument("estoque", new BsonDocument("$lt", 5)));

            string pipeline = $@"[
                {{ $match: {{ 'pagamento.data': {{ $gte: {Database.Json(DateTime.Today)} }} }} }},
                {{ $group: {{ _id: null, faturamento: {{ $sum: '$pagamento.valor' }} }} }}
            ]";

            DataTable tabela = await Database.AgregarAsync("sessao", pipeline);
            decimal faturamento = tabela.Rows.Count == 0 ? 0 : Convert.ToDecimal(tabela.Rows[0]["faturamento"]);

            cardLivres.Valor = $"{livres} / {computadores}";
            cardSessoes.Valor = sessoes.ToString();
            cardFaturamento.Valor = faturamento.ToString("C2");
            cardEstoque.Valor = estoqueBaixo.ToString();
        }

        public async Task PopularComputadores()
        {
            string pipeline = @"[
                { $lookup: {
                    from: 'sessao',
                    let: { computador: '$codigo' },
                    pipeline: [ { $match: { $expr: { $and: [
                        { $eq: [ '$codigo_computador', '$$computador' ] },
                        { $eq: [ { $ifNull: [ '$hora_fim', null ] }, null ] }
                    ] } } } ],
                    as: 'sessao'
                } },
                { $unwind: { path: '$sessao', preserveNullAndEmptyArrays: true } },
                { $lookup: { from: 'cliente', localField: 'sessao.cpf_cliente', foreignField: 'cpf', as: 'cliente' } },
                { $project: {
                    _id: 0,
                    Computador: '$codigo',
                    Processador: '$processador',
                    Status: '$status',
                    Cliente: { $cond: [
                        { $ifNull: [ '$sessao', false ] },
                        { $ifNull: [ { $first: '$cliente.nome' }, 'Avulso' ] },
                        null
                    ] },
                    Desde: { $ifNull: [ '$sessao.hora_inicio', null ] }
                } },
                { $sort: { Computador: 1 } }
            ]";

            await ViewComputadores.Carregar("computador", pipeline, "Computador", "Processador", "Status", "Cliente", "Desde");
            ViewComputadores.Columns["Desde"].DefaultCellStyle.Format = "dd/MM HH:mm";
        }

        private async Task Atualizar()
        {
            await PopularCards();
            await PopularComputadores();
        }

        private async void Dashboard_Load(object sender, EventArgs e)
        {
            await Atualizar();
        }

        private async void btnAtualizar_Click(object sender, EventArgs e)
        {
            await Atualizar();
        }

        private void ViewComputadores_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (ViewComputadores.Columns[e.ColumnIndex].Name == "Status")
                Computadores.FormatarStatus(e);
        }
    }
}
