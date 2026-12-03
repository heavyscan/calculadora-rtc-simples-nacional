using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CalculadoraRTC
{
    public sealed class JanelaSimplesNacionalForm : Form
    {
        private MotorSimplesNacionalRTC _motor;
        private RepositorioSimplesNacionalDB _repo;
        private ParametrosSimulacaoSN _params;

        private Label _lblCaminhoDb;
        private Button _btnEnviarXml;
        private Button _btnEnviarPasta;

        private TextBox _txtDataSim;
        private ComboBox _cmbRegimeSn;
        private ComboBox _cmbCAtivSn;
        private TextBox _txtPCbsSn;
        private TextBox _txtPIbsSn;
        private TextBox _txtCClassTrib;
        private ComboBox _cmbEnteGov;
        private CheckBox _chkPriorizarXml;

        private Label _kpiNotasItens;
        private Label _kpiTotalAtual;
        private Label _kpiReceitaBrutaSn;
        private Label _kpiTributosSn;
        private Label _kpiTotalSnBruto;
        private Label _kpiTotalSnLiq;

        private TextBox _txtBuscaItens;
        private DataGridView _gridItens;
        private TextBox _txtDetalheItem;

        private DataGridView _gridResumoNFe;
        private DataGridView _gridAtividades;
        private TextBox _txtBuscaClass;
        private DataGridView _gridClassificacoes;

        private Label _lblStatus;
        private ProgressBar _progressBar;

        private Dictionary<string, Dictionary<string, object>> _mapaItensAtuais;
        private List<Dictionary<string, object>> _listaClassificacoes;

        public JanelaSimplesNacionalForm()
        {
            _mapaItensAtuais = new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
            _listaClassificacoes = new List<Dictionary<string, object>>();

            _motor = new MotorSimplesNacionalRTC();
            _repo = new RepositorioSimplesNacionalDB(RepositorioSimplesNacionalDB.CaminhoPadrao());
            _params = _repo.CarregarParametros();

            Text = "Calculadora RTC — Simples Nacional & Recálculo de Preços (NT 2026.005 - Receita Federal)";
            Size = new Size(1460, 860);
            MinimumSize = new Size(1200, 720);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(241, 245, 249);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            try
            {
                Icon icoExe = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icoExe != null) Icon = icoExe;
            }
            catch { Icon = SystemIcons.Shield; }

            ConstruirInterface();
            CarregarCatalogosOficiais();
            PreencherCamposParametros();
            AtualizarDadosNaTela();
        }

        private static void AtivarDoubleBuffer(DataGridView dgv)
        {
            PropertyInfo pi = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (pi != null) pi.SetValue(dgv, true, null);
        }

        private static string FmtRS(object val)
        {
            return "R$ " + ArredondamentoSN.FormatarMoedaBR(ArredondamentoSN.ToDecimal(val, 0m));
        }

        private static string FmtPctFrac(object val)
        {
            decimal pct = ArredondamentoSN.ToDecimal(val, 0m) * 100m;
            return ArredondamentoSN.FormatarPercentualBR(pct) + "%";
        }

        private void ConstruirInterface()
        {
            // 1. Rodapé
            Panel rodape = new Panel();
            rodape.Dock = DockStyle.Bottom;
            rodape.Height = 32;
            rodape.BackColor = Color.FromArgb(226, 232, 240);
            rodape.Padding = new Padding(12, 5, 12, 5);

            _progressBar = new ProgressBar();
            _progressBar.Dock = DockStyle.Right;
            _progressBar.Width = 220;
            rodape.Controls.Add(_progressBar);

            _lblStatus = new Label();
            _lblStatus.Dock = DockStyle.Fill;
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.ForeColor = Color.FromArgb(30, 41, 59);
            _lblStatus.Text = "Pronto. Envie múltiplos arquivos .XML (ou .ZIP / Pasta) para simular no Simples Nacional (NT 2026.005).";
            rodape.Controls.Add(_lblStatus);

            // 2. Cabeçalho Institucional (Verde-Petróleo Escuro - Simples Nacional)
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 66;
            header.BackColor = Color.FromArgb(6, 52, 59);
            header.Padding = new Padding(16, 10, 16, 10);

            Panel hdrDir = new Panel();
            hdrDir.Dock = DockStyle.Right;
            hdrDir.Width = 380;

            _lblCaminhoDb = new Label();
            _lblCaminhoDb.Dock = DockStyle.Top;
            _lblCaminhoDb.Height = 20;
            _lblCaminhoDb.TextAlign = ContentAlignment.MiddleRight;
            _lblCaminhoDb.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            _lblCaminhoDb.ForeColor = Color.FromArgb(110, 231, 183);
            _lblCaminhoDb.Text = "Banco SQLite: " + Path.GetFileName(_repo.CaminhoDb);

            FlowLayoutPanel flwDb = new FlowLayoutPanel();
            flwDb.Dock = DockStyle.Bottom;
            flwDb.Height = 26;
            flwDb.FlowDirection = FlowDirection.RightToLeft;
            flwDb.WrapContents = false;

            Button btnAbrirPasta = CriarBotao("Abrir Pasta", Color.FromArgb(51, 65, 85), Color.White, 95, 24, 8F);
            btnAbrirPasta.Click += delegate { AbrirPastaBanco(); };
            Button btnTrocarDb = CriarBotao("Selecionar/Criar Banco (.db)", Color.FromArgb(5, 150, 105), Color.White, 180, 24, 8F);
            btnTrocarDb.Click += delegate { TrocarBanco(); };

            flwDb.Controls.Add(btnAbrirPasta);
            flwDb.Controls.Add(btnTrocarDb);
            hdrDir.Controls.Add(_lblCaminhoDb);
            hdrDir.Controls.Add(flwDb);
            header.Controls.Add(hdrDir);

            Label lblTitulo = new Label();
            lblTitulo.Dock = DockStyle.Top;
            lblTitulo.Height = 26;
            lblTitulo.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
            lblTitulo.ForeColor = Color.White;
            lblTitulo.Text = "Calculadora RTC — Simples Nacional & Recálculo de Preços (NT 2026.005)";

            Label lblSub = new Label();
            lblSub.Dock = DockStyle.Fill;
            lblSub.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            lblSub.ForeColor = Color.FromArgb(209, 250, 229);
            lblSub.Text = "Métricas Oficiais: ReceitaFederal/calculadora-rtc-simples-nacional • Base SQLite Embarcada: " + _motor.ObterVersaoBaseOficial();

            header.Controls.Add(lblSub);
            header.Controls.Add(lblTitulo);

            // 3. Barra de Ações e Parâmetros do Simples Nacional
            Panel painelTopo = new Panel();
            painelTopo.Dock = DockStyle.Top;
            painelTopo.Height = 102;
            painelTopo.BackColor = Color.White;
            painelTopo.Padding = new Padding(12, 8, 12, 8);

            Panel linhaBotoes = new Panel();
            linhaBotoes.Dock = DockStyle.Top;
            linhaBotoes.Height = 38;

            FlowLayoutPanel flwEsq = new FlowLayoutPanel();
            flwEsq.Dock = DockStyle.Left;
            flwEsq.Width = 790;
            flwEsq.WrapContents = false;

            _btnEnviarXml = CriarBotao("+ Enviar Arquivos .XML / .ZIP", Color.FromArgb(21, 128, 61), Color.White, 210, 32, 9.25F);
            _btnEnviarXml.Click += delegate { EnviarArquivosXml(); };

            _btnEnviarPasta = CriarBotao("Enviar Pasta com XMLs", Color.FromArgb(15, 118, 110), Color.White, 175, 32, 9.25F);
            _btnEnviarPasta.Click += delegate { EnviarPastaXml(); };

            Button btnExportXlsx = CriarBotao("Exportar Excel (.XLSX - Sim. RT SN + Base)", Color.FromArgb(29, 78, 216), Color.White, 275, 32, 9.25F);
            btnExportXlsx.Click += delegate { ExportarXlsx(); };

            Button btnExportCsv = CriarBotao("Exportar .CSV", Color.FromArgb(71, 85, 105), Color.White, 102, 32, 8.75F);
            btnExportCsv.Click += delegate { ExportarCsv(); };

            flwEsq.Controls.Add(_btnEnviarXml);
            flwEsq.Controls.Add(_btnEnviarPasta);
            flwEsq.Controls.Add(btnExportXlsx);
            flwEsq.Controls.Add(btnExportCsv);

            FlowLayoutPanel flwPresets = new FlowLayoutPanel();
            flwPresets.Dock = DockStyle.Right;
            flwPresets.Width = 620;
            flwPresets.FlowDirection = FlowDirection.RightToLeft;
            flwPresets.WrapContents = false;

            Button btnPreServ = CriarBotao("Anexo III Serv. (CBS 1,95% | IBS 2,00%)", Color.FromArgb(243, 232, 255), Color.FromArgb(107, 33, 168), 205, 28, 8F);
            btnPreServ.Click += delegate { AplicarPreset("1,95", "2,00", "07"); };

            Button btnPreCom = CriarBotao("Anexo I Com. (CBS 0,80% | IBS 1,25%)", Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61), 198, 28, 8F);
            btnPreCom.Click += delegate { AplicarPreset("0,80", "1,25", "01"); };

            Button btnPreRfb = CriarBotao("Exemplo RFB (pCBSSN 2,75% | pIBSSN 1,25%)", Color.FromArgb(224, 242, 254), Color.FromArgb(3, 105, 161), 210, 28, 8F);
            btnPreRfb.Click += delegate { AplicarPreset("2,75", "1,25", "01"); };

            flwPresets.Controls.Add(btnPreServ);
            flwPresets.Controls.Add(btnPreCom);
            flwPresets.Controls.Add(btnPreRfb);

            linhaBotoes.Controls.Add(flwPresets);
            linhaBotoes.Controls.Add(flwEsq);

            Panel linhaParams = new Panel();
            linhaParams.Dock = DockStyle.Bottom;
            linhaParams.Height = 40;

            Button btnRecalc = CriarBotao("Salvar e Recalcular Banco", Color.FromArgb(124, 58, 237), Color.White, 185, 28, 8.75F);
            btnRecalc.Dock = DockStyle.Right;
            btnRecalc.Click += delegate { SalvarERecalcularBanco(); };
            linhaParams.Controls.Add(btnRecalc);

            FlowLayoutPanel flwP = new FlowLayoutPanel();
            flwP.Dock = DockStyle.Fill;
            flwP.WrapContents = false;
            flwP.Padding = new Padding(0, 4, 0, 0);

            _txtDataSim = AdicionarCampoParam(flwP, "Data:", 74);

            AdicionarRotulo(flwP, "Regime:");
            _cmbRegimeSn = new ComboBox();
            _cmbRegimeSn.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbRegimeSn.Width = 175;
            _cmbRegimeSn.Items.AddRange(new object[]
            {
                "CRT 1 - Simples Pleno",
                "CRT 2 - Sublimite (só CBS)",
                "CRT 3 - Opção SN Pendente",
                "Optante Regime Regular (Fora DAS)"
            });
            _cmbRegimeSn.SelectedIndex = 0;
            _cmbRegimeSn.Margin = new Padding(0, 2, 6, 0);
            flwP.Controls.Add(_cmbRegimeSn);

            AdicionarRotulo(flwP, "cAtivSN:");
            _cmbCAtivSn = new ComboBox();
            _cmbCAtivSn.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbCAtivSn.Width = 148;
            _cmbCAtivSn.Margin = new Padding(0, 2, 6, 0);
            flwP.Controls.Add(_cmbCAtivSn);

            _txtPCbsSn = AdicionarCampoParam(flwP, "pCBSSN (%):", 52);
            _txtPIbsSn = AdicionarCampoParam(flwP, "pIBSSN (%):", 52);
            _txtCClassTrib = AdicionarCampoParam(flwP, "cClassTrib:", 56);

            AdicionarRotulo(flwP, "Gov:");
            _cmbEnteGov = new ComboBox();
            _cmbEnteGov.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbEnteGov.Width = 96;
            _cmbEnteGov.Items.AddRange(new object[] { "Não", "1-União", "2-Estado", "3-DF", "4-Município" });
            _cmbEnteGov.SelectedIndex = 0;
            _cmbEnteGov.Margin = new Padding(0, 2, 6, 0);
            flwP.Controls.Add(_cmbEnteGov);

            _chkPriorizarXml = new CheckBox();
            _chkPriorizarXml.Text = "cClassTrib XML";
            _chkPriorizarXml.AutoSize = true;
            _chkPriorizarXml.Margin = new Padding(4, 4, 4, 0);
            flwP.Controls.Add(_chkPriorizarXml);

            linhaParams.Controls.Add(flwP);
            painelTopo.Controls.Add(linhaParams);
            painelTopo.Controls.Add(linhaBotoes);

            // 4. Cards de KPIs
            TableLayoutPanel tblKpis = new TableLayoutPanel();
            tblKpis.Dock = DockStyle.Top;
            tblKpis.Height = 68;
            tblKpis.ColumnCount = 6;
            tblKpis.RowCount = 1;
            tblKpis.Padding = new Padding(9, 6, 9, 4);
            for (int i = 0; i < 6; i++)
                tblKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.666F));

            _kpiNotasItens = CriarCardKpi(tblKpis, 0, "NOTAS / ITENS NO BANCO", Color.FromArgb(15, 23, 42));
            _kpiTotalAtual = CriarCardKpi(tblKpis, 1, "PREÇO TOTAL ATUAL (NF-e)", Color.FromArgb(30, 58, 138));
            _kpiReceitaBrutaSn = CriarCardKpi(tblKpis, 2, "RECEITA BRUTA SN (vRBSN)", Color.FromArgb(6, 95, 70));
            _kpiTributosSn = CriarCardKpi(tblKpis, 3, "TRIBUTOS SN (CBS + IBS)", Color.FromArgb(109, 40, 217));
            _kpiTotalSnBruto = CriarCardKpi(tblKpis, 4, "2027 SN (BASE RECEITA BRUTA)", Color.FromArgb(21, 128, 61));
            _kpiTotalSnLiq = CriarCardKpi(tblKpis, 5, "2027 SN (PREÇO LÍQUIDO)", Color.FromArgb(67, 56, 202));

            // 5. Abas
            Panel centro = new Panel();
            centro.Dock = DockStyle.Fill;
            centro.Padding = new Padding(12, 4, 12, 6);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);

            tabs.TabPages.Add(ConstruirAbaItens());
            tabs.TabPages.Add(ConstruirAbaResumoNFe());
            tabs.TabPages.Add(ConstruirAbaCatalogosSN());
            tabs.TabPages.Add(ConstruirAbaSobre());

            centro.Controls.Add(tabs);

            Controls.Add(centro);
            Controls.Add(tblKpis);
            Controls.Add(painelTopo);
            Controls.Add(header);
            Controls.Add(rodape);
        }

        private TabPage ConstruirAbaItens()
        {
            TabPage tab = new TabPage("  Sim. RT — Simples Nacional (Itens)  ");
            tab.BackColor = Color.White;
            tab.Padding = new Padding(8);

            Panel barraFiltro = new Panel();
            barraFiltro.Dock = DockStyle.Top;
            barraFiltro.Height = 36;

            Label lblB = new Label();
            lblB.Text = "Buscar (NF, Emitente, Destinatário, Produto, NCM, cClassTrib, cAtivSN):";
            lblB.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblB.AutoSize = true;
            lblB.Location = new Point(2, 7);
            barraFiltro.Controls.Add(lblB);

            _txtBuscaItens = new TextBox();
            _txtBuscaItens.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            _txtBuscaItens.Location = new Point(385, 4);
            _txtBuscaItens.Width = 320;
            _txtBuscaItens.TextChanged += delegate { AtualizarDadosNaTela(); };
            barraFiltro.Controls.Add(_txtBuscaItens);

            Button btnLimparFiltro = CriarBotao("Limpar Filtro", Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), 95, 26, 8.25F);
            btnLimparFiltro.Location = new Point(712, 4);
            btnLimparFiltro.Click += delegate { _txtBuscaItens.Text = ""; };
            barraFiltro.Controls.Add(btnLimparFiltro);

            FlowLayoutPanel flwDel = new FlowLayoutPanel();
            flwDel.Dock = DockStyle.Right;
            flwDel.Width = 330;
            flwDel.FlowDirection = FlowDirection.RightToLeft;

            Button btnLimparBanco = CriarBotao("Limpar Todo o Banco", Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28), 150, 26, 8.25F);
            btnLimparBanco.Click += delegate { LimparBanco(); };
            Button btnExcluirSel = CriarBotao("Excluir Selecionados", Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14), 145, 26, 8.25F);
            btnExcluirSel.Click += delegate { ExcluirSelecionados(); };

            flwDel.Controls.Add(btnLimparBanco);
            flwDel.Controls.Add(btnExcluirSel);
            barraFiltro.Controls.Add(flwDel);

            GroupBox grpDet = new GroupBox();
            grpDet.Dock = DockStyle.Bottom;
            grpDet.Height = 96;
            grpDet.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            grpDet.ForeColor = Color.FromArgb(6, 52, 59);
            grpDet.Text = " Memória de Cálculo Oficial do Simples Nacional (NT 2026.005) & Diagnóstico do Item ";

            _txtDetalheItem = new TextBox();
            _txtDetalheItem.Dock = DockStyle.Fill;
            _txtDetalheItem.Multiline = true;
            _txtDetalheItem.ReadOnly = true;
            _txtDetalheItem.ScrollBars = ScrollBars.Vertical;
            _txtDetalheItem.BorderStyle = BorderStyle.None;
            _txtDetalheItem.BackColor = Color.FromArgb(248, 250, 252);
            _txtDetalheItem.ForeColor = Color.FromArgb(30, 41, 59);
            _txtDetalheItem.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            grpDet.Controls.Add(_txtDetalheItem);

            _gridItens = CriarGridPadrao();
            _gridItens.SelectionChanged += delegate { AoSelecionarItem(); };

            AdicionarColuna(_gridItens, "chave_unica_item", "ID", 10, false, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridItens, "numero_nf", "Nº NF", 75, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "data_emissao", "Emissão", 85, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "emit_nome", "Emitente", 155, true, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridItens, "dest_nome", "Destinatário", 165, true, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridItens, "n_item", "Item", 45, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "item_codigo_sim", "Código / Produto", 130, true, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridItens, "ncm", "NCM", 80, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "cativ_sn", "cAtivSN", 62, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "anexo_sn", "Anexo", 60, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "cclasstrib_sn", "cClassTrib", 78, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "tp_rbsn", "tpRBSN", 60, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridItens, "atual_preco_bruto", "Preço Bruto Atual", 118, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "atual_preco_liquido", "Preço Líquido Base", 118, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_vrbsn_item", "Receita Bruta (vRBSN)", 128, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_vbc", "Base SN (vBC)", 115, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_p_cbs_frac", "pCBSSN", 75, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_v_cbs", "vCBSSN (CBS)", 105, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_p_ibs_frac", "pIBSSN", 75, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_v_ibs", "vIBSSN (IBS)", 105, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_v_pend_susp_total", "Pend./Susp.", 98, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_total_item_tributos", "Total Trib. SN", 112, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_preco_total_bruto", "2027 Total SN (Bruto)", 135, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "sn_liq_preco_total", "2027 Total SN (Líquido)", 138, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridItens, "variacao_liq_vs_atual_rs", "Dif. Líquido x Atual", 125, true, DataGridViewContentAlignment.MiddleRight);

            tab.Controls.Add(_gridItens);
            tab.Controls.Add(grpDet);
            tab.Controls.Add(barraFiltro);
            return tab;
        }

        private TabPage ConstruirAbaResumoNFe()
        {
            TabPage tab = new TabPage("  Resumo Consolidado por NF-e  ");
            tab.BackColor = Color.White;
            tab.Padding = new Padding(8);

            _gridResumoNFe = CriarGridPadrao();
            AdicionarColuna(_gridResumoNFe, "numero_nf", "Nº NF", 85, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridResumoNFe, "serie", "Série", 55, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridResumoNFe, "data_emissao", "Emissão", 90, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridResumoNFe, "emit_nome", "Emitente", 185, true, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridResumoNFe, "dest_nome", "Destinatário", 205, true, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridResumoNFe, "dest_uf", "UF", 48, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridResumoNFe, "qtd_itens", "Itens", 55, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridResumoNFe, "total_atual_nf", "Total NF Atual", 122, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "total_vrbsn_receita_bruta", "Receita Bruta (vRBSN)", 135, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "total_cbs_sn", "Total CBS-SN", 115, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "total_ibs_sn", "Total IBS-SN", 115, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "total_pend_susp_sn", "Pend./Susp.", 110, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "total_tributos_sn", "Total Tributos SN", 125, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "total_2027_sn_bruto", "Total 2027 SN (Bruto)", 140, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "total_2027_sn_liquido", "Total 2027 SN (Líquido)", 142, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridResumoNFe, "chave_nfe", "Chave de Acesso NF-e", 310, true, DataGridViewContentAlignment.MiddleLeft);

            tab.Controls.Add(_gridResumoNFe);
            return tab;
        }

        private TabPage ConstruirAbaCatalogosSN()
        {
            TabPage tab = new TabPage("  Catálogos Oficiais cAtivSN & tpRBSN (Receita Federal)  ");
            tab.BackColor = Color.White;
            tab.Padding = new Padding(8);

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;
            split.SplitterDistance = 220;

            GroupBox grpAtiv = new GroupBox();
            grpAtiv.Dock = DockStyle.Fill;
            grpAtiv.Text = " Catálogo Oficial de Atividades do Simples Nacional (cAtivSN — Duplo-clique para selecionar) ";
            grpAtiv.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            grpAtiv.ForeColor = Color.FromArgb(6, 52, 59);

            _gridAtividades = CriarGridPadrao();
            _gridAtividades.CellDoubleClick += AoDuploCliqueAtividade;
            AdicionarColuna(_gridAtividades, "cativsn", "cAtivSN", 75, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridAtividades, "rotulo_anexo", "Anexo / Regra", 210, true, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridAtividades, "anexo_padrao", "Sem Fator R", 95, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridAtividades, "anexo_fator_r", "Com Fator R", 95, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridAtividades, "descricao", "Descrição Oficial da Atividade (LC 123 / NT 2026.005)", 760, true, DataGridViewContentAlignment.MiddleLeft);
            grpAtiv.Controls.Add(_gridAtividades);
            split.Panel1.Controls.Add(grpAtiv);

            GroupBox grpCltr = new GroupBox();
            grpCltr.Dock = DockStyle.Fill;
            grpCltr.Text = " Classificações Tributárias (cClassTrib × Tipo de Receita Bruta tpRBSN — Duplo-clique para selecionar) ";
            grpCltr.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            grpCltr.ForeColor = Color.FromArgb(15, 41, 66);

            Panel topoC = new Panel();
            topoC.Dock = DockStyle.Top;
            topoC.Height = 32;
            Label lb = new Label();
            lb.Text = "Filtrar cClassTrib / tpRBSN:";
            lb.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            lb.AutoSize = true;
            lb.Location = new Point(4, 6);
            topoC.Controls.Add(lb);

            _txtBuscaClass = new TextBox();
            _txtBuscaClass.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            _txtBuscaClass.Location = new Point(165, 3);
            _txtBuscaClass.Width = 300;
            _txtBuscaClass.TextChanged += delegate { FiltrarClassificacoes(); };
            topoC.Controls.Add(_txtBuscaClass);

            _gridClassificacoes = CriarGridPadrao();
            _gridClassificacoes.CellDoubleClick += AoDuploCliqueClassificacao;
            AdicionarColuna(_gridClassificacoes, "cclasstrib", "cClassTrib", 85, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridClassificacoes, "cst", "CST", 60, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridClassificacoes, "tprbsn", "tpRBSN", 65, true, DataGridViewContentAlignment.MiddleCenter);
            AdicionarColuna(_gridClassificacoes, "tprbsn_desc", "Efeito na Receita Bruta SN", 270, true, DataGridViewContentAlignment.MiddleLeft);
            AdicionarColuna(_gridClassificacoes, "fator_receita", "Fator BC", 80, true, DataGridViewContentAlignment.MiddleRight);
            AdicionarColuna(_gridClassificacoes, "descricao", "Descrição Oficial cClassTrib", 660, true, DataGridViewContentAlignment.MiddleLeft);

            grpCltr.Controls.Add(_gridClassificacoes);
            grpCltr.Controls.Add(topoC);
            split.Panel2.Controls.Add(grpCltr);

            tab.Controls.Add(split);
            return tab;
        }

        private static Image CarregarImagemLogo()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream st = asm.GetManifestResourceStream("Logo.jpeg"))
                {
                    if (st != null)
                        using (Image tmp = Image.FromStream(st)) return new Bitmap(tmp);
                }
            }
            catch { }
            try
            {
                string cam = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logo.jpeg");
                if (File.Exists(cam))
                {
                    byte[] bytes = File.ReadAllBytes(cam);
                    using (MemoryStream ms = new MemoryStream(bytes))
                    using (Image tmp = Image.FromStream(ms)) return new Bitmap(tmp);
                }
            }
            catch { }
            return null;
        }

        private TabPage ConstruirAbaSobre()
        {
            TabPage tab = new TabPage("  Sobre  ");
            tab.BackColor = Color.FromArgb(7, 17, 26);

            Panel cardCentral = new Panel();
            cardCentral.Size = new Size(680, 500);
            cardCentral.BackColor = Color.FromArgb(10, 23, 36);
            cardCentral.BorderStyle = BorderStyle.FixedSingle;

            PictureBox picLogo = new PictureBox();
            picLogo.Size = new Size(460, 300);
            picLogo.Location = new Point((cardCentral.Width - picLogo.Width) / 2, 18);
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.BackColor = Color.Transparent;
            Image imgLogo = CarregarImagemLogo();
            if (imgLogo != null) picLogo.Image = imgLogo;
            cardCentral.Controls.Add(picLogo);

            Label lblNomeSistema = new Label();
            lblNomeSistema.AutoSize = false;
            lblNomeSistema.Size = new Size(640, 28);
            lblNomeSistema.Location = new Point(20, 326);
            lblNomeSistema.TextAlign = ContentAlignment.MiddleCenter;
            lblNomeSistema.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblNomeSistema.ForeColor = Color.White;
            lblNomeSistema.Text = "Calculadora RTC — Simples Nacional & Recálculo de Preços";
            cardCentral.Controls.Add(lblNomeSistema);

            Label lblBase = new Label();
            lblBase.AutoSize = false;
            lblBase.Size = new Size(640, 22);
            lblBase.Location = new Point(20, 354);
            lblBase.TextAlign = ContentAlignment.MiddleCenter;
            lblBase.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblBase.ForeColor = Color.FromArgb(148, 163, 184);
            lblBase.Text = "Motor Oficial Receita Federal (NT 2026.005 / LC 214) • Base Embarcada: " + _motor.ObterVersaoBaseOficial();
            cardCentral.Controls.Add(lblBase);

            Panel sep = new Panel();
            sep.Size = new Size(520, 1);
            sep.Location = new Point(80, 388);
            sep.BackColor = Color.FromArgb(30, 58, 95);
            cardCentral.Controls.Add(sep);

            Label lblDev = new Label();
            lblDev.AutoSize = false;
            lblDev.Size = new Size(640, 28);
            lblDev.Location = new Point(20, 404);
            lblDev.TextAlign = ContentAlignment.MiddleCenter;
            lblDev.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblDev.ForeColor = Color.FromArgb(241, 245, 249);
            lblDev.Text = "Desenvolvedor: Luiz Eduardo E. de Souza";
            cardCentral.Controls.Add(lblDev);

            LinkLabel lnkContato = new LinkLabel();
            lnkContato.AutoSize = false;
            lnkContato.Size = new Size(460, 26);
            lnkContato.Location = new Point(65, 438);
            lnkContato.TextAlign = ContentAlignment.MiddleCenter;
            lnkContato.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lnkContato.ForeColor = Color.FromArgb(203, 213, 225);
            lnkContato.LinkColor = Color.FromArgb(56, 189, 248);
            lnkContato.ActiveLinkColor = Color.FromArgb(125, 211, 252);
            lnkContato.VisitedLinkColor = Color.FromArgb(56, 189, 248);
            string textoContato = "Contato: luizeduardoesouza@gmail.com";
            string email = "luizeduardoesouza@gmail.com";
            lnkContato.Text = textoContato;
            lnkContato.Links.Clear();
            lnkContato.Links.Add(textoContato.IndexOf(email, StringComparison.Ordinal), email.Length, email);
            lnkContato.LinkClicked += delegate
            {
                try { Process.Start("mailto:" + email); }
                catch
                {
                    Clipboard.SetText(email);
                    MessageBox.Show(this, "E-mail copiado para a área de transferência:\n" + email, "Contato", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            cardCentral.Controls.Add(lnkContato);

            Button btnCopiarEmail = CriarBotao("Copiar E-mail", Color.FromArgb(30, 58, 95), Color.FromArgb(224, 242, 254), 105, 26, 8.25F);
            btnCopiarEmail.Location = new Point(525, 438);
            btnCopiarEmail.Click += delegate
            {
                Clipboard.SetText(email);
                _lblStatus.Text = "E-mail de contato copiado: " + email;
            };
            cardCentral.Controls.Add(btnCopiarEmail);

            EventHandler centralizar = delegate
            {
                int x = Math.Max(16, (tab.ClientSize.Width - cardCentral.Width) / 2);
                int y = Math.Max(12, (tab.ClientSize.Height - cardCentral.Height) / 2);
                cardCentral.Location = new Point(x, y);
            };
            tab.Resize += centralizar;
            tab.Controls.Add(cardCentral);
            centralizar(null, EventArgs.Empty);
            return tab;
        }

        private static DataGridView CriarGridPadrao()
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.MultiSelect = true;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.RowHeadersVisible = false;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.GridColor = Color.FromArgb(226, 232, 240);
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersHeight = 32;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            g.DefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(209, 250, 229);
            g.DefaultCellStyle.SelectionForeColor = Color.FromArgb(6, 52, 59);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            g.RowTemplate.Height = 26;
            AtivarDoubleBuffer(g);
            return g;
        }

        private static void AdicionarColuna(DataGridView g, string nome, string titulo, int largura, bool visivel, DataGridViewContentAlignment align)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = nome;
            col.HeaderText = titulo;
            col.Width = largura;
            col.Visible = visivel;
            col.DefaultCellStyle.Alignment = align;
            col.SortMode = DataGridViewColumnSortMode.Automatic;
            g.Columns.Add(col);
        }

        private static Button CriarBotao(string texto, Color bg, Color fg, int w, int h, float fontSize)
        {
            Button b = new Button();
            b.Text = texto;
            b.Size = new Size(w, h);
            b.BackColor = bg;
            b.ForeColor = fg;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = new Font("Segoe UI", fontSize, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private static void AdicionarRotulo(FlowLayoutPanel parent, string rotulo)
        {
            Label l = new Label();
            l.Text = rotulo;
            l.AutoSize = true;
            l.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            l.ForeColor = Color.FromArgb(51, 65, 85);
            l.Margin = new Padding(2, 6, 2, 0);
            parent.Controls.Add(l);
        }

        private static TextBox AdicionarCampoParam(FlowLayoutPanel parent, string rotulo, int width)
        {
            AdicionarRotulo(parent, rotulo);
            TextBox t = new TextBox();
            t.Width = width;
            t.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            t.Margin = new Padding(0, 2, 6, 0);
            parent.Controls.Add(t);
            return t;
        }

        private static Label CriarCardKpi(TableLayoutPanel tbl, int col, string titulo, Color corValor)
        {
            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.BackColor = Color.White;
            card.BorderStyle = BorderStyle.FixedSingle;
            card.Margin = new Padding(3, 0, 3, 0);
            card.Padding = new Padding(8, 5, 8, 5);

            Label lTit = new Label();
            lTit.Dock = DockStyle.Top;
            lTit.Height = 16;
            lTit.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
            lTit.ForeColor = Color.FromArgb(100, 116, 139);
            lTit.Text = titulo;

            Label lVal = new Label();
            lVal.Dock = DockStyle.Fill;
            lVal.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
            lVal.ForeColor = corValor;
            lVal.Text = "R$ 0,00";

            card.Controls.Add(lVal);
            card.Controls.Add(lTit);
            tbl.Controls.Add(card, col, 0);
            return lVal;
        }

        private void CarregarCatalogosOficiais()
        {
            var ativs = _motor.ListarAtividadesOficiaisSN("2027-01-01");
            _cmbCAtivSn.Items.Clear();
            _gridAtividades.Rows.Clear();
            foreach (var a in ativs)
            {
                string cod = Convert.ToString(a["cativsn"]);
                string rot = Convert.ToString(a["rotulo_anexo"]);
                _cmbCAtivSn.Items.Add(string.Format("{0} - Anexo {1}", cod, rot));
                _gridAtividades.Rows.Add(cod, rot, a["anexo_padrao"], a["anexo_fator_r"], a["descricao"]);
            }
            if (_cmbCAtivSn.Items.Count > 0) _cmbCAtivSn.SelectedIndex = 0;

            _listaClassificacoes = _motor.ListarClassificacoesParaSN("2027-01-01");
            FiltrarClassificacoes();
        }

        private void FiltrarClassificacoes()
        {
            string termo = (_txtBuscaClass.Text ?? "").Trim().ToLowerInvariant();
            _gridClassificacoes.Rows.Clear();
            foreach (var c in _listaClassificacoes)
            {
                string concat = string.Format("{0} {1} {2} {3}", c["cclasstrib"], c["tprbsn"], c["tprbsn_desc"], c["descricao"]).ToLowerInvariant();
                if (!string.IsNullOrEmpty(termo) && !concat.Contains(termo)) continue;
                _gridClassificacoes.Rows.Add(
                    c["cclasstrib"],
                    c["cst"],
                    c["tprbsn"],
                    c["tprbsn_desc"],
                    ArredondamentoSN.FormatarPercentualBR(ArredondamentoSN.ToDecimal(c["fator_receita"], 1m) * 100m) + "%",
                    c["descricao"]
                );
            }
        }

        private void AoDuploCliqueAtividade(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            string cod = Convert.ToString(_gridAtividades.Rows[e.RowIndex].Cells["cativsn"].Value);
            SelecionarCAtivNoCombo(cod);
            MessageBox.Show(this, "Atividade cAtivSN '" + cod + "' selecionada nos parâmetros. Clique em 'Salvar e Recalcular Banco' para aplicar.", "cAtivSN Selecionado", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void AoDuploCliqueClassificacao(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            string cod = Convert.ToString(_gridClassificacoes.Rows[e.RowIndex].Cells["cclasstrib"].Value);
            _txtCClassTrib.Text = cod;
            _chkPriorizarXml.Checked = false;
            MessageBox.Show(this, "Classificação cClassTrib '" + cod + "' selecionada nos parâmetros. Clique em 'Salvar e Recalcular Banco' para aplicar.", "cClassTrib Selecionado", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void SelecionarCAtivNoCombo(string cod)
        {
            string prefix = (cod ?? "01").PadLeft(2, '0') + " ";
            for (int i = 0; i < _cmbCAtivSn.Items.Count; i++)
            {
                if (Convert.ToString(_cmbCAtivSn.Items[i]).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    _cmbCAtivSn.SelectedIndex = i;
                    return;
                }
            }
        }

        private void PreencherCamposParametros()
        {
            _txtDataSim.Text = _params.DataFatoGerador;
            _txtPCbsSn.Text = ArredondamentoSN.FormatarPercentualBR(_params.PCbsSn);
            _txtPIbsSn.Text = ArredondamentoSN.FormatarPercentualBR(_params.PIbsSn);
            _txtCClassTrib.Text = _params.CClassTribPadrao;
            _chkPriorizarXml.Checked = _params.UsarCClassTribDoXml;
            SelecionarCAtivNoCombo(_params.CAtivSnPadrao);

            if (_params.TpRegimeIbsCbs == 1) _cmbRegimeSn.SelectedIndex = 3;
            else if (_params.Crt == 3 && _params.TpRegimeIbsCbs == 2) _cmbRegimeSn.SelectedIndex = 2;
            else if (_params.Crt == 2) _cmbRegimeSn.SelectedIndex = 1;
            else _cmbRegimeSn.SelectedIndex = 0;

            _cmbEnteGov.SelectedIndex = (_params.TpEnteGov.HasValue && _params.TpEnteGov.Value >= 1 && _params.TpEnteGov.Value <= 4)
                ? _params.TpEnteGov.Value : 0;
        }

        private ParametrosSimulacaoSN LerParametrosDaTela()
        {
            decimal pCbs = ArredondamentoSN.ToDecimal(_txtPCbsSn.Text, -1m);
            decimal pIbs = ArredondamentoSN.ToDecimal(_txtPIbsSn.Text, -1m);
            if (pCbs < 0m || pIbs < 0m)
            {
                MessageBox.Show(this, "Informe alíquotas efetivas pCBSSN e pIBSSN válidas e não negativas.", "Parâmetros Inválidos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            ParametrosSimulacaoSN p = new ParametrosSimulacaoSN();
            p.DataFatoGerador = string.IsNullOrWhiteSpace(_txtDataSim.Text) ? "2027-01-01" : _txtDataSim.Text.Trim();
            p.PCbsSn = pCbs;
            p.PIbsSn = pIbs;
            string cc = (_txtCClassTrib.Text ?? "").Trim();
            p.CClassTribPadrao = string.IsNullOrEmpty(cc) ? "000001" : cc.PadLeft(6, '0');
            p.UsarCClassTribDoXml = _chkPriorizarXml.Checked;

            string selAtiv = Convert.ToString(_cmbCAtivSn.SelectedItem ?? "01");
            p.CAtivSnPadrao = selAtiv.Length >= 2 ? selAtiv.Substring(0, 2) : "01";

            int idxReg = _cmbRegimeSn.SelectedIndex;
            if (idxReg == 1) { p.Crt = 2; p.TpRegimeIbsCbs = null; }
            else if (idxReg == 2) { p.Crt = 3; p.TpRegimeIbsCbs = 2; }
            else if (idxReg == 3) { p.Crt = 1; p.TpRegimeIbsCbs = 1; }
            else { p.Crt = 1; p.TpRegimeIbsCbs = null; }

            p.TpEnteGov = _cmbEnteGov.SelectedIndex >= 1 ? (int?)_cmbEnteGov.SelectedIndex : null;
            return p;
        }

        private void AplicarPreset(string pCbs, string pIbs, string cAtiv)
        {
            _txtPCbsSn.Text = pCbs;
            _txtPIbsSn.Text = pIbs;
            SelecionarCAtivNoCombo(cAtiv);
            SalvarERecalcularBanco();
        }

        public void AtualizarDadosNaTela()
        {
            string busca = _txtBuscaItens != null ? _txtBuscaItens.Text : "";
            List<Dictionary<string, object>> itens = _repo.ListarItens(busca);
            List<Dictionary<string, object>> resumos = _repo.ListarResumoPorNFe();
            Dictionary<string, object> totais = _repo.ObterTotaisGerais();

            long qNotas = totais != null ? Convert.ToInt64(totais["total_notas"] ?? 0L) : 0L;
            long qItens = totais != null ? Convert.ToInt64(totais["total_itens"] ?? 0L) : 0L;
            _kpiNotasItens.Text = string.Format("{0} NF-e • {1} Itens", qNotas, qItens);
            _kpiTotalAtual.Text = FmtRS(totais != null ? totais["soma_atual_nf"] : 0m);
            _kpiReceitaBrutaSn.Text = FmtRS(totais != null ? totais["soma_vrbsn"] : 0m);
            _kpiTributosSn.Text = FmtRS(totais != null ? totais["soma_tributos_sn"] : 0m);
            _kpiTotalSnBruto.Text = FmtRS(totais != null ? totais["soma_sn_bruto"] : 0m);
            _kpiTotalSnLiq.Text = FmtRS(totais != null ? totais["soma_sn_liquido"] : 0m);

            _gridItens.SuspendLayout();
            _gridItens.Rows.Clear();
            _mapaItensAtuais.Clear();
            foreach (var it in itens)
            {
                string id = Convert.ToString(it["chave_unica_item"]);
                _mapaItensAtuais[id] = it;
                _gridItens.Rows.Add(
                    id,
                    it["numero_nf"],
                    it["data_emissao"],
                    it["emit_nome"],
                    it["dest_nome"],
                    it["n_item"],
                    it["item_codigo_sim"],
                    it["ncm"],
                    it["cativ_sn"],
                    it["anexo_sn"],
                    it["cclasstrib_sn"],
                    it["tp_rbsn"],
                    FmtRS(it["atual_preco_bruto"]),
                    FmtRS(it["atual_preco_liquido"]),
                    FmtRS(it["sn_vrbsn_item"]),
                    FmtRS(it["sn_vbc"]),
                    FmtPctFrac(it["sn_p_cbs_frac"]),
                    FmtRS(it["sn_v_cbs"]),
                    FmtPctFrac(it["sn_p_ibs_frac"]),
                    FmtRS(it["sn_v_ibs"]),
                    FmtRS(it["sn_v_pend_susp_total"]),
                    FmtRS(it["sn_total_item_tributos"]),
                    FmtRS(it["sn_preco_total_bruto"]),
                    FmtRS(it["sn_liq_preco_total"]),
                    FmtRS(it["variacao_liq_vs_atual_rs"])
                );
            }
            _gridItens.ResumeLayout();

            _gridResumoNFe.SuspendLayout();
            _gridResumoNFe.Rows.Clear();
            foreach (var nf in resumos)
            {
                _gridResumoNFe.Rows.Add(
                    nf["numero_nf"],
                    nf["serie"],
                    nf["data_emissao"],
                    nf["emit_nome"],
                    nf["dest_nome"],
                    nf["dest_uf"],
                    nf["qtd_itens"],
                    FmtRS(nf["total_atual_nf"]),
                    FmtRS(nf["total_vrbsn_receita_bruta"]),
                    FmtRS(nf["total_cbs_sn"]),
                    FmtRS(nf["total_ibs_sn"]),
                    FmtRS(nf["total_pend_susp_sn"]),
                    FmtRS(nf["total_tributos_sn"]),
                    FmtRS(nf["total_2027_sn_bruto"]),
                    FmtRS(nf["total_2027_sn_liquido"]),
                    nf["chave_nfe"]
                );
            }
            _gridResumoNFe.ResumeLayout();
        }

        private void AoSelecionarItem()
        {
            if (_gridItens.SelectedRows.Count == 0) return;
            string id = Convert.ToString(_gridItens.SelectedRows[0].Cells["chave_unica_item"].Value);
            Dictionary<string, object> it;
            if (!_mapaItensAtuais.TryGetValue(id, out it)) return;

            List<string> linhas = new List<string>();
            linhas.Add(string.Format("NF-e {0} (Série {1}) • Chave: {2} • Produto: cProd={3} | xProd={4} | Qtde XML={5} {6} x {7}",
                it["numero_nf"], it["serie"], it["chave_nfe"], it["c_prod"], it["x_prod"], it["q_com_xml"], it["u_com"], FmtRS(it["v_un_com_xml"])));
            linhas.Add(string.Format("Regime SN: {0} • Atividade cAtivSN {1} (Anexo {2} — {3}) • cClassTrib {4} (tpRBSN {5}: {6})",
                it["regime_sn_descricao"], it["cativ_sn"], it["anexo_sn"], it["atividade_sn_descricao"],
                it["cclasstrib_sn"], it["tp_rbsn"], it["tp_rbsn_descricao"]));
            linhas.Add("Memória Oficial NT 2026.005: " + Convert.ToString(it["memoria_calculo_sn"]));
            string av = Convert.ToString(it["avisos_sn"]);
            if (!string.IsNullOrEmpty(av)) linhas.Add("Avisos: " + av);

            _txtDetalheItem.Text = string.Join(Environment.NewLine, linhas.ToArray());
        }

        private void EnviarArquivosXml()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Selecione um ou mais arquivos .XML de NF-e/NFC-e (ou .ZIP)";
                dlg.Filter = "Arquivos XML e ZIP (*.xml;*.zip)|*.xml;*.zip|Todos os arquivos (*.*)|*.*";
                dlg.Multiselect = true;
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.FileNames.Length > 0)
                    ExecutarImportacaoAssincrona(dlg.FileNames);
            }
        }

        private void EnviarPastaXml()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Selecione a pasta contendo os arquivos .XML";
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedPath))
                    ExecutarImportacaoAssincrona(new string[] { dlg.SelectedPath });
            }
        }

        private void ExecutarImportacaoAssincrona(string[] caminhos)
        {
            ParametrosSimulacaoSN p = LerParametrosDaTela();
            if (p == null) return;
            _params = p;
            _repo.SalvarParametros(p);

            _btnEnviarXml.Enabled = false;
            _btnEnviarPasta.Enabled = false;
            _progressBar.Style = ProgressBarStyle.Marquee;
            _lblStatus.Text = "Processando arquivos XML com o motor oficial do Simples Nacional (NT 2026.005)...";

            Task.Run(delegate
            {
                try
                {
                    List<string> erros;
                    List<ItemXmlSN> xmls = XmlParserSN.ColetarFontesXml(caminhos, out erros);
                    List<Dictionary<string, object>> calcs = new List<Dictionary<string, object>>(xmls.Count);
                    for (int i = 0; i < xmls.Count; i++)
                        calcs.Add(_motor.ProcessarItem(xmls[i], p));

                    int novos = 0, atual = 0;
                    if (calcs.Count > 0)
                        _repo.SalvarLote(xmls, calcs, out novos, out atual);

                    BeginInvoke((Action)delegate
                    {
                        _btnEnviarXml.Enabled = true;
                        _btnEnviarPasta.Enabled = true;
                        _progressBar.Style = ProgressBarStyle.Blocks;
                        _progressBar.Value = 100;
                        AtualizarDadosNaTela();
                        string msg = string.Format("Concluído: {0} item(ns) novo(s) inserido(s), {1} atualizado(s) em '{2}'.",
                            novos, atual, Path.GetFileName(_repo.CaminhoDb));
                        _lblStatus.Text = msg;
                        if (erros.Count > 0)
                        {
                            int max = Math.Min(erros.Count, 10);
                            MessageBox.Show(this, msg + "\n\nAvisos:\n" + string.Join("\n", erros.GetRange(0, max).ToArray()), "Importação com Avisos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    });
                }
                catch (Exception ex)
                {
                    BeginInvoke((Action)delegate
                    {
                        _btnEnviarXml.Enabled = true;
                        _btnEnviarPasta.Enabled = true;
                        _progressBar.Style = ProgressBarStyle.Blocks;
                        _progressBar.Value = 0;
                        MessageBox.Show(this, ex.Message, "Erro ao Processar XML", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    });
                }
            });
        }

        private void SalvarERecalcularBanco()
        {
            ParametrosSimulacaoSN p = LerParametrosDaTela();
            if (p == null) return;
            _params = p;
            int qtd = _repo.RecalcularTudo(_motor, p);
            AtualizarDadosNaTela();
            _lblStatus.Text = string.Format("Parâmetros salvos e {0} item(ns) recalculado(s) (pCBSSN={1}% | pIBSSN={2}% | cAtivSN={3}).",
                qtd, ArredondamentoSN.FormatarPercentualBR(p.PCbsSn), ArredondamentoSN.FormatarPercentualBR(p.PIbsSn), p.CAtivSnPadrao);
        }

        private void ExportarXlsx()
        {
            var itens = _repo.ListarItens(_txtBuscaItens.Text);
            if (itens.Count == 0)
            {
                MessageBox.Show(this, "Não há itens no banco para exportar. Envie arquivos .XML primeiro.", "Banco Vazio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Exportar Planilha Simples Nacional (.xlsx)";
                dlg.Filter = "Planilha Excel (*.xlsx)|*.xlsx";
                dlg.FileName = "Banco_Simulacao_Simples_Nacional_RTC.xlsx";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ExportadorPlanilhaSN.ExportarXlsx(dlg.FileName, itens, _repo.ListarResumoPorNFe());
                        _lblStatus.Text = "Excel exportado: " + dlg.FileName;
                        if (MessageBox.Show(this, "Planilha Excel gerada com sucesso:\n\n" + dlg.FileName + "\n\nDeseja abrir o arquivo agora?",
                            "Exportação Concluída", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            Process.Start(dlg.FileName);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Erro ao salvar arquivo:\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ExportarCsv()
        {
            var itens = _repo.ListarItens(_txtBuscaItens.Text);
            if (itens.Count == 0) { MessageBox.Show(this, "Banco vazio.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "Arquivo CSV (*.csv)|*.csv";
                dlg.FileName = "Banco_Simulacao_Simples_Nacional_RTC.csv";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    ExportadorPlanilhaSN.ExportarCsv(dlg.FileName, itens);
                    MessageBox.Show(this, "CSV salvo em:\n" + dlg.FileName, "CSV Exportado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void TrocarBanco()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "Banco SQLite (*.db;*.sqlite)|*.db;*.sqlite";
                dlg.OverwritePrompt = false;
                dlg.FileName = Path.GetFileName(_repo.CaminhoDb);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _repo.Dispose();
                    _repo = new RepositorioSimplesNacionalDB(dlg.FileName);
                    _params = _repo.CarregarParametros();
                    PreencherCamposParametros();
                    _lblCaminhoDb.Text = "Banco SQLite: " + Path.GetFileName(dlg.FileName);
                    AtualizarDadosNaTela();
                }
            }
        }

        private void AbrirPastaBanco()
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(_repo.CaminhoDb));
            if (Directory.Exists(dir)) Process.Start("explorer.exe", dir);
        }

        private void ExcluirSelecionados()
        {
            if (_gridItens.SelectedRows.Count == 0) return;
            if (MessageBox.Show(this, string.Format("Deseja excluir {0} item(ns)?", _gridItens.SelectedRows.Count), "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                List<string> ids = new List<string>();
                foreach (DataGridViewRow r in _gridItens.SelectedRows)
                    ids.Add(Convert.ToString(r.Cells["chave_unica_item"].Value));
                _repo.ExcluirItens(ids);
                AtualizarDadosNaTela();
            }
        }

        private void LimparBanco()
        {
            if (MessageBox.Show(this, "Deseja apagar TODOS os registros deste banco SQLite?", "Limpar Banco", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                _repo.LimparTudo();
                AtualizarDadosNaTela();
                _txtDetalheItem.Text = "";
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_repo != null) _repo.Dispose();
            if (_motor != null) _motor.Dispose();
            base.OnFormClosed(e);
        }
    }

    internal static class ProgramSN
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--cli", StringComparison.OrdinalIgnoreCase))
            {
                return ExecutarCli(args);
            }

            if (args != null && args.Length > 0 && string.Equals(args[0], "--smoke-test-gui", StringComparison.OrdinalIgnoreCase))
            {
                string logFile = args.Length > 1 ? args[1] : "smoke_sn.log";
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (JanelaSimplesNacionalForm frm = new JanelaSimplesNacionalForm())
                    {
                        frm.Show();
                        Application.DoEvents();
                        File.WriteAllText(logFile, "SMOKE_SN_GUI_OK | Title=" + frm.Text);
                        frm.Close();
                    }
                    return 0;
                }
                catch (Exception exS)
                {
                    File.WriteAllText(logFile, "SMOKE_SN_ERR: " + exS.ToString());
                    return 3;
                }
            }

            try
            {
                try { SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs ev)
                {
                    MessageBox.Show("Erro inesperado:\n" + ev.Exception.Message, "Calculadora RTC - Simples Nacional", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };
                Application.Run(new JanelaSimplesNacionalForm());
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Falha ao iniciar:\n\n" + ex.ToString(), "Erro de Inicialização", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static int ExecutarCli(string[] args)
        {
            try
            {
                List<string> entradas = new List<string>();
                string dbPath = RepositorioSimplesNacionalDB.CaminhoPadrao();
                string xlsxPath = "";
                ParametrosSimulacaoSN p = new ParametrosSimulacaoSN();

                for (int i = 1; i < args.Length; i++)
                {
                    string a = args[i];
                    int iv;
                    if (a == "--db" && i + 1 < args.Length) dbPath = args[++i];
                    else if (a == "--xlsx" && i + 1 < args.Length) xlsxPath = args[++i];
                    else if (a == "--data" && i + 1 < args.Length) p.DataFatoGerador = args[++i];
                    else if (a == "--crt" && i + 1 < args.Length && int.TryParse(args[++i], out iv)) p.Crt = iv;
                    else if (a == "--tp-regime" && i + 1 < args.Length && int.TryParse(args[++i], out iv)) p.TpRegimeIbsCbs = iv;
                    else if (a == "--ente-gov" && i + 1 < args.Length && int.TryParse(args[++i], out iv)) p.TpEnteGov = iv;
                    else if (a == "--cativ" && i + 1 < args.Length) p.CAtivSnPadrao = args[++i].PadLeft(2, '0');
                    else if (a == "--pcbs" && i + 1 < args.Length) p.PCbsSn = ArredondamentoSN.ToDecimal(args[++i], 2.75m);
                    else if (a == "--pibs" && i + 1 < args.Length) p.PIbsSn = ArredondamentoSN.ToDecimal(args[++i], 1.25m);
                    else if (a == "--cclasstrib" && i + 1 < args.Length) { p.CClassTribPadrao = args[++i].PadLeft(6, '0'); p.UsarCClassTribDoXml = false; }
                    else entradas.Add(a);
                }

                if (entradas.Count == 0) return 2;

                using (MotorSimplesNacionalRTC motor = new MotorSimplesNacionalRTC())
                using (RepositorioSimplesNacionalDB repo = new RepositorioSimplesNacionalDB(dbPath))
                {
                    List<string> erros;
                    List<ItemXmlSN> xmls = XmlParserSN.ColetarFontesXml(entradas, out erros);
                    List<Dictionary<string, object>> calcs = new List<Dictionary<string, object>>(xmls.Count);
                    foreach (var it in xmls) calcs.Add(motor.ProcessarItem(it, p));
                    int novos, atual;
                    repo.SalvarLote(xmls, calcs, out novos, out atual);
                    repo.SalvarParametros(p);
                    if (!string.IsNullOrEmpty(xlsxPath))
                        ExportadorPlanilhaSN.ExportarXlsx(xlsxPath, repo.ListarItens(""), repo.ListarResumoPorNFe());
                }
                return 0;
            }
            catch (Exception ex)
            {
                try { Console.Error.WriteLine(ex.ToString()); } catch { }
                return 1;
            }
        }
    }
}
