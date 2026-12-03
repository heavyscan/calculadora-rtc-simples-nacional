using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Xml.Linq;

namespace CalculadoraRTC
{
    /// <summary>
    /// Parâmetros globais configuráveis de simulação do Simples Nacional (NT 2026.005 v1.00).
    /// </summary>
    public sealed class ParametrosSimulacaoSN
    {
        public string DataFatoGerador { get; set; }
        public int Crt { get; set; } // 1 = SN Pleno, 2 = SN Sublimite, 3 = Pendente (c/ tpRegime=2)
        public int? TpRegimeIbsCbs { get; set; } // null, 1 (Somente Receita / Regular por fora), 2 (Pendente c/ CRT=3)
        public int? TpEnteGov { get; set; } // null, 1=União, 2=Estado, 3=DF, 4=Município
        public string CAtivSnPadrao { get; set; } // "01".."14", "90"
        public string CClassTribPadrao { get; set; } // "000001"
        public decimal PCbsSn { get; set; } // Alíquota efetiva CBS no Simples (%) ex: 2.75
        public decimal PIbsSn { get; set; } // Alíquota efetiva IBS no Simples (%) ex: 1.25
        public bool UsarCClassTribDoXml { get; set; }
        public bool DetectarCrtDoXml { get; set; }

        public ParametrosSimulacaoSN()
        {
            DataFatoGerador = "2027-01-01";
            Crt = 1;
            TpRegimeIbsCbs = null;
            TpEnteGov = null;
            CAtivSnPadrao = "01";
            CClassTribPadrao = "000001";
            PCbsSn = 2.75m;
            PIbsSn = 1.25m;
            UsarCClassTribDoXml = true;
            DetectarCrtDoXml = false;
        }
    }

    public static class ArredondamentoSN
    {
        public static readonly CultureInfo CulturaBR = CultureInfo.GetCultureInfo("pt-BR");
        public static readonly CultureInfo CulturaInv = CultureInfo.InvariantCulture;

        public static decimal ToDecimal(object val, decimal padrao)
        {
            if (val == null || val is DBNull) return padrao;
            if (val is decimal) return (decimal)val;
            if (val is long) return new decimal((long)val);
            if (val is int) return new decimal((int)val);
            if (val is double) return Convert.ToDecimal((double)val, CulturaInv);
            string txt = Convert.ToString(val, CulturaInv);
            if (string.IsNullOrWhiteSpace(txt)) return padrao;
            txt = txt.Trim();
            if (txt.IndexOf(',') >= 0 && txt.IndexOf('.') >= 0)
                txt = txt.Replace(".", "").Replace(",", ".");
            else if (txt.IndexOf(',') >= 0)
                txt = txt.Replace(",", ".");
            decimal res;
            return decimal.TryParse(txt, NumberStyles.Any, CulturaInv, out res) ? res : padrao;
        }

        public static decimal PercentualParaFracao(decimal pct) { return pct / 100m; }
        public static decimal FracaoParaPercentual(decimal frac) { return frac * 100m; }

        /// <summary>
        /// Arredondamento único de valor fiscal a 2 casas com HALF_EVEN (ABNT NBR 5891 - ADR003).
        /// </summary>
        public static decimal ArredondarValorFiscal(decimal valor)
        {
            return Math.Round(valor, 2, MidpointRounding.ToEven);
        }

        public static decimal ArredondarAliquota(decimal aliq, int? casas)
        {
            if (!casas.HasValue) return aliq;
            return Math.Round(aliq, casas.Value, MidpointRounding.ToEven);
        }

        public static decimal ArredondarAliquotaExibicao(decimal aliqPct)
        {
            return Math.Round(aliqPct, 4, MidpointRounding.ToEven);
        }

        public static string FormatarMoedaBR(decimal valor)
        {
            return ArredondarValorFiscal(valor).ToString("N2", CulturaBR);
        }

        public static string FormatarPercentualBR(decimal valorPct)
        {
            decimal v = ArredondarAliquotaExibicao(valorPct);
            string s4 = v.ToString("0.0000", CulturaInv).TrimEnd('0');
            int dot = s4.IndexOf('.');
            string decPart = dot >= 0 ? s4.Substring(dot + 1) : "";
            if (decPart.Length < 2) decPart = decPart.PadRight(2, '0');
            long intPart = (long)Math.Truncate(Math.Abs(v));
            string prefix = v < 0m ? "-" : "";
            return prefix + intPart.ToString("N0", CulturaBR) + "," + decPart;
        }
    }

    public sealed class ItemXmlSN
    {
        public string ArquivoOrigem { get; set; }
        public string ChaveNFe { get; set; }
        public int Modelo { get; set; }
        public string Serie { get; set; }
        public string NumeroNF { get; set; }
        public string DataEmissao { get; set; }
        public string NaturezaOperacao { get; set; }
        public string EmitCnpjCpf { get; set; }
        public string EmitNome { get; set; }
        public string EmitUF { get; set; }
        public int EmitCrtXml { get; set; }
        public string DestCnpjCpf { get; set; }
        public string DestNome { get; set; }
        public string DestUF { get; set; }
        public string DestMunicipio { get; set; }

        public int NItem { get; set; }
        public string CProd { get; set; }
        public string XProd { get; set; }
        public string InfAdProd { get; set; }
        public string Ncm { get; set; }
        public string Nbs { get; set; }
        public string Cfop { get; set; }
        public string UCom { get; set; }
        public decimal QCom { get; set; }
        public decimal VUnCom { get; set; }
        public decimal VProd { get; set; }
        public decimal VFrete { get; set; }
        public decimal VSeg { get; set; }
        public decimal VDesc { get; set; }
        public decimal VOutro { get; set; }

        public string CstIcmsCompleto { get; set; }
        public decimal PIcms { get; set; }
        public decimal VIcms { get; set; }
        public decimal VFcp { get; set; }
        public decimal VIcmsST { get; set; }
        public decimal VFcpST { get; set; }
        public decimal VIcmsMono { get; set; }
        public decimal VIcmsUFDest { get; set; }
        public decimal VFcpUFDest { get; set; }
        public decimal PIpi { get; set; }
        public decimal VIpi { get; set; }
        public decimal VIi { get; set; }
        public decimal VIssqn { get; set; }
        public decimal PPis { get; set; }
        public decimal VPis { get; set; }
        public decimal PCofins { get; set; }
        public decimal VCofins { get; set; }

        public string XmlCstIbsCbs { get; set; }
        public string XmlCClassTrib { get; set; }
        public decimal XmlVIs { get; set; }
    }

    public static class XmlParserSN
    {
        private static XElement Child(XElement p, string name)
        {
            if (p == null) return null;
            foreach (XElement e in p.Elements())
                if (string.Equals(e.Name.LocalName, name, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        private static XElement FirstDesc(XElement root, string name)
        {
            if (root == null) return null;
            if (string.Equals(root.Name.LocalName, name, StringComparison.OrdinalIgnoreCase)) return root;
            foreach (XElement e in root.Descendants())
                if (string.Equals(e.Name.LocalName, name, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        private static string Txt(XElement p, string path)
        {
            if (p == null) return "";
            XElement cur = p;
            foreach (string part in path.Split('/'))
            {
                cur = Child(cur, part);
                if (cur == null) return "";
            }
            return (cur.Value ?? "").Trim();
        }

        private static decimal Dec(XElement p, string path, decimal defVal)
        {
            string s = Txt(p, path);
            return string.IsNullOrEmpty(s) ? defVal : ArredondamentoSN.ToDecimal(s, defVal);
        }

        private static int IntVal(XElement p, string path, int defVal)
        {
            int v;
            return int.TryParse(Txt(p, path), out v) ? v : defVal;
        }

        private static string Digitos(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s) if (char.IsDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        public static List<ItemXmlSN> ParsearStream(Stream st, string origem)
        {
            XDocument doc = XDocument.Load(st);
            XElement root = doc.Root;
            XElement infNFe = FirstDesc(root, "infNFe");
            if (infNFe == null)
                throw new InvalidOperationException("Tag <infNFe> não encontrada no XML.");

            XElement prot = FirstDesc(root, "infProt");
            string chave = Txt(prot, "chNFe");
            if (string.IsNullOrEmpty(chave))
            {
                XAttribute idAttr = infNFe.Attribute("Id");
                string idV = idAttr != null ? idAttr.Value : "";
                chave = idV.StartsWith("NFe", StringComparison.OrdinalIgnoreCase) ? idV.Substring(3) : idV;
            }

            XElement ide = Child(infNFe, "ide");
            int mod = IntVal(ide, "mod", 55);
            string serie = Txt(ide, "serie");
            string nNF = Txt(ide, "nNF");
            string dhEmi = Txt(ide, "dhEmi");
            if (string.IsNullOrEmpty(dhEmi)) dhEmi = Txt(ide, "dEmi");
            string dataEmi = dhEmi.Length >= 10 ? dhEmi.Substring(0, 10) : dhEmi;
            string natOp = Txt(ide, "natOp");

            XElement emit = Child(infNFe, "emit");
            string emitDoc = Txt(emit, "CNPJ");
            if (string.IsNullOrEmpty(emitDoc)) emitDoc = Txt(emit, "CPF");
            string emitNome = Txt(emit, "xNome");
            string emitUF = Txt(emit, "enderEmit/UF");
            int emitCrt = IntVal(emit, "CRT", 1);

            XElement dest = Child(infNFe, "dest");
            string destDoc = Txt(dest, "CNPJ");
            if (string.IsNullOrEmpty(destDoc)) destDoc = Txt(dest, "CPF");
            string destNome = Txt(dest, "xNome");
            string destUF = Txt(dest, "enderDest/UF");
            string destMun = Txt(dest, "enderDest/xMun");

            List<ItemXmlSN> lista = new List<ItemXmlSN>();
            int seq = 0;
            foreach (XElement det in infNFe.Elements())
            {
                if (!string.Equals(det.Name.LocalName, "det", StringComparison.OrdinalIgnoreCase)) continue;
                seq++;
                int nItem = seq;
                XAttribute attrN = det.Attribute("nItem");
                if (attrN != null) int.TryParse(attrN.Value, out nItem);

                XElement prod = Child(det, "prod");
                XElement imp = Child(det, "imposto");

                string orig = "", cstIcms = "";
                decimal pIcms = 0m, vIcms = 0m, vFcp = 0m, vIcmsST = 0m, vFcpST = 0m, vIcmsMono = 0m;
                XElement icms = Child(imp, "ICMS");
                if (icms != null)
                {
                    foreach (XElement sub in icms.Elements())
                    {
                        orig = Txt(sub, "orig");
                        cstIcms = Txt(sub, "CSOSN");
                        if (string.IsNullOrEmpty(cstIcms)) cstIcms = Txt(sub, "CST");
                        pIcms = Dec(sub, "pICMS", 0m);
                        if (pIcms == 0m) pIcms = Dec(sub, "pCredSN", 0m);
                        vIcms = Dec(sub, "vICMS", 0m);
                        if (vIcms == 0m) vIcms = Dec(sub, "vCredICMSSN", 0m);
                        vFcp = Dec(sub, "vFCP", 0m);
                        vIcmsST = Dec(sub, "vICMSST", 0m);
                        vFcpST = Dec(sub, "vFCPST", 0m);
                        vIcmsMono = Dec(sub, "vICMSMono", 0m);
                        break;
                    }
                }

                XElement icmsUf = Child(imp, "ICMSUFDest");
                decimal pIpi = 0m, vIpi = 0m;
                XElement ipi = Child(imp, "IPI");
                if (ipi != null)
                {
                    XElement ipiSub = Child(ipi, "IPITrib") ?? Child(ipi, "IPINT");
                    if (ipiSub != null) { pIpi = Dec(ipiSub, "pIPI", 0m); vIpi = Dec(ipiSub, "vIPI", 0m); }
                }

                decimal pPis = 0m, vPis = 0m;
                XElement pis = Child(imp, "PIS");
                if (pis != null)
                    foreach (XElement sub in pis.Elements()) { pPis = Dec(sub, "pPIS", 0m); vPis = Dec(sub, "vPIS", 0m); break; }

                decimal pCofins = 0m, vCofins = 0m;
                XElement cof = Child(imp, "COFINS");
                if (cof != null)
                    foreach (XElement sub in cof.Elements()) { pCofins = Dec(sub, "pCOFINS", 0m); vCofins = Dec(sub, "vCOFINS", 0m); break; }

                XElement isEl = Child(imp, "IS");
                XElement ibscbs = Child(imp, "IBSCBS");

                ItemXmlSN it = new ItemXmlSN();
                it.ArquivoOrigem = Path.GetFileName(origem);
                it.ChaveNFe = chave;
                it.Modelo = mod;
                it.Serie = serie;
                it.NumeroNF = nNF;
                it.DataEmissao = dataEmi;
                it.NaturezaOperacao = natOp;
                it.EmitCnpjCpf = emitDoc;
                it.EmitNome = emitNome;
                it.EmitUF = emitUF;
                it.EmitCrtXml = emitCrt;
                it.DestCnpjCpf = destDoc;
                it.DestNome = destNome;
                it.DestUF = destUF;
                it.DestMunicipio = destMun;

                it.NItem = nItem;
                it.CProd = Txt(prod, "cProd");
                it.XProd = Txt(prod, "xProd");
                it.InfAdProd = Txt(det, "infAdProd");
                it.Ncm = Digitos(Txt(prod, "NCM"));
                it.Nbs = Digitos(Txt(prod, "NBS"));
                it.Cfop = Txt(prod, "CFOP");
                string uCom = Txt(prod, "uCom");
                it.UCom = string.IsNullOrEmpty(uCom) ? "UN" : uCom;
                it.QCom = Dec(prod, "qCom", 1m);
                it.VUnCom = Dec(prod, "vUnCom", 0m);
                it.VProd = Dec(prod, "vProd", 0m);
                it.VFrete = Dec(prod, "vFrete", 0m);
                it.VSeg = Dec(prod, "vSeg", 0m);
                it.VDesc = Dec(prod, "vDesc", 0m);
                it.VOutro = Dec(prod, "vOutro", 0m);

                it.CstIcmsCompleto = orig + cstIcms;
                it.PIcms = pIcms;
                it.VIcms = vIcms;
                it.VFcp = vFcp;
                it.VIcmsST = vIcmsST;
                it.VFcpST = vFcpST;
                it.VIcmsMono = vIcmsMono;
                it.VIcmsUFDest = Dec(icmsUf, "vICMSUFDest", 0m);
                it.VFcpUFDest = Dec(icmsUf, "vFCPUFDest", 0m);
                it.PIpi = pIpi;
                it.VIpi = vIpi;
                it.VIi = Dec(imp, "II/vII", 0m);
                it.VIssqn = Dec(imp, "ISSQN/vISSQN", 0m);
                it.PPis = pPis;
                it.VPis = vPis;
                it.PCofins = pCofins;
                it.VCofins = vCofins;
                it.XmlCstIbsCbs = Txt(ibscbs, "CST");
                it.XmlCClassTrib = Txt(ibscbs, "cClassTrib");
                it.XmlVIs = Dec(isEl, "vIS", 0m);
                lista.Add(it);
            }
            if (lista.Count == 0) throw new InvalidOperationException("Nenhum item <det> encontrado no XML.");
            return lista;
        }

        public static List<ItemXmlSN> ColetarFontesXml(IEnumerable<string> caminhos, out List<string> erros)
        {
            List<ItemXmlSN> todos = new List<ItemXmlSN>();
            erros = new List<string>();
            HashSet<string> vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string c in caminhos)
            {
                if (Directory.Exists(c))
                {
                    string[] arqs = Directory.GetFiles(c, "*.*", SearchOption.AllDirectories);
                    Array.Sort(arqs, StringComparer.OrdinalIgnoreCase);
                    foreach (string a in arqs)
                    {
                        string ext = Path.GetExtension(a).ToLowerInvariant();
                        if (ext == ".xml" || ext == ".zip") LerArquivo(a, vistos, todos, erros);
                    }
                }
                else if (File.Exists(c)) LerArquivo(c, vistos, todos, erros);
                else erros.Add("Caminho não encontrado: " + c);
            }
            return todos;
        }

        private static void LerArquivo(string cam, HashSet<string> vistos, List<ItemXmlSN> todos, List<string> erros)
        {
            string full = Path.GetFullPath(cam);
            if (!vistos.Add(full)) return;
            string ext = Path.GetExtension(full).ToLowerInvariant();
            if (ext == ".xml")
            {
                try { using (FileStream fs = File.OpenRead(full)) todos.AddRange(ParsearStream(fs, full)); }
                catch (Exception ex) { erros.Add(Path.GetFileName(full) + ": " + ex.Message); }
            }
            else if (ext == ".zip")
            {
                try
                {
                    using (ZipArchive z = ZipFile.OpenRead(full))
                    {
                        foreach (ZipArchiveEntry e in z.Entries)
                        {
                            if (e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) && e.Length > 0)
                            {
                                try { using (Stream es = e.Open()) todos.AddRange(ParsearStream(es, e.Name)); }
                                catch (Exception exIn) { erros.Add(Path.GetFileName(full) + " -> " + e.Name + ": " + exIn.Message); }
                            }
                        }
                    }
                }
                catch (Exception ex) { erros.Add(Path.GetFileName(full) + ": " + ex.Message); }
            }
        }
    }

    /// <summary>
    /// Motor Oficial do Simples Nacional (Port fiel de SimplesNacionalCalculoService, ProcessadorItemSimples
    /// e ParametroCalculoSimplesService do repositório ReceitaFederal/calculadora-rtc-simples-nacional).
    /// </summary>
    public sealed class MotorSimplesNacionalRTC : IDisposable
    {
        public SqliteDb DbOficial { get; private set; }

        public MotorSimplesNacionalRTC()
        {
            DbOficial = new SqliteDb(ExtrairOuObterBancoOficial(), true);
        }

        private static string ExtrairOuObterBancoOficial()
        {
            string pastaBase = AppDomain.CurrentDomain.BaseDirectory;
            string localDev = Path.Combine(pastaBase, "src", "data", "calculadora-pro.db");
            if (File.Exists(localDev)) return localDev;

            string pastaCache = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CalculadoraRTC_RFB"
            );
            Directory.CreateDirectory(pastaCache);
            string destino = Path.Combine(pastaCache, "calculadora-pro-v0074.db");
            if (File.Exists(destino) && new FileInfo(destino).Length > 1000000)
                return destino;

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream res = asm.GetManifestResourceStream("calculadora-pro.db.gz"))
            {
                if (res == null)
                    throw new FileNotFoundException("Recurso embarcado 'calculadora-pro.db.gz' não encontrado.");
                string tmp = destino + ".tmp_" + Guid.NewGuid().ToString("N");
                using (GZipStream gz = new GZipStream(res, CompressionMode.Decompress))
                using (FileStream fs = File.Create(tmp))
                {
                    gz.CopyTo(fs);
                }
                if (File.Exists(destino))
                {
                    try { File.Delete(tmp); return destino; } catch { }
                }
                else File.Move(tmp, destino);
            }
            return destino;
        }

        public string ObterVersaoBaseOficial()
        {
            try
            {
                var row = DbOficial.QueryFirstOrDefault("SELECT * FROM VERSAO_BASE_DADO ORDER BY rowid DESC LIMIT 1", null);
                if (row == null) return "V0074";
                List<object> vals = new List<object>(row.Values);
                string ver = vals.Count > 3 ? Convert.ToString(vals[3]) : "V0074";
                string dt = vals.Count > 1 ? Convert.ToString(vals[1]) : "";
                if (dt.Length > 10) dt = dt.Substring(0, 10);
                string ds = vals.Count > 2 ? Convert.ToString(vals[2]) : "";
                return string.Format("{0} ({1}) - {2}", ver, dt, ds);
            }
            catch
            {
                return "V0074 (NT 2026.005 v1.00)";
            }
        }

        public List<Dictionary<string, object>> ListarAtividadesOficiaisSN(string data)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["data"] = data;
            return DbOficial.Query(@"
                SELECT
                    ATSN_CATIVSN AS cativsn,
                    ATSN_ROTULO AS rotulo_anexo,
                    COALESCE(ATSN_ANEXO_SEM_FATOR_R, '-') AS anexo_padrao,
                    COALESCE(ATSN_ANEXO_COM_FATOR_R, '-') AS anexo_fator_r,
                    ATSN_DESCRICAO AS descricao,
                    ATSN_IN_ISS_NO_SIMPLES AS iss_no_simples,
                    ATSN_IN_NAO_TRIBUTAVEL AS nao_tributavel
                FROM ATIVIDADE_SIMPLES_NACIONAL
                WHERE :data BETWEEN ATSN_INICIO_VIGENCIA AND COALESCE(ATSN_FIM_VIGENCIA, :data)
                ORDER BY ATSN_ORDEM", p);
        }

        public List<Dictionary<string, object>> ListarClassificacoesParaSN(string data)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["data"] = data;
            return DbOficial.Query(@"
                SELECT
                    ct.CLTR_CD AS cclasstrib,
                    st.SITR_CD AS cst,
                    COALESCE(ct.CLTR_TPRBSN, 1) AS tprbsn,
                    COALESCE(trb.TRBS_DESCRICAO, '') AS tprbsn_desc,
                    COALESCE(trb.TRBS_FATOR_RECEITA, 1.0) AS fator_receita,
                    ct.CLTR_DESCRICAO AS descricao
                FROM CLASSIFICACAO_TRIBUTARIA ct
                JOIN SITUACAO_TRIBUTARIA st ON st.SITR_ID = ct.CLTR_SITR_ID
                JOIN TRIBUTO_SITUACAO_TRIBUTARIA tst ON tst.TRST_SITR_ID = st.SITR_ID AND tst.TRST_TBTO_ID = 2
                LEFT JOIN TIPO_RECEITA_BRUTA_SIMPLES_NACIONAL trb
                    ON trb.TRBS_CD = ct.CLTR_TPRBSN AND trb.TRBS_VOCABULARIO_REGIME IS NULL
                    AND :data BETWEEN trb.TRBS_INICIO_VIGENCIA AND COALESCE(trb.TRBS_FIM_VIGENCIA, :data)
                WHERE :data BETWEEN ct.CLTR_INICIO_VIGENCIA AND COALESCE(ct.CLTR_FIM_VIGENCIA, :data)
                ORDER BY ct.CLTR_CD", p);
        }

        public bool ValidarNcmContraAnexo(string ncm, long idCltr, string data)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["id_cltr"] = idCltr;
            p["data"] = data;
            p["ncm"] = ncm ?? "";

            var temAnexo = DbOficial.QueryFirstOrDefault(@"
                SELECT 1 FROM NCM_APLICAVEL n
                WHERE n.NCMA_CLTR_ID = :id_cltr
                  AND :data BETWEEN n.NCMA_INICIO_VIGENCIA AND COALESCE(n.NCMA_FIM_VIGENCIA, :data)
                LIMIT 1", p);
            if (temAnexo == null) return true;
            if (string.IsNullOrEmpty(ncm) || ncm.Length != 8) return false;

            var predA = DbOficial.QueryFirstOrDefault(@"
                SELECT 1 FROM NCM_APLICAVEL n
                WHERE n.NCMA_NCM_CD = SUBSTR(:ncm, 1, LENGTH(n.NCMA_NCM_CD))
                  AND n.NCMA_CLTR_ID = :id_cltr
                  AND :data BETWEEN n.NCMA_INICIO_VIGENCIA AND COALESCE(n.NCMA_FIM_VIGENCIA, :data)
                LIMIT 1", p);
            if (predA == null) return false;

            var predE = DbOficial.QueryFirstOrDefault(@"
                SELECT 1 FROM EXCECAO_NCM_APLICAVEL e
                JOIN NCM_APLICAVEL n ON e.ENCM_NCMA_ID = n.NCMA_ID
                WHERE n.NCMA_NCM_CD = SUBSTR(:ncm, 1, LENGTH(n.NCMA_NCM_CD))
                  AND e.ENCM_NCM_CD = SUBSTR(:ncm, 1, LENGTH(e.ENCM_NCM_CD))
                  AND n.NCMA_CLTR_ID = :id_cltr
                  AND :data BETWEEN e.ENCM_INICIO_VIGENCIA AND COALESCE(e.ENCM_FIM_VIGENCIA, :data)
                LIMIT 1", p);
            if (predE == null) return true;

            var predS = DbOficial.QueryFirstOrDefault(@"
                SELECT 1 FROM NCM_APLICAVEL n
                LEFT JOIN EXCECAO_NCM_APLICAVEL e ON e.ENCM_NCMA_ID = n.NCMA_ID
                WHERE n.NCMA_NCM_CD = SUBSTR(:ncm, 1, LENGTH(n.NCMA_NCM_CD))
                  AND n.NCMA_CLTR_ID = :id_cltr
                  AND :data BETWEEN n.NCMA_INICIO_VIGENCIA AND COALESCE(n.NCMA_FIM_VIGENCIA, :data)
                  AND (e.ENCM_ID IS NULL OR :data NOT BETWEEN e.ENCM_INICIO_VIGENCIA AND COALESCE(e.ENCM_FIM_VIGENCIA, :data))
                LIMIT 1", p);
            return predS != null;
        }

        private Dictionary<string, object> ResolverRegimeApuracao(int crt, int? tpRegimeIbsCbs, string data)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["crt"] = crt;
            p["data"] = data;

            Dictionary<string, object> row;
            if (tpRegimeIbsCbs.HasValue)
            {
                p["tpreg"] = tpRegimeIbsCbs.Value;
                row = DbOficial.QueryFirstOrDefault(@"
                    SELECT r.*
                    FROM ENQUADRAMENTO_REGIME_SIMPLES_NACIONAL e
                    JOIN REGIME_APURACAO_SIMPLES_NACIONAL r ON r.RASN_ID = e.ERSN_RASN_ID
                    WHERE e.ERSN_VOCABULARIO_REGIME = 'CRT'
                      AND e.ERSN_CRT = :crt
                      AND e.ERSN_TPREGIMEIBSCBS = :tpreg
                      AND :data BETWEEN e.ERSN_INICIO_VIGENCIA AND COALESCE(e.ERSN_FIM_VIGENCIA, :data)
                      AND :data BETWEEN r.RASN_INICIO_VIGENCIA AND COALESCE(r.RASN_FIM_VIGENCIA, :data)
                    LIMIT 1", p);
            }
            else
            {
                row = DbOficial.QueryFirstOrDefault(@"
                    SELECT r.*
                    FROM ENQUADRAMENTO_REGIME_SIMPLES_NACIONAL e
                    JOIN REGIME_APURACAO_SIMPLES_NACIONAL r ON r.RASN_ID = e.ERSN_RASN_ID
                    WHERE e.ERSN_VOCABULARIO_REGIME = 'CRT'
                      AND e.ERSN_CRT = :crt
                      AND e.ERSN_TPREGIMEIBSCBS IS NULL
                      AND :data BETWEEN e.ERSN_INICIO_VIGENCIA AND COALESCE(e.ERSN_FIM_VIGENCIA, :data)
                      AND :data BETWEEN r.RASN_INICIO_VIGENCIA AND COALESCE(r.RASN_FIM_VIGENCIA, :data)
                    LIMIT 1", p);
            }

            if (row == null)
            {
                row = DbOficial.QueryFirstOrDefault("SELECT * FROM REGIME_APURACAO_SIMPLES_NACIONAL WHERE RASN_CD = 'SN_PLENO' LIMIT 1", null);
            }
            return row;
        }

        private decimal BuscarFatorTransicaoCompraGov(string data)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["data"] = data;
            var r = DbOficial.QueryFirstOrDefault(@"
                SELECT TACG_FATOR FROM TRANSICAO_ALIQUOTA_COMPRA_GOV_SIMPLES_NACIONAL
                WHERE :data BETWEEN TACG_INICIO_VIGENCIA AND COALESCE(TACG_FIM_VIGENCIA, :data)
                ORDER BY TACG_INICIO_VIGENCIA DESC LIMIT 1", p);
            return r != null ? ArredondamentoSN.ToDecimal(r["TACG_FATOR"], 0m) : 0m;
        }

        private static void RepartirPorRegime(string destinoDevido, string destinoPendSusp, decimal valor, bool pendenteSuspenso, out decimal devido, out decimal pendSusp)
        {
            string dest = pendenteSuspenso ? (destinoPendSusp ?? "ZERO") : (destinoDevido ?? "DEVIDO");
            if (dest == "DEVIDO") { devido = valor; pendSusp = 0m; }
            else if (dest == "PENDENTE_SUSPENSO") { devido = 0m; pendSusp = valor; }
            else { devido = 0m; pendSusp = 0m; }
        }

        public Dictionary<string, object> ProcessarItem(ItemXmlSN item, ParametrosSimulacaoSN p)
        {
            string dataSim = string.IsNullOrWhiteSpace(p.DataFatoGerador) ? "2027-01-01" : p.DataFatoGerador.Trim();
            List<string> avisos = new List<string>();

            // 1. Determinação do CRT/Regime no Simples Nacional
            int crtUso = p.Crt;
            int? tpRegUso = p.TpRegimeIbsCbs;
            if (p.DetectarCrtDoXml && (item.EmitCrtXml == 1 || item.EmitCrtXml == 2))
            {
                crtUso = item.EmitCrtXml;
                tpRegUso = null;
            }
            Dictionary<string, object> regimeRow = ResolverRegimeApuracao(crtUso, tpRegUso, dataSim);
            string regimeCodigo = Convert.ToString(regimeRow["RASN_CD"]);
            string regimeDescricao = Convert.ToString(regimeRow["RASN_DESCRICAO"]);
            bool calculaTributos = Convert.ToInt64(regimeRow["RASN_IN_CALCULA_TRIBUTOS"] ?? 1L) != 0;
            bool geraIbs = Convert.ToInt64(regimeRow["RASN_IN_GERA_IBS"] ?? 0L) != 0;
            string destDevido = Convert.ToString(regimeRow["RASN_DESTINO_DEVIDO"] ?? "DEVIDO");
            string destPend = Convert.ToString(regimeRow["RASN_DESTINO_PENDENTE_SUSPENSO"] ?? "PENDENTE_SUSPENSO");

            // 2. Bases do XML:
            // - Base Oficial do Simples Nacional (ItemSimplesInput.baseCalculo / baseSN): vProd + vFrete + vSeg + vOutro - vDesc (sem vIS)
            decimal baseSnBruta = ArredondamentoSN.ArredondarValorFiscal(
                (item.VProd + item.VFrete + item.VSeg + item.VOutro) - item.VDesc
            );
            if (baseSnBruta < 0m) baseSnBruta = 0m;

            // - Preço Líquido desonerado dos tributos destacados no XML (para o Bloco 3 de recálculo líquido)
            decimal precoLiquidoDesonerado = ArredondamentoSN.ArredondarValorFiscal(
                (item.VProd + item.VFrete + item.VSeg + item.VOutro + item.VIi)
                - (item.VDesc + item.VIcms + item.VIcmsUFDest + item.VFcp + item.VFcpUFDest + item.VIcmsMono + item.VIssqn + item.VPis + item.VCofins)
            );
            if (precoLiquidoDesonerado < 0m) precoLiquidoDesonerado = 0m;

            // 3. Classificação Tributária (cClassTrib -> tpRBSN)
            string cclassUso = (p.UsarCClassTribDoXml && !string.IsNullOrEmpty(item.XmlCClassTrib))
                ? item.XmlCClassTrib.PadLeft(6, '0')
                : (p.CClassTribPadrao ?? "000001").PadLeft(6, '0');

            Dictionary<string, object> pCltr = new Dictionary<string, object>();
            pCltr["cod"] = cclassUso;
            pCltr["data"] = dataSim;
            var cltrRow = DbOficial.QueryFirstOrDefault(@"
                SELECT ct.CLTR_ID, ct.CLTR_CD, ct.CLTR_DESCRICAO, COALESCE(ct.CLTR_TPRBSN, 1) AS tprbsn,
                       st.SITR_CD, tt.TRTR_IN_POSSUI_AJUSTE
                FROM CLASSIFICACAO_TRIBUTARIA ct
                JOIN SITUACAO_TRIBUTARIA st ON st.SITR_ID = ct.CLTR_SITR_ID
                JOIN TRIBUTO_SITUACAO_TRIBUTARIA tst ON tst.TRST_SITR_ID = st.SITR_ID AND tst.TRST_TBTO_ID = 2
                JOIN TRATAMENTO_CLASSIFICACAO tc ON tc.TRCL_CLTR_ID = ct.CLTR_ID
                JOIN TRATAMENTO_TRIBUTARIO tt ON tt.TRTR_ID = tc.TRCL_TRTR_ID
                WHERE ct.CLTR_CD = :cod
                  AND :data BETWEEN ct.CLTR_INICIO_VIGENCIA AND COALESCE(ct.CLTR_FIM_VIGENCIA, :data)
                  AND :data BETWEEN tc.TRCL_INICIO_VIGENCIA AND COALESCE(tc.TRCL_FIM_VIGENCIA, :data)
                LIMIT 1", pCltr);

            if (cltrRow == null)
            {
                avisos.Add("VSN-021: cClassTrib '" + cclassUso + "' fora de vigência; adotado '000001'.");
                cclassUso = "000001";
                pCltr["cod"] = "000001";
                cltrRow = DbOficial.QueryFirstOrDefault(@"
                    SELECT ct.CLTR_ID, ct.CLTR_CD, ct.CLTR_DESCRICAO, COALESCE(ct.CLTR_TPRBSN, 1) AS tprbsn,
                           st.SITR_CD, tt.TRTR_IN_POSSUI_AJUSTE
                    FROM CLASSIFICACAO_TRIBUTARIA ct
                    JOIN SITUACAO_TRIBUTARIA st ON st.SITR_ID = ct.CLTR_SITR_ID
                    JOIN TRIBUTO_SITUACAO_TRIBUTARIA tst ON tst.TRST_SITR_ID = st.SITR_ID AND tst.TRST_TBTO_ID = 2
                    JOIN TRATAMENTO_CLASSIFICACAO tc ON tc.TRCL_CLTR_ID = ct.CLTR_ID
                    JOIN TRATAMENTO_TRIBUTARIO tt ON tt.TRTR_ID = tc.TRCL_TRTR_ID
                    WHERE ct.CLTR_CD = :cod LIMIT 1", pCltr);
            }

            long idCltr = Convert.ToInt64(cltrRow["CLTR_ID"]);
            int tpRbsn = Convert.ToInt32(cltrRow["tprbsn"]);
            bool possuiAjuste = Convert.ToInt64(cltrRow["TRTR_IN_POSSUI_AJUSTE"] ?? 0L) != 0;

            if (!ValidarNcmContraAnexo(item.Ncm, idCltr, dataSim))
            {
                avisos.Add(string.Format("VSN-NCM: NCM {0} não consta no anexo da cClassTrib {1}.", item.Ncm, cclassUso));
            }

            // Busca efeito do tpRBSN na tabela oficial TIPO_RECEITA_BRUTA_SIMPLES_NACIONAL
            Dictionary<string, object> pTrb = new Dictionary<string, object>();
            pTrb["cod"] = tpRbsn;
            pTrb["data"] = dataSim;
            var trbRow = DbOficial.QueryFirstOrDefault(@"
                SELECT * FROM TIPO_RECEITA_BRUTA_SIMPLES_NACIONAL
                WHERE TRBS_CD = :cod AND TRBS_VOCABULARIO_REGIME IS NULL
                  AND :data BETWEEN TRBS_INICIO_VIGENCIA AND COALESCE(TRBS_FIM_VIGENCIA, :data)
                LIMIT 1", pTrb);

            bool compoeReceita = trbRow == null || Convert.ToInt64(trbRow["TRBS_IN_COMPOE_RECEITA"] ?? 1L) != 0;
            bool isCompoeReceita = trbRow != null && Convert.ToInt64(trbRow["TRBS_IN_IS_COMPOE_RECEITA"] ?? 0L) != 0;
            decimal fatorReceita = trbRow != null ? ArredondamentoSN.ToDecimal(trbRow["TRBS_FATOR_RECEITA"], 1m) : 1m;
            bool pendSuspTrb = trbRow != null && Convert.ToInt64(trbRow["TRBS_IN_PENDENTE_SUSPENSO"] ?? 0L) != 0;
            string tpRbsnDesc = trbRow != null ? Convert.ToString(trbRow["TRBS_DESCRICAO"]) : "Receita bruta - interna";

            // 4. Atividade do Simples Nacional (cAtivSN)
            string cativUso = (p.CAtivSnPadrao ?? "01").Trim().PadLeft(2, '0');
            Dictionary<string, object> pAtiv = new Dictionary<string, object>();
            pAtiv["cod"] = cativUso;
            pAtiv["data"] = dataSim;
            var ativRow = DbOficial.QueryFirstOrDefault(@"
                SELECT * FROM ATIVIDADE_SIMPLES_NACIONAL
                WHERE ATSN_CATIVSN = :cod
                  AND :data BETWEEN ATSN_INICIO_VIGENCIA AND COALESCE(ATSN_FIM_VIGENCIA, :data)
                LIMIT 1", pAtiv);

            string anexoRotulo = ativRow != null ? Convert.ToString(ativRow["ATSN_ROTULO"]) : "I";
            string ativDesc = ativRow != null ? Convert.ToString(ativRow["ATSN_DESCRICAO"]) : "Revenda/Venda de mercadorias";
            bool ativNaoTrib = ativRow != null && Convert.ToInt64(ativRow["ATSN_IN_NAO_TRIBUTAVEL"] ?? 0L) != 0;

            // Verifica admissibilidade de cAtivSN no tpDoc (ex: 55/65 -> 01..04, 90)
            if (ativRow != null)
            {
                Dictionary<string, object> pAdm = new Dictionary<string, object>();
                pAdm["atsn_id"] = Convert.ToInt64(ativRow["ATSN_ID"]);
                pAdm["mod"] = item.Modelo;
                pAdm["data"] = dataSim;
                var temVincDoc = DbOficial.QueryFirstOrDefault(@"
                    SELECT 1 FROM TIPO_DFE_ATIVIDADE_SIMPLES_NACIONAL tda
                    WHERE tda.TDAS_ATSN_ID = :atsn_id
                      AND :data BETWEEN tda.TDAS_INICIO_VIGENCIA AND COALESCE(tda.TDAS_FIM_VIGENCIA, :data)
                    LIMIT 1", pAdm);
                if (temVincDoc != null)
                {
                    var admDoc = DbOficial.QueryFirstOrDefault(@"
                        SELECT 1 FROM TIPO_DFE_ATIVIDADE_SIMPLES_NACIONAL tda
                        JOIN TIPO_DFE td ON td.TPDF_ID = tda.TDAS_TPDF_ID
                        WHERE tda.TDAS_ATSN_ID = :atsn_id AND td.TPDF_TIPO = :mod
                          AND :data BETWEEN tda.TDAS_INICIO_VIGENCIA AND COALESCE(tda.TDAS_FIM_VIGENCIA, :data)
                        LIMIT 1", pAdm);
                    if (admDoc == null)
                    {
                        avisos.Add(string.Format("Aviso NT 2026.005: Atividade cAtivSN {0} ({1}) usualmente vinculada a outro modelo de DF-e (documento atual: modelo {2}).", cativUso, anexoRotulo, item.Modelo));
                    }
                }
            }

            // 5. Cálculo Puro conforme SimplesNacionalCalculoService.calcularItem (NT 2026.005)
            decimal vIs = item.XmlVIs;
            decimal vRbsnItem = compoeReceita
                ? ArredondamentoSN.ArredondarValorFiscal(baseSnBruta + (isCompoeReceita ? vIs : 0m))
                : 0m;

            string estadoItem = "CALCULADO";
            decimal pIbsAplicada = ativNaoTrib ? 0m : p.PIbsSn;
            decimal pCbsAplicada = ativNaoTrib ? 0m : p.PCbsSn;

            // Pipeline de Compra Governamental (arts. 372 e 473 LC 214/2025; NT 2026.005 seção 5.3.3)
            if (p.TpEnteGov.HasValue && !ativNaoTrib)
            {
                if (p.TpEnteGov.Value == 1)
                {
                    // União: pCBS' = pCBS + pIBS; pIBS' = 0
                    pCbsAplicada = pCbsAplicada + pIbsAplicada;
                    pIbsAplicada = 0m;
                }
                else if (p.TpEnteGov.Value >= 2 && p.TpEnteGov.Value <= 4)
                {
                    decimal f = BuscarFatorTransicaoCompraGov(dataSim);
                    decimal pIbsOrig = pIbsAplicada;
                    decimal pCbsOrig = pCbsAplicada;
                    pIbsAplicada = pIbsOrig + (f * pCbsOrig);
                    pCbsAplicada = (1m - f) * pCbsOrig;
                }
            }

            decimal vBC_SN = 0m;
            decimal vIbsDevido = 0m, vIbsPendSusp = 0m;
            decimal vCbsDevido = 0m, vCbsPendSusp = 0m;
            decimal totalTributosSN = 0m;
            string memoriaCalculoSN;

            if (possuiAjuste)
            {
                estadoItem = "NAO_IMPLEMENTADO";
                memoriaCalculoSN = "VSN-027: Tratamento com ajuste ainda não implementado para cClassTrib " + cclassUso + ".";
            }
            else if (!calculaTributos)
            {
                estadoItem = "NAO_CALCULADO";
                pIbsAplicada = 0m;
                pCbsAplicada = 0m;
                memoriaCalculoSN = string.Format("Regime '{0}': apuração de IBS/CBS fora do DAS (somente receita bruta vRBSNitem = R$ {1}).",
                    regimeDescricao, ArredondamentoSN.FormatarMoedaBR(vRbsnItem));
            }
            else
            {
                vBC_SN = ArredondamentoSN.ArredondarValorFiscal(vRbsnItem * fatorReceita);

                decimal valIbsBruto = (fatorReceita == 0m) ? 0m
                    : ArredondamentoSN.ArredondarValorFiscal(vRbsnItem * fatorReceita * ArredondamentoSN.PercentualParaFracao(pIbsAplicada));
                decimal valCbsBruto = (fatorReceita == 0m) ? 0m
                    : ArredondamentoSN.ArredondarValorFiscal(vRbsnItem * fatorReceita * ArredondamentoSN.PercentualParaFracao(pCbsAplicada));

                if (geraIbs)
                    RepartirPorRegime(destDevido, destPend, valIbsBruto, pendSuspTrb, out vIbsDevido, out vIbsPendSusp);
                else
                    pIbsAplicada = 0m;

                RepartirPorRegime(destDevido, destPend, valCbsBruto, pendSuspTrb, out vCbsDevido, out vCbsPendSusp);

                totalTributosSN = vIbsDevido + vCbsDevido + vIs;

                string memCbs = string.Format(
                    "CBS-SN: Receita bruta R$ {0} ({1}), BC R$ {2}, alíquota {3}%, devido R$ {4}, pend./susp. R$ {5}.",
                    ArredondamentoSN.FormatarMoedaBR(vRbsnItem), tpRbsnDesc,
                    ArredondamentoSN.FormatarMoedaBR(vBC_SN), ArredondamentoSN.FormatarPercentualBR(pCbsAplicada),
                    ArredondamentoSN.FormatarMoedaBR(vCbsDevido), ArredondamentoSN.FormatarMoedaBR(vIbsPendSusp + vCbsPendSusp > 0 ? vCbsPendSusp : 0m)
                );
                string memIbs = geraIbs
                    ? string.Format(" IBS-SN: alíquota {0}%, devido R$ {1}, pend./susp. R$ {2}.",
                        ArredondamentoSN.FormatarPercentualBR(pIbsAplicada),
                        ArredondamentoSN.FormatarMoedaBR(vIbsDevido),
                        ArredondamentoSN.FormatarMoedaBR(vIbsPendSusp))
                    : " IBS fora do DAS (CRT=2 Sublimite).";
                memoriaCalculoSN = memCbs + memIbs;
            }

            // 6. Bloco 3: Recálculo sobre o Preço Líquido Desonerado aplicando as alíquotas efetivas SN
            decimal vbcLiqSN = ArredondamentoSN.ArredondarValorFiscal(precoLiquidoDesonerado * fatorReceita);
            decimal vCbsLiqSN = (!calculaTributos || fatorReceita == 0m) ? 0m
                : ArredondamentoSN.ArredondarValorFiscal(precoLiquidoDesonerado * fatorReceita * ArredondamentoSN.PercentualParaFracao(pCbsAplicada));
            decimal vIbsLiqSN = (!calculaTributos || !geraIbs || fatorReceita == 0m) ? 0m
                : ArredondamentoSN.ArredondarValorFiscal(precoLiquidoDesonerado * fatorReceita * ArredondamentoSN.PercentualParaFracao(pIbsAplicada));
            if (pendSuspTrb || destDevido != "DEVIDO") { vCbsLiqSN = 0m; vIbsLiqSN = 0m; }

            decimal aliqIpiFrac = ArredondamentoSN.PercentualParaFracao(item.PIpi);
            decimal r27VlIpiBruto = ArredondamentoSN.ArredondarValorFiscal(vRbsnItem * aliqIpiFrac);
            decimal r27PrecoTotalBruto = ArredondamentoSN.ArredondarValorFiscal(vRbsnItem + r27VlIpiBruto + totalTributosSN);

            decimal r27LiqVlIpi = ArredondamentoSN.ArredondarValorFiscal(precoLiquidoDesonerado * aliqIpiFrac);
            decimal r27LiqPrecoTotal = ArredondamentoSN.ArredondarValorFiscal(precoLiquidoDesonerado + r27LiqVlIpi + vCbsLiqSN + vIbsLiqSN + vIs);

            decimal atualValorTotalNF = ArredondamentoSN.ArredondarValorFiscal(baseSnBruta + item.VIi + item.VIpi + item.VIcmsST + item.VFcpST);
            decimal varLiqVsAtualRs = r27LiqPrecoTotal - atualValorTotalNF;
            decimal varLiqVsAtualPct = atualValorTotalNF > 0m ? Math.Round(varLiqVsAtualRs / atualValorTotalNF, 4, MidpointRounding.ToEven) : 0m;

            string descNcm = "NCM não informada";
            if (!string.IsNullOrEmpty(item.Ncm))
            {
                var rN = DbOficial.QueryFirstOrDefault("SELECT NCM_DESCRICAO FROM NCM WHERE NCM_CD = ? ORDER BY NCM_INICIO_VIGENCIA DESC LIMIT 1", null, item.Ncm);
                descNcm = rN != null ? Convert.ToString(rN["NCM_DESCRICAO"]) : "NCM não localizada";
            }

            string chaveBase = !string.IsNullOrEmpty(item.ChaveNFe)
                ? item.ChaveNFe
                : string.Format("{0}_{1}_{2}", item.EmitCnpjCpf, item.Serie, item.NumeroNF);

            Dictionary<string, object> reg = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            reg["chave_unica_item"] = chaveBase + "_" + item.NItem;
            reg["arquivo_origem"] = item.ArquivoOrigem;
            reg["chave_nfe"] = item.ChaveNFe;
            reg["modelo"] = item.Modelo;
            reg["serie"] = item.Serie;
            reg["numero_nf"] = item.NumeroNF;
            reg["data_emissao"] = item.DataEmissao;
            reg["natureza_operacao"] = item.NaturezaOperacao;
            reg["emit_cnpj_cpf"] = item.EmitCnpjCpf;
            reg["emit_nome"] = item.EmitNome;
            reg["emit_uf"] = item.EmitUF;
            reg["emit_crt_xml"] = item.EmitCrtXml;
            reg["dest_cnpj_cpf"] = item.DestCnpjCpf;
            reg["dest_nome"] = item.DestNome;
            reg["dest_uf"] = item.DestUF;
            reg["dest_municipio"] = item.DestMunicipio;

            reg["n_item"] = item.NItem;
            reg["c_prod"] = item.CProd;
            reg["x_prod"] = item.XProd;
            reg["inf_ad_prod"] = item.InfAdProd;
            reg["ncm"] = item.Ncm;
            reg["ncm_descricao_rfb"] = descNcm;
            reg["cfop"] = item.Cfop;
            reg["u_com"] = item.UCom;
            reg["q_com_xml"] = item.QCom;
            reg["v_un_com_xml"] = item.VUnCom;

            // Metadados Oficiais Simples Nacional
            reg["data_simulacao_sn"] = dataSim;
            reg["regime_sn_codigo"] = regimeCodigo;
            reg["regime_sn_descricao"] = regimeDescricao;
            reg["cativ_sn"] = cativUso;
            reg["anexo_sn"] = anexoRotulo;
            reg["atividade_sn_descricao"] = ativDesc;
            reg["cclasstrib_sn"] = cclassUso;
            reg["cclasstrib_descricao"] = Convert.ToString(cltrRow["CLTR_DESCRICAO"] ?? "");
            reg["tp_rbsn"] = tpRbsn;
            reg["tp_rbsn_descricao"] = tpRbsnDesc;
            reg["fator_receita_sn"] = fatorReceita;
            reg["estado_item_sn"] = estadoItem;
            reg["avisos_sn"] = string.Join(" | ", avisos.ToArray());
            reg["memoria_calculo_sn"] = memoriaCalculoSN;

            // Bloco 1: Regime Atual (XML)
            reg["item_codigo_sim"] = !string.IsNullOrEmpty(item.XProd) ? item.XProd : item.CProd;
            reg["cst_icms_sim"] = item.CstIcmsCompleto;
            reg["atual_preco_liquido"] = precoLiquidoDesonerado;
            reg["atual_qtde"] = 1m;
            reg["atual_preco_bruto"] = baseSnBruta;
            reg["atual_aliq_icms"] = ArredondamentoSN.PercentualParaFracao(item.PIcms);
            reg["atual_vl_icms"] = item.VIcms;
            reg["atual_aliq_ipi"] = aliqIpiFrac;
            reg["atual_vl_ipi"] = item.VIpi;
            reg["atual_aliq_pis"] = ArredondamentoSN.PercentualParaFracao(item.PPis);
            reg["atual_vl_pis"] = item.VPis;
            reg["atual_aliq_cofins"] = ArredondamentoSN.PercentualParaFracao(item.PCofins);
            reg["atual_vl_cofins"] = item.VCofins;
            reg["atual_preco_total_liq"] = ArredondamentoSN.ArredondarValorFiscal(precoLiquidoDesonerado + item.VIpi);
            reg["atual_valor_total_nf_item"] = atualValorTotalNF;

            // Bloco 2: Regime 2027 - Simples Nacional Oficial (NT 2026.005 sobre vRBSNitem)
            reg["sn_vrbsn_item"] = vRbsnItem;
            reg["sn_vbc"] = vBC_SN;
            reg["sn_qtde"] = 1m;
            reg["sn_p_cbs_frac"] = ArredondamentoSN.PercentualParaFracao(pCbsAplicada);
            reg["sn_v_cbs"] = vCbsDevido;
            reg["sn_v_cbs_pend_susp"] = vCbsPendSusp;
            reg["sn_p_ibs_frac"] = ArredondamentoSN.PercentualParaFracao(pIbsAplicada);
            reg["sn_v_ibs"] = vIbsDevido;
            reg["sn_v_ibs_pend_susp"] = vIbsPendSusp;
            reg["sn_v_pend_susp_total"] = vCbsPendSusp + vIbsPendSusp;
            reg["sn_total_item_tributos"] = totalTributosSN;
            reg["sn_preco_total_bruto"] = r27PrecoTotalBruto;

            // Bloco 3: Regime 2027 - Simples Nacional (Recálculo sobre Preço Líquido)
            reg["sn_liq_preco_liquido"] = precoLiquidoDesonerado;
            reg["sn_liq_vbc"] = vbcLiqSN;
            reg["sn_liq_qtde"] = 1m;
            reg["sn_liq_vl_ipi"] = r27LiqVlIpi;
            reg["sn_liq_p_cbs_frac"] = ArredondamentoSN.PercentualParaFracao(pCbsAplicada);
            reg["sn_liq_v_cbs"] = vCbsLiqSN;
            reg["sn_liq_p_ibs_frac"] = ArredondamentoSN.PercentualParaFracao(pIbsAplicada);
            reg["sn_liq_v_ibs"] = vIbsLiqSN;
            reg["sn_liq_preco_total"] = r27LiqPrecoTotal;

            reg["variacao_liq_vs_atual_rs"] = varLiqVsAtualRs;
            reg["variacao_liq_vs_atual_pct"] = varLiqVsAtualPct;

            return reg;
        }

        public void Dispose()
        {
            if (DbOficial != null) { DbOficial.Dispose(); DbOficial = null; }
        }
    }
}
