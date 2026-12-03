using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Text;
using System.Web.Script.Serialization;

namespace CalculadoraRTC
{
    public sealed class RepositorioSimplesNacionalDB : IDisposable
    {
        public SqliteDb Db { get; private set; }
        public string CaminhoDb { get { return Db.Caminho; } }

        private static readonly string[] Colunas = new string[]
        {
            "chave_unica_item", "data_hora_processamento", "arquivo_origem", "chave_nfe",
            "modelo", "serie", "numero_nf", "data_emissao", "natureza_operacao",
            "emit_cnpj_cpf", "emit_nome", "emit_uf", "emit_crt_xml",
            "dest_cnpj_cpf", "dest_nome", "dest_uf", "dest_municipio",
            "n_item", "c_prod", "x_prod", "inf_ad_prod", "ncm", "ncm_descricao_rfb",
            "cfop", "u_com", "q_com_xml", "v_un_com_xml",
            "data_simulacao_sn", "regime_sn_codigo", "regime_sn_descricao",
            "cativ_sn", "anexo_sn", "atividade_sn_descricao",
            "cclasstrib_sn", "cclasstrib_descricao", "tp_rbsn", "tp_rbsn_descricao",
            "fator_receita_sn", "estado_item_sn", "avisos_sn", "memoria_calculo_sn",
            "item_codigo_sim", "cst_icms_sim",
            "atual_preco_liquido", "atual_qtde", "atual_preco_bruto",
            "atual_aliq_icms", "atual_vl_icms", "atual_aliq_ipi", "atual_vl_ipi",
            "atual_aliq_pis", "atual_vl_pis", "atual_aliq_cofins", "atual_vl_cofins",
            "atual_preco_total_liq", "atual_valor_total_nf_item",
            "sn_vrbsn_item", "sn_vbc", "sn_qtde",
            "sn_p_cbs_frac", "sn_v_cbs", "sn_v_cbs_pend_susp",
            "sn_p_ibs_frac", "sn_v_ibs", "sn_v_ibs_pend_susp",
            "sn_v_pend_susp_total", "sn_total_item_tributos", "sn_preco_total_bruto",
            "sn_liq_preco_liquido", "sn_liq_vbc", "sn_liq_qtde", "sn_liq_vl_ipi",
            "sn_liq_p_cbs_frac", "sn_liq_v_cbs", "sn_liq_p_ibs_frac", "sn_liq_v_ibs", "sn_liq_preco_total",
            "variacao_liq_vs_atual_rs", "variacao_liq_vs_atual_pct",
            "payload_xml_json"
        };

        public static string CaminhoPadrao()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "banco_simples_nacional.db");
        }

        public RepositorioSimplesNacionalDB(string caminho)
        {
            string arq = string.IsNullOrWhiteSpace(caminho) ? CaminhoPadrao() : caminho;
            string dir = Path.GetDirectoryName(Path.GetFullPath(arq));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            Db = new SqliteDb(arq, false);
            InicializarSchema();
        }

        private void InicializarSchema()
        {
            Db.ExecuteNonQuery(@"
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;

                CREATE TABLE IF NOT EXISTS configuracoes_sn (
                    chave TEXT PRIMARY KEY,
                    valor TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS itens_simples_nacional (
                    chave_unica_item TEXT PRIMARY KEY,
                    data_hora_processamento TEXT NOT NULL,
                    arquivo_origem TEXT,
                    chave_nfe TEXT,
                    modelo INTEGER,
                    serie TEXT,
                    numero_nf TEXT,
                    data_emissao TEXT,
                    natureza_operacao TEXT,
                    emit_cnpj_cpf TEXT,
                    emit_nome TEXT,
                    emit_uf TEXT,
                    emit_crt_xml INTEGER,
                    dest_cnpj_cpf TEXT,
                    dest_nome TEXT,
                    dest_uf TEXT,
                    dest_municipio TEXT,
                    n_item INTEGER,
                    c_prod TEXT,
                    x_prod TEXT,
                    inf_ad_prod TEXT,
                    ncm TEXT,
                    ncm_descricao_rfb TEXT,
                    cfop TEXT,
                    u_com TEXT,
                    q_com_xml REAL,
                    v_un_com_xml REAL,
                    data_simulacao_sn TEXT,
                    regime_sn_codigo TEXT,
                    regime_sn_descricao TEXT,
                    cativ_sn TEXT,
                    anexo_sn TEXT,
                    atividade_sn_descricao TEXT,
                    cclasstrib_sn TEXT,
                    cclasstrib_descricao TEXT,
                    tp_rbsn INTEGER,
                    tp_rbsn_descricao TEXT,
                    fator_receita_sn REAL,
                    estado_item_sn TEXT,
                    avisos_sn TEXT,
                    memoria_calculo_sn TEXT,
                    item_codigo_sim TEXT,
                    cst_icms_sim TEXT,
                    atual_preco_liquido REAL,
                    atual_qtde REAL,
                    atual_preco_bruto REAL,
                    atual_aliq_icms REAL,
                    atual_vl_icms REAL,
                    atual_aliq_ipi REAL,
                    atual_vl_ipi REAL,
                    atual_aliq_pis REAL,
                    atual_vl_pis REAL,
                    atual_aliq_cofins REAL,
                    atual_vl_cofins REAL,
                    atual_preco_total_liq REAL,
                    atual_valor_total_nf_item REAL,
                    sn_vrbsn_item REAL,
                    sn_vbc REAL,
                    sn_qtde REAL,
                    sn_p_cbs_frac REAL,
                    sn_v_cbs REAL,
                    sn_v_cbs_pend_susp REAL,
                    sn_p_ibs_frac REAL,
                    sn_v_ibs REAL,
                    sn_v_ibs_pend_susp REAL,
                    sn_v_pend_susp_total REAL,
                    sn_total_item_tributos REAL,
                    sn_preco_total_bruto REAL,
                    sn_liq_preco_liquido REAL,
                    sn_liq_vbc REAL,
                    sn_liq_qtde REAL,
                    sn_liq_vl_ipi REAL,
                    sn_liq_p_cbs_frac REAL,
                    sn_liq_v_cbs REAL,
                    sn_liq_p_ibs_frac REAL,
                    sn_liq_v_ibs REAL,
                    sn_liq_preco_total REAL,
                    variacao_liq_vs_atual_rs REAL,
                    variacao_liq_vs_atual_pct REAL,
                    payload_xml_json TEXT NOT NULL
                );

                CREATE INDEX IF NOT EXISTS idx_sn_chave_nfe ON itens_simples_nacional(chave_nfe);
                CREATE INDEX IF NOT EXISTS idx_sn_numero_nf ON itens_simples_nacional(numero_nf);

                CREATE VIEW IF NOT EXISTS vw_resumo_sn_por_nfe AS
                SELECT
                    chave_nfe, numero_nf, serie, data_emissao,
                    emit_cnpj_cpf, emit_nome, emit_uf,
                    dest_cnpj_cpf, dest_nome, dest_uf,
                    COUNT(*) AS qtd_itens,
                    ROUND(SUM(atual_valor_total_nf_item), 2) AS total_atual_nf,
                    ROUND(SUM(sn_vrbsn_item), 2) AS total_vrbsn_receita_bruta,
                    ROUND(SUM(atual_preco_liquido), 2) AS total_preco_liquido_base,
                    ROUND(SUM(sn_v_cbs), 2) AS total_cbs_sn,
                    ROUND(SUM(sn_v_ibs), 2) AS total_ibs_sn,
                    ROUND(SUM(sn_v_pend_susp_total), 2) AS total_pend_susp_sn,
                    ROUND(SUM(sn_total_item_tributos), 2) AS total_tributos_sn,
                    ROUND(SUM(sn_preco_total_bruto), 2) AS total_2027_sn_bruto,
                    ROUND(SUM(sn_liq_preco_total), 2) AS total_2027_sn_liquido,
                    ROUND(SUM(variacao_liq_vs_atual_rs), 2) AS diferenca_liq_vs_atual_rs
                FROM itens_simples_nacional
                GROUP BY chave_nfe, numero_nf, serie, data_emissao, emit_cnpj_cpf, emit_nome, emit_uf, dest_cnpj_cpf, dest_nome, dest_uf;
            ");
        }

        public void SalvarParametros(ParametrosSimulacaoSN p)
        {
            Db.ExecuteNonQuery("BEGIN;");
            try
            {
                SetCfg("data_fato_gerador", p.DataFatoGerador);
                SetCfg("crt", p.Crt.ToString(CultureInfo.InvariantCulture));
                SetCfg("tp_regime_ibscbs", p.TpRegimeIbsCbs.HasValue ? p.TpRegimeIbsCbs.Value.ToString(CultureInfo.InvariantCulture) : "");
                SetCfg("tp_ente_gov", p.TpEnteGov.HasValue ? p.TpEnteGov.Value.ToString(CultureInfo.InvariantCulture) : "");
                SetCfg("cativ_sn_padrao", p.CAtivSnPadrao);
                SetCfg("cclasstrib_padrao", p.CClassTribPadrao);
                SetCfg("p_cbs_sn", p.PCbsSn.ToString(CultureInfo.InvariantCulture));
                SetCfg("p_ibs_sn", p.PIbsSn.ToString(CultureInfo.InvariantCulture));
                SetCfg("usar_cclasstrib_xml", p.UsarCClassTribDoXml ? "1" : "0");
                SetCfg("detectar_crt_xml", p.DetectarCrtDoXml ? "1" : "0");
                Db.ExecuteNonQuery("COMMIT;");
            }
            catch { Db.ExecuteNonQuery("ROLLBACK;"); throw; }
        }

        private void SetCfg(string k, string v)
        {
            Db.ExecuteParameterized("INSERT OR REPLACE INTO configuracoes_sn (chave, valor) VALUES (?, ?)", k, v ?? "");
        }

        public ParametrosSimulacaoSN CarregarParametros()
        {
            ParametrosSimulacaoSN p = new ParametrosSimulacaoSN();
            foreach (var r in Db.Query("SELECT chave, valor FROM configuracoes_sn", null))
            {
                string k = Convert.ToString(r["chave"]);
                string v = Convert.ToString(r["valor"]);
                int iv;
                if (k == "data_fato_gerador") p.DataFatoGerador = v;
                else if (k == "crt" && int.TryParse(v, out iv)) p.Crt = iv;
                else if (k == "tp_regime_ibscbs") p.TpRegimeIbsCbs = int.TryParse(v, out iv) ? (int?)iv : null;
                else if (k == "tp_ente_gov") p.TpEnteGov = int.TryParse(v, out iv) ? (int?)iv : null;
                else if (k == "cativ_sn_padrao") p.CAtivSnPadrao = v;
                else if (k == "cclasstrib_padrao") p.CClassTribPadrao = v;
                else if (k == "p_cbs_sn") p.PCbsSn = ArredondamentoSN.ToDecimal(v, 2.75m);
                else if (k == "p_ibs_sn") p.PIbsSn = ArredondamentoSN.ToDecimal(v, 1.25m);
                else if (k == "usar_cclasstrib_xml") p.UsarCClassTribDoXml = (v == "1");
                else if (k == "detectar_crt_xml") p.DetectarCrtDoXml = (v == "1");
            }
            return p;
        }

        public void SalvarLote(IList<ItemXmlSN> itensXml, IList<Dictionary<string, object>> calculados, out int novos, out int atualizados)
        {
            novos = 0; atualizados = 0;
            HashSet<string> existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in Db.Query("SELECT chave_unica_item FROM itens_simples_nacional", null))
                existentes.Add(Convert.ToString(r["chave_unica_item"]));

            StringBuilder ph = new StringBuilder();
            for (int i = 0; i < Colunas.Length; i++) { if (i > 0) ph.Append(", "); ph.Append("?"); }
            string sql = string.Format("INSERT OR REPLACE INTO itens_simples_nacional ({0}) VALUES ({1})", string.Join(", ", Colunas), ph.ToString());

            JavaScriptSerializer js = new JavaScriptSerializer();
            string agora = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            Db.ExecuteNonQuery("BEGIN;");
            try
            {
                for (int i = 0; i < calculados.Count; i++)
                {
                    var reg = calculados[i];
                    string ch = Convert.ToString(reg["chave_unica_item"]);
                    if (existentes.Contains(ch)) atualizados++;
                    else { novos++; existentes.Add(ch); }

                    string payload = js.Serialize(itensXml[i]);
                    object[] args = new object[Colunas.Length];
                    for (int c = 0; c < Colunas.Length; c++)
                    {
                        string col = Colunas[c];
                        if (col == "data_hora_processamento") args[c] = agora;
                        else if (col == "payload_xml_json") args[c] = payload;
                        else args[c] = reg.ContainsKey(col) ? reg[col] : null;
                    }
                    Db.ExecuteParameterized(sql, args);
                }
                Db.ExecuteNonQuery("COMMIT;");
            }
            catch { Db.ExecuteNonQuery("ROLLBACK;"); throw; }
        }

        public int RecalcularTudo(MotorSimplesNacionalRTC motor, ParametrosSimulacaoSN p)
        {
            var rows = Db.Query("SELECT payload_xml_json FROM itens_simples_nacional ORDER BY data_emissao, numero_nf, n_item", null);
            if (rows.Count == 0) { SalvarParametros(p); return 0; }
            JavaScriptSerializer js = new JavaScriptSerializer();
            List<ItemXmlSN> xmls = new List<ItemXmlSN>(rows.Count);
            List<Dictionary<string, object>> calcs = new List<Dictionary<string, object>>(rows.Count);
            foreach (var r in rows)
            {
                ItemXmlSN it = js.Deserialize<ItemXmlSN>(Convert.ToString(r["payload_xml_json"]));
                xmls.Add(it);
                calcs.Add(motor.ProcessarItem(it, p));
            }
            int n, a;
            SalvarLote(xmls, calcs, out n, out a);
            SalvarParametros(p);
            return calcs.Count;
        }

        public List<Dictionary<string, object>> ListarItens(string busca)
        {
            if (string.IsNullOrWhiteSpace(busca))
                return Db.Query("SELECT * FROM itens_simples_nacional ORDER BY data_emissao DESC, CAST(numero_nf AS INTEGER) DESC, n_item ASC", null);
            string lk = "%" + busca.Trim() + "%";
            return Db.Query(@"
                SELECT * FROM itens_simples_nacional
                WHERE numero_nf LIKE ? OR chave_nfe LIKE ? OR emit_nome LIKE ? OR emit_cnpj_cpf LIKE ?
                   OR dest_nome LIKE ? OR dest_cnpj_cpf LIKE ? OR c_prod LIKE ? OR x_prod LIKE ?
                   OR ncm LIKE ? OR cclasstrib_sn LIKE ? OR cativ_sn LIKE ? OR inf_ad_prod LIKE ?
                ORDER BY data_emissao DESC, CAST(numero_nf AS INTEGER) DESC, n_item ASC",
                null, lk, lk, lk, lk, lk, lk, lk, lk, lk, lk, lk);
        }

        public List<Dictionary<string, object>> ListarResumoPorNFe()
        {
            return Db.Query("SELECT * FROM vw_resumo_sn_por_nfe ORDER BY data_emissao DESC, CAST(numero_nf AS INTEGER) DESC", null);
        }

        public Dictionary<string, object> ObterTotaisGerais()
        {
            return Db.QueryFirstOrDefault(@"
                SELECT
                    COUNT(*) AS total_itens,
                    COUNT(DISTINCT chave_nfe) AS total_notas,
                    COALESCE(SUM(atual_valor_total_nf_item), 0.0) AS soma_atual_nf,
                    COALESCE(SUM(sn_vrbsn_item), 0.0) AS soma_vrbsn,
                    COALESCE(SUM(sn_total_item_tributos), 0.0) AS soma_tributos_sn,
                    COALESCE(SUM(sn_preco_total_bruto), 0.0) AS soma_sn_bruto,
                    COALESCE(SUM(sn_liq_preco_total), 0.0) AS soma_sn_liquido
                FROM itens_simples_nacional", null);
        }

        public void ExcluirItens(IList<string> chaves)
        {
            if (chaves == null || chaves.Count == 0) return;
            Db.ExecuteNonQuery("BEGIN;");
            try
            {
                foreach (string ch in chaves)
                    Db.ExecuteParameterized("DELETE FROM itens_simples_nacional WHERE chave_unica_item = ?", ch);
                Db.ExecuteNonQuery("COMMIT;");
            }
            catch { Db.ExecuteNonQuery("ROLLBACK;"); throw; }
        }

        public void LimparTudo()
        {
            Db.ExecuteNonQuery("DELETE FROM itens_simples_nacional;");
        }

        public void Dispose()
        {
            if (Db != null) { Db.Dispose(); Db = null; }
        }
    }

    public static class ExportadorPlanilhaSN
    {
        public static string ColLetter(int col1)
        {
            string r = "";
            int n = col1;
            while (n > 0) { int rem = (n - 1) % 26; r = (char)('A' + rem) + r; n = (n - 1) / 26; }
            return r;
        }

        private static string Esc(object v) { return v == null ? "" : (SecurityElement.Escape(Convert.ToString(v, CultureInfo.InvariantCulture)) ?? ""); }
        private static string NumInv(object v) { return ArredondamentoSN.ToDecimal(v, 0m).ToString(CultureInfo.InvariantCulture); }

        private static void CellStr(StringBuilder sb, int r, int c, string val, int s)
        {
            sb.AppendFormat("<c r=\"{0}{1}\" s=\"{2}\" t=\"inlineStr\"><is><t>{3}</t></is></c>", ColLetter(c), r, s, Esc(val));
        }

        private static void CellNum(StringBuilder sb, int r, int c, object val, int s)
        {
            sb.AppendFormat("<c r=\"{0}{1}\" s=\"{2}\"><v>{3}</v></c>", ColLetter(c), r, s, NumInv(val));
        }

        private static void CellFormula(StringBuilder sb, int r, int c, string f, object cached, int s)
        {
            sb.AppendFormat("<c r=\"{0}{1}\" s=\"{2}\"><f>{3}</f><v>{4}</v></c>", ColLetter(c), r, s, Esc(f), NumInv(cached));
        }

        public static void ExportarXlsx(string caminho, List<Dictionary<string, object>> itens, List<Dictionary<string, object>> resumos)
        {
            if (File.Exists(caminho)) File.Delete(caminho);
            using (FileStream fs = File.Create(caminho))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                WriteEntry(zip, "[Content_Types].xml", @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">
  <Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>
  <Default Extension=""xml"" ContentType=""application/xml""/>
  <Override PartName=""/xl/workbook.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml""/>
  <Override PartName=""/xl/styles.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml""/>
  <Override PartName=""/xl/worksheets/sheet1.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
  <Override PartName=""/xl/worksheets/sheet2.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
  <Override PartName=""/xl/worksheets/sheet3.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
</Types>");
                WriteEntry(zip, "_rels/.rels", @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""xl/workbook.xml""/>
</Relationships>");
                WriteEntry(zip, "xl/workbook.xml", @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships"">
  <sheets>
    <sheet name=""Sim. RT - Simples Nacional"" sheetId=""1"" r:id=""rId1""/>
    <sheet name=""Banco de Dados Consolidado"" sheetId=""2"" r:id=""rId2""/>
    <sheet name=""Resumo por NF-e"" sheetId=""3"" r:id=""rId3""/>
  </sheets>
</workbook>");
                WriteEntry(zip, "xl/_rels/workbook.xml.rels", @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet1.xml""/>
  <Relationship Id=""rId2"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet2.xml""/>
  <Relationship Id=""rId3"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet3.xml""/>
  <Relationship Id=""rId4"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"" Target=""styles.xml""/>
</Relationships>");
                WriteEntry(zip, "xl/styles.xml", GerarStyles());
                WriteEntry(zip, "xl/worksheets/sheet1.xml", GerarSheetSimSN(itens));
                WriteEntry(zip, "xl/worksheets/sheet2.xml", GerarSheetConsolidadoSN(itens));
                WriteEntry(zip, "xl/worksheets/sheet3.xml", GerarSheetResumoSN(resumos));
            }
        }

        private static void WriteEntry(ZipArchive zip, string path, string xml)
        {
            ZipArchiveEntry e = zip.CreateEntry(path, CompressionLevel.Optimal);
            using (StreamWriter sw = new StreamWriter(e.Open(), new UTF8Encoding(false))) sw.Write(xml);
        }

        private static string GerarStyles()
        {
            return @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<styleSheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">
  <numFmts count=""3"">
    <numFmt numFmtId=""164"" formatCode=""&quot;R$&quot;\ #,##0.00;\-&quot;R$&quot;\ #,##0.00;&quot;R$&quot;\ &quot;-&quot;&quot;"" />
    <numFmt numFmtId=""165"" formatCode=""0.00%"" />
    <numFmt numFmtId=""166"" formatCode=""0.0000%"" />
  </numFmts>
  <fonts count=""4"">
    <font><sz val=""10""/><name val=""Segoe UI""/><color rgb=""FF111827""/></font>
    <font><b/><sz val=""11""/><name val=""Segoe UI""/><color rgb=""FFFFFFFF""/></font>
    <font><b/><sz val=""10""/><name val=""Segoe UI""/><color rgb=""FF111827""/></font>
    <font><b/><sz val=""10""/><name val=""Segoe UI""/><color rgb=""FF0F2942""/></font>
  </fonts>
  <fills count=""9"">
    <fill><patternFill patternType=""none""/></fill>
    <fill><patternFill patternType=""gray125""/></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FF1E3A5F""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FF065F46""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FF3B2F63""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FFD9E6F2""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FFD1FAE5""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FFE2D9F3""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FFEEF2F6""/></patternFill></fill>
  </fills>
  <borders count=""3"">
    <border><left/><right/><top/><bottom/><diagonal/></border>
    <border>
      <left style=""thin""><color rgb=""FFD0D7DE""/></left><right style=""thin""><color rgb=""FFD0D7DE""/></right>
      <top style=""thin""><color rgb=""FFD0D7DE""/></top><bottom style=""thin""><color rgb=""FFD0D7DE""/></bottom><diagonal/>
    </border>
    <border>
      <left style=""thin""><color rgb=""FFD0D7DE""/></left><right style=""thin""><color rgb=""FFD0D7DE""/></right>
      <top style=""medium""><color rgb=""FF1F2937""/></top><bottom style=""double""><color rgb=""FF1F2937""/></bottom><diagonal/>
    </border>
  </borders>
  <cellStyleXfs count=""1""><xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0""/></cellStyleXfs>
  <cellXfs count=""14"">
    <xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0""/>
    <xf numFmtId=""0"" fontId=""1"" fillId=""2"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""1"" fillId=""3"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""1"" fillId=""4"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""2"" fillId=""5"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center"" wrapText=""1""/></xf>
    <xf numFmtId=""0"" fontId=""2"" fillId=""6"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center"" wrapText=""1""/></xf>
    <xf numFmtId=""0"" fontId=""2"" fillId=""7"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center"" wrapText=""1""/></xf>
    <xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""164"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyBorder=""1""/>
    <xf numFmtId=""165"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyBorder=""1""/>
    <xf numFmtId=""166"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyBorder=""1""/>
    <xf numFmtId=""164"" fontId=""3"" fillId=""8"" borderId=""2"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyFill=""1"" applyBorder=""1""/>
    <xf numFmtId=""0"" fontId=""3"" fillId=""8"" borderId=""2"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1""/>
  </cellXfs>
</styleSheet>";
        }

        private static string GerarSheetSimSN(List<Dictionary<string, object>> itens)
        {
            StringBuilder sb = new StringBuilder(65536);
            sb.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<worksheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">
  <sheetViews><sheetView workbookViewId=""0""><pane xSplit=""3"" ySplit=""2"" topLeftCell=""D3"" activePane=""bottomRight"" state=""frozen""/></sheetView></sheetViews>
  <cols>
    <col min=""1"" max=""1"" width=""20"" customWidth=""1""/>
    <col min=""2"" max=""3"" width=""12"" customWidth=""1""/>
    <col min=""4"" max=""15"" width=""15.5"" customWidth=""1""/>
    <col min=""16"" max=""16"" width=""3"" customWidth=""1""/>
    <col min=""17"" max=""28"" width=""16"" customWidth=""1""/>
    <col min=""29"" max=""29"" width=""3"" customWidth=""1""/>
    <col min=""30"" max=""38"" width=""16"" customWidth=""1""/>
  </cols>
  <sheetData>");

            sb.Append(@"<row r=""1"" ht=""26"" customHeight=""1"">");
            CellStr(sb, 1, 1, "REGIME ATUAL (XML)", 1);
            for (int c = 2; c <= 15; c++) CellStr(sb, 1, c, "", 1);
            CellStr(sb, 1, 17, "REGIME 2027 - SIMPLES NACIONAL OFICIAL (NT 2026.005 - RECEITA BRUTA)", 2);
            for (int c = 18; c <= 28; c++) CellStr(sb, 1, c, "", 2);
            CellStr(sb, 1, 30, "REGIME 2027 - SIMPLES NACIONAL - PREÇO LÍQUIDO", 3);
            for (int c = 31; c <= 38; c++) CellStr(sb, 1, c, "", 3);
            sb.Append("</row>");

            string[] h1 = { "Item", "NCM", "CST/CSOSN", "Preço Líquido", "Qtde", "Preço Bruto", "Aliq. ICMS", "VL ICMS", "Aliq. IPI", "VL IPI", "Aliq. PIS", "VL Pis", "Aliq. Cofins", "Vl Cofins", "Preço Total" };
            string[] h2 = { "Receita Bruta (vRBSN)", "Base SN (vBC)", "cAtivSN", "Anexo", "tpRBSN", "Aliq. pCBSSN", "vCBSSN (CBS)", "Aliq. pIBSSN", "vIBSSN (IBS)", "Pend./Susp.", "Total Trib. SN", "Preço Total SN" };
            string[] h3 = { "Preço Líquido", "Qtde", "VL IPI", "Aliq. pCBSSN", "vCBSSN", "Aliq. pIBSSN", "vIBSSN", "Preço Total Líquido", "Dif. vs NF Atual" };

            sb.Append(@"<row r=""2"" ht=""24"" customHeight=""1"">");
            for (int i = 0; i < h1.Length; i++) CellStr(sb, 2, i + 1, h1[i], 4);
            for (int i = 0; i < h2.Length; i++) CellStr(sb, 2, i + 17, h2[i], 5);
            for (int i = 0; i < h3.Length; i++) CellStr(sb, 2, i + 30, h3[i], 6);
            sb.Append("</row>");

            for (int i = 0; i < itens.Count; i++)
            {
                var it = itens[i];
                int r = i + 3;
                sb.AppendFormat(@"<row r=""{0}"">", r);

                // Bloco 1 (A..O)
                CellStr(sb, r, 1, Convert.ToString(it["item_codigo_sim"]), 7);
                CellStr(sb, r, 2, Convert.ToString(it["ncm"]), 8);
                CellStr(sb, r, 3, Convert.ToString(it["cst_icms_sim"]), 8);
                CellNum(sb, r, 4, it["atual_preco_liquido"], 9);
                CellNum(sb, r, 5, it["atual_qtde"], 8);
                CellNum(sb, r, 6, it["atual_preco_bruto"], 9);
                CellNum(sb, r, 7, it["atual_aliq_icms"], 10);
                CellNum(sb, r, 8, it["atual_vl_icms"], 9);
                CellNum(sb, r, 9, it["atual_aliq_ipi"], 10);
                CellNum(sb, r, 10, it["atual_vl_ipi"], 9);
                CellNum(sb, r, 11, it["atual_aliq_pis"], 10);
                CellNum(sb, r, 12, it["atual_vl_pis"], 9);
                CellNum(sb, r, 13, it["atual_aliq_cofins"], 10);
                CellNum(sb, r, 14, it["atual_vl_cofins"], 9);
                CellFormula(sb, r, 15, string.Format("ROUND((D{0}+J{0})*E{0},2)", r), it["atual_preco_total_liq"], 9);

                // Bloco 2: Simples Nacional Oficial NT 2026.005 (Q..AB = 17..28)
                CellNum(sb, r, 17, it["sn_vrbsn_item"], 9);
                CellNum(sb, r, 18, it["sn_vbc"], 9);
                CellStr(sb, r, 19, Convert.ToString(it["cativ_sn"]), 8);
                CellStr(sb, r, 20, Convert.ToString(it["anexo_sn"]), 8);
                CellNum(sb, r, 21, it["tp_rbsn"], 8);
                CellNum(sb, r, 22, it["sn_p_cbs_frac"], 11);
                CellNum(sb, r, 23, it["sn_v_cbs"], 9);
                CellNum(sb, r, 24, it["sn_p_ibs_frac"], 11);
                CellNum(sb, r, 25, it["sn_v_ibs"], 9);
                CellNum(sb, r, 26, it["sn_v_pend_susp_total"], 9);
                CellFormula(sb, r, 27, string.Format("ROUND(W{0}+Y{0},2)", r), it["sn_total_item_tributos"], 9);
                CellFormula(sb, r, 28, string.Format("ROUND(Q{0}+J{0}+AA{0},2)", r), it["sn_preco_total_bruto"], 9);

                // Bloco 3: Simples Nacional Preço Líquido (AD..AL = 30..38)
                CellFormula(sb, r, 30, string.Format("D{0}", r), it["sn_liq_preco_liquido"], 9);
                CellNum(sb, r, 31, it["sn_liq_qtde"], 8);
                CellNum(sb, r, 32, it["sn_liq_vl_ipi"], 9);
                CellNum(sb, r, 33, it["sn_liq_p_cbs_frac"], 11);
                CellNum(sb, r, 34, it["sn_liq_v_cbs"], 9);
                CellNum(sb, r, 35, it["sn_liq_p_ibs_frac"], 11);
                CellNum(sb, r, 36, it["sn_liq_v_ibs"], 9);
                CellFormula(sb, r, 37, string.Format("ROUND(AD{0}+AF{0}+AH{0}+AJ{0},2)", r), it["sn_liq_preco_total"], 9);
                CellFormula(sb, r, 38, string.Format("ROUND(AK{0}-F{0},2)", r), it["variacao_liq_vs_atual_rs"], 9);

                sb.Append("</row>");
            }

            if (itens.Count > 0)
            {
                int rFim = itens.Count + 2;
                int rTot = rFim + 1;
                int[] colsMoeda = { 4, 6, 8, 10, 12, 14, 15, 17, 18, 23, 25, 26, 27, 28, 30, 32, 34, 36, 37, 38 };
                HashSet<int> setM = new HashSet<int>(colsMoeda);
                sb.AppendFormat(@"<row r=""{0}"">", rTot);
                CellStr(sb, rTot, 1, "TOTAL GERAL", 13);
                for (int c = 2; c <= 38; c++)
                {
                    if (c == 16 || c == 29) continue;
                    if (setM.Contains(c))
                    {
                        string cl = ColLetter(c);
                        CellFormula(sb, rTot, c, string.Format("SUM({0}3:{0}{1})", cl, rFim), 0m, 12);
                    }
                    else CellStr(sb, rTot, c, "", 13);
                }
                sb.Append("</row>");
            }

            sb.Append(@"  </sheetData>
  <mergeCells count=""3"">
    <mergeCell ref=""A1:O1""/>
    <mergeCell ref=""Q1:AB1""/>
    <mergeCell ref=""AD1:AL1""/>
  </mergeCells>
</worksheet>");
            return sb.ToString();
        }

        private sealed class CDef
        {
            public string T; public string K; public string Tp;
            public CDef(string t, string k, string tp) { T = t; K = k; Tp = tp; }
        }

        private static string GerarSheetConsolidadoSN(List<Dictionary<string, object>> itens)
        {
            CDef[] cols = new CDef[]
            {
                new CDef("Número NF", "numero_nf", "txt"),
                new CDef("Série", "serie", "txt"),
                new CDef("Data Emissão", "data_emissao", "txt"),
                new CDef("Chave NF-e", "chave_nfe", "txt"),
                new CDef("CNPJ/CPF Emitente", "emit_cnpj_cpf", "txt"),
                new CDef("Emitente", "emit_nome", "txt"),
                new CDef("UF Emit.", "emit_uf", "txt"),
                new CDef("CRT XML", "emit_crt_xml", "num"),
                new CDef("CNPJ/CPF Destinatário", "dest_cnpj_cpf", "txt"),
                new CDef("Destinatário", "dest_nome", "txt"),
                new CDef("UF Dest.", "dest_uf", "txt"),
                new CDef("Nº Item", "n_item", "num"),
                new CDef("Cód. Produto (cProd)", "c_prod", "txt"),
                new CDef("Item / Descrição (xProd)", "x_prod", "txt"),
                new CDef("NCM", "ncm", "txt"),
                new CDef("Descrição NCM (RFB)", "ncm_descricao_rfb", "txt"),
                new CDef("Qtde XML", "q_com_xml", "num"),
                new CDef("Vl. Unitário XML", "v_un_com_xml", "moeda"),
                new CDef("Regime SN Aplicado", "regime_sn_codigo", "txt"),
                new CDef("cAtivSN", "cativ_sn", "txt"),
                new CDef("Anexo SN", "anexo_sn", "txt"),
                new CDef("cClassTrib", "cclasstrib_sn", "txt"),
                new CDef("tpRBSN", "tp_rbsn", "num"),
                new CDef("Descrição tpRBSN", "tp_rbsn_descricao", "txt"),
                new CDef("Preço Bruto Atual", "atual_preco_bruto", "moeda"),
                new CDef("Preço Líquido Base", "atual_preco_liquido", "moeda"),
                new CDef("Receita Bruta SN (vRBSNitem)", "sn_vrbsn_item", "moeda"),
                new CDef("Base Cálculo SN (vBC)", "sn_vbc", "moeda"),
                new CDef("Aliq. pCBSSN", "sn_p_cbs_frac", "pct4"),
                new CDef("vCBSSN Devido", "sn_v_cbs", "moeda"),
                new CDef("Aliq. pIBSSN", "sn_p_ibs_frac", "pct4"),
                new CDef("vIBSSN Devido", "sn_v_ibs", "moeda"),
                new CDef("vPend/Susp Total", "sn_v_pend_susp_total", "moeda"),
                new CDef("Total Tributos SN (CBS+IBS)", "sn_total_item_tributos", "moeda"),
                new CDef("2027 Preço Total SN (Receita Bruta)", "sn_preco_total_bruto", "moeda"),
                new CDef("2027 Preço Total SN (Líquido)", "sn_liq_preco_total", "moeda"),
                new CDef("Diferença Líquido vs Atual (R$)", "variacao_liq_vs_atual_rs", "moeda"),
                new CDef("Status Item SN", "estado_item_sn", "txt"),
                new CDef("Memória Oficial NT 2026.005", "memoria_calculo_sn", "txt"),
                new CDef("Avisos", "avisos_sn", "txt")
            };
            return GerarTabela(cols, itens, 1);
        }

        private static string GerarSheetResumoSN(List<Dictionary<string, object>> resumos)
        {
            CDef[] cols = new CDef[]
            {
                new CDef("Número NF", "numero_nf", "txt"),
                new CDef("Série", "serie", "txt"),
                new CDef("Data Emissão", "data_emissao", "txt"),
                new CDef("CNPJ Emitente", "emit_cnpj_cpf", "txt"),
                new CDef("Emitente", "emit_nome", "txt"),
                new CDef("Destinatário", "dest_nome", "txt"),
                new CDef("UF Dest.", "dest_uf", "txt"),
                new CDef("Itens", "qtd_itens", "num"),
                new CDef("Total NF Atual", "total_atual_nf", "moeda"),
                new CDef("Receita Bruta SN (vRBSN)", "total_vrbsn_receita_bruta", "moeda"),
                new CDef("Total CBS-SN", "total_cbs_sn", "moeda"),
                new CDef("Total IBS-SN", "total_ibs_sn", "moeda"),
                new CDef("Total Pend./Susp.", "total_pend_susp_sn", "moeda"),
                new CDef("Total Tributos SN", "total_tributos_sn", "moeda"),
                new CDef("Total 2027 SN (Receita Bruta)", "total_2027_sn_bruto", "moeda"),
                new CDef("Total 2027 SN (Preço Líquido)", "total_2027_sn_liquido", "moeda"),
                new CDef("Chave NF-e", "chave_nfe", "txt")
            };
            return GerarTabela(cols, resumos, 2);
        }

        private static string GerarTabela(CDef[] cols, List<Dictionary<string, object>> rows, int hStyle)
        {
            StringBuilder sb = new StringBuilder(32768);
            sb.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<worksheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">
  <sheetViews><sheetView workbookViewId=""0""><pane ySplit=""1"" topLeftCell=""A2"" activePane=""bottomLeft"" state=""frozen""/></sheetView></sheetViews>
  <cols>");
            for (int c = 0; c < cols.Length; c++)
            {
                int w = cols[c].Tp == "moeda" ? 18 : (cols[c].T.Contains("Chave") || cols[c].T.Contains("Memória") ? 46 : 20);
                sb.AppendFormat(@"<col min=""{0}"" max=""{0}"" width=""{1}"" customWidth=""1""/>", c + 1, w);
            }
            sb.Append("</cols><sheetData><row r=\"1\" ht=\"26\" customHeight=\"1\">");
            for (int c = 0; c < cols.Length; c++) CellStr(sb, 1, c + 1, cols[c].T, hStyle);
            sb.Append("</row>");
            for (int i = 0; i < rows.Count; i++)
            {
                int r = i + 2;
                var row = rows[i];
                sb.AppendFormat(@"<row r=""{0}"">", r);
                for (int c = 0; c < cols.Length; c++)
                {
                    object v = row.ContainsKey(cols[c].K) ? row[cols[c].K] : null;
                    string tp = cols[c].Tp;
                    if (tp == "moeda") CellNum(sb, r, c + 1, v, 9);
                    else if (tp == "pct") CellNum(sb, r, c + 1, v, 10);
                    else if (tp == "pct4") CellNum(sb, r, c + 1, v, 11);
                    else if (tp == "num") CellNum(sb, r, c + 1, v, 8);
                    else CellStr(sb, r, c + 1, v != null ? Convert.ToString(v) : "", 7);
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData>");
            if (rows.Count > 0) sb.AppendFormat(@"<autoFilter ref=""A1:{0}{1}""/>", ColLetter(cols.Length), rows.Count + 1);
            sb.Append("</worksheet>");
            return sb.ToString();
        }

        public static void ExportarCsv(string caminho, List<Dictionary<string, object>> itens)
        {
            using (StreamWriter sw = new StreamWriter(caminho, false, new UTF8Encoding(true)))
            {
                if (itens == null || itens.Count == 0) { sw.WriteLine("Sem registros"); return; }
                List<string> cols = new List<string>();
                foreach (string k in itens[0].Keys)
                    if (!string.Equals(k, "payload_xml_json", StringComparison.OrdinalIgnoreCase)) cols.Add(k);
                sw.WriteLine(string.Join(";", cols.ToArray()));
                foreach (var it in itens)
                {
                    string[] vals = new string[cols.Count];
                    for (int i = 0; i < cols.Count; i++)
                    {
                        object v = it[cols[i]];
                        if (v is double || v is decimal)
                            vals[i] = ArredondamentoSN.ToDecimal(v, 0m).ToString("0.####", ArredondamentoSN.CulturaBR);
                        else
                            vals[i] = "\"" + Convert.ToString(v ?? "").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
                    }
                    sw.WriteLine(string.Join(";", vals));
                }
            }
        }
    }
}
