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
    public partial class Sessoes : UserControl
    {
        private bool _carregando = false;

        public Sessoes()
        {
            InitializeComponent();

            cabecalho1.AdicionarBotao("Iniciar Sessão", btnIniciar_Click);
            cabecalho1.AdicionarBotao("Adicionar Consumo", btnConsumo_Click);
            cabecalho1.AdicionarBotao("Encerrar Sessão", btnEncerrar_Click);
        }

        public async Task PopularSessoes()
        {
            object selecionada = ViewSessoes.ValorSelecionado("Codigo");

            string pesquisa = "{}";

            if (!string.IsNullOrWhiteSpace(cabecalho1.TextoPesquisa))
            {
                long.TryParse(cabecalho1.TextoPesquisa, out long computador);

                pesquisa = $@"{{ $or: [
                    {{ Cliente: {Database.Json(Database.Contem(cabecalho1.TextoPesquisa))} }},
                    {{ Computador: {computador} }}
                ] }}";
            }

            string pipeline = $@"[
                {{ $match: {{ hora_fim: null }} }},
                {{ $lookup: {{ from: 'cliente', localField: 'cpf_cliente', foreignField: 'cpf', as: 'cliente' }} }},
                {{ $lookup: {{ from: 'computador', localField: 'codigo_computador', foreignField: 'codigo', as: 'computador' }} }},
                {{ $project: {{
                    _id: 0,
                    Codigo: '$codigo',
                    Cliente: {{ $ifNull: [ {{ $first: '$cliente.nome' }}, 'Avulso' ] }},
                    Computador: '$codigo_computador',
                    Inicio: '$hora_inicio',
                    Tempo: {{ $literal: '' }},
                    'Valor Hora': {{ $ifNull: [ {{ $first: '$computador.valor_hora' }}, 0 ] }},
                    Consumo: {{ $sum: {{ $map: {{
                        input: {{ $ifNull: [ '$consumo', [] ] }},
                        as: 'item',
                        in: {{ $multiply: [ '$$item.quantidade', '$$item.preco' ] }}
                    }} }} }},
                    Parcial: {{ $literal: '' }}
                }} }},
                {{ $match: {pesquisa} }},
                {{ $sort: {{ Inicio: 1 }} }}
            ]";

            _carregando = true;
            await ViewSessoes.Carregar("sessao", pipeline, "Codigo", "Cliente", "Computador", "Inicio", "Tempo", "Valor Hora", "Consumo", "Parcial");

            if (selecionada != null)
                ViewSessoes.SelecionarLinha("Codigo", selecionada);
            _carregando = false;

            ViewSessoes.FormatarMoeda("Valor Hora", "Consumo");
            ViewSessoes.Columns["Inicio"].DefaultCellStyle.Format = "dd/MM HH:mm";

            await PopularConsumo();
        }

        public async Task PopularConsumo()
        {
            object codigoSessao = ViewSessoes.ValorSelecionado("Codigo");

            if (codigoSessao == null)
            {
                ViewConsumo.DataSource = null;
                lblConsumo.Text = "Consumo da sessão";
                return;
            }

            string pipeline = $@"[
                {{ $match: {{ codigo: {Convert.ToInt64(codigoSessao)} }} }},
                {{ $unwind: '$consumo' }},
                {{ $project: {{
                    _id: 0,
                    Codigo: '$consumo.codigo',
                    Produto: '$consumo.nome_produto',
                    Quantidade: '$consumo.quantidade',
                    Preco: '$consumo.preco',
                    Total: {{ $multiply: [ '$consumo.quantidade', '$consumo.preco' ] }},
                    Hora: '$consumo.data'
                }} }},
                {{ $sort: {{ Hora: 1 }} }}
            ]";

            await ViewConsumo.Carregar("sessao", pipeline, "Codigo", "Produto", "Quantidade", "Preco", "Total", "Hora");
            ViewConsumo.FormatarMoeda("Preco", "Total");
            ViewConsumo.Columns["Hora"].DefaultCellStyle.Format = "HH:mm";

            lblConsumo.Text = $"Consumo da sessão #{codigoSessao}  -  Total: {ViewConsumo.Somar("Total"):C2}";
        }

        public async Task RemoverConsumo(long codigo)
        {
            BsonDocument sessao = await Database.BuscarAsync("sessao", new BsonDocument("consumo.codigo", codigo));

            if (sessao != null)
            {
                BsonDocument item = sessao["consumo"].AsBsonArray
                                                     .Select(c => c.AsBsonDocument)
                                                     .First(c => c["codigo"].ToInt64() == codigo);

                await Database.Colecao("sessao").UpdateOneAsync(
                    new BsonDocument("codigo", sessao["codigo"]),
                    new BsonDocument("$pull", new BsonDocument("consumo", new BsonDocument("codigo", codigo))));

                await Database.Colecao("produto").UpdateOneAsync(
                    new BsonDocument("codigo", item["codigo_produto"]),
                    new BsonDocument("$inc", new BsonDocument("estoque", item["quantidade"])));
            }

            await PopularSessoes();
        }

        private long? SessaoSelecionada()
        {
            object codigo = ViewSessoes.ValorSelecionado("Codigo");

            if (codigo == null)
            {
                MessageBox.Show("Selecione uma sessão.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            return Convert.ToInt64(codigo);
        }

        private async void Sessoes_Load(object sender, EventArgs e)
        {
            await PopularSessoes();
            timer1.Start();
        }

        private async void cabecalho1_Pesquisar(object sender, EventArgs e)
        {
            await PopularSessoes();
        }

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            frmIniciarSessao frm = new frmIniciarSessao(this);

            frm.ShowDialog();
        }

        private void btnConsumo_Click(object sender, EventArgs e)
        {
            long? codigo = SessaoSelecionada();

            if (codigo == null)
                return;

            frmConsumo frm = new frmConsumo(this, codigo.Value);

            frm.ShowDialog();
        }

        private void btnEncerrar_Click(object sender, EventArgs e)
        {
            long? codigo = SessaoSelecionada();

            if (codigo == null)
                return;

            frmEncerrarSessao frm = new frmEncerrarSessao(this, codigo.Value);

            frm.ShowDialog();
        }

        private async void btnRemoverConsumo_Click(object sender, EventArgs e)
        {
            object codigo = ViewConsumo.ValorSelecionado("Codigo");

            if (codigo == null)
                return;

            string produto = ViewConsumo.ValorSelecionado("Produto").ToString();

            if (MessageBox.Show($"Remover {produto} da sessão? O produto volta pro estoque.", "Atenção", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                await RemoverConsumo(Convert.ToInt64(codigo));
        }

        private async void ViewSessoes_SelectionChanged(object sender, EventArgs e)
        {
            if (!_carregando)
                await PopularConsumo();
        }

        private void ViewSessoes_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            string coluna = ViewSessoes.Columns[e.ColumnIndex].Name;

            if (coluna != "Tempo" && coluna != "Parcial")
                return;

            DataGridViewRow row = ViewSessoes.Rows[e.RowIndex];
            DateTime inicio = Convert.ToDateTime(row.Cells["Inicio"].Value);

            if (coluna == "Tempo")
            {
                e.Value = Cobranca.FormatarTempo(DateTime.Now - inicio);
            }
            else
            {
                decimal valorHora = Convert.ToDecimal(row.Cells["Valor Hora"].Value);
                decimal consumo = Convert.ToDecimal(row.Cells["Consumo"].Value);

                e.Value = (Cobranca.ValorTempo(inicio, DateTime.Now, valorHora) + consumo).ToString("C2");
            }

            e.FormattingApplied = true;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (Parent == null)
            {
                timer1.Stop();
                return;
            }

            ViewSessoes.Invalidate();
        }
    }
}
