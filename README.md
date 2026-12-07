# 🧮 Calculadora RTC — Simples Nacional (NF-e / NFC-e)

<p align="center">
  <img src="Logo.jpeg" alt="HeavyScan — Calculadora RTC Simples Nacional" width="320" />
</p>

![Platform](https://img.shields.io/badge/Platform-Windows_x64_Portable-06343b?style=for-the-badge&logo=windows&logoColor=white)
![Language](https://img.shields.io/badge/C%23-.NET_Framework_4.x_(csc.exe)-059669?style=for-the-badge&logo=dotnet&logoColor=white)
![Standard](https://img.shields.io/badge/Simples_Nacional-NT_2026.005_v1.00_%7C_LC_123_%26_214-0f766e?style=for-the-badge)
![Database](https://img.shields.io/badge/SQLite_RTC-Base_Oficial_V0074_%2B_winsqlite3-1d4ed8?style=for-the-badge&logo=sqlite&logoColor=white)
![Exports](https://img.shields.io/badge/Exports-Excel_(.XLSX)_3_Abas_%7C_CSV_%7C_CLI-6d28d9?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-0b132b?style=for-the-badge)

Aplicação desktop portátil **zero-instalação** para **Windows x64** baseada nas métricas e tabelas normativas oficiais do repositório [`ReceitaFederal/calculadora-rtc-simples-nacional`](https://github.com/ReceitaFederal/calculadora-rtc-simples-nacional) (**Nota Técnica 2026.005 v1.00 — LC 123/2006, LC 214/2025 e LC 227/2026**).

Permite importar múltiplos arquivos `.XML`, pacotes `.ZIP` ou pastas inteiras de **NF-e (modelo 55)** e **NFC-e (modelo 65)** emitidas por optantes do **Simples Nacional**, consolidando a apuração oficial de **Receita Bruta (`vRBSN`)**, **CBS-SN (`vCBSSN`)**, **IBS-SN (`vIBSSN`)** e tributos pendentes/suspensos em um **banco SQLite acumulativo** local e exportando planilhas executivas **Excel (`.xlsx`)** com fórmulas dinâmicas auditáveis.

> 📦 **Executável Portátil Pronto para Uso:** baixe `CalculadoraRTC_SimplesNacional.exe` (ou `.zip`) diretamente na seção **[Releases](../../releases)** — não requer instalação de runtime externo, drivers ou bibliotecas adicionais.

---

## 🖼️ Demonstração Visual (Exemplos)

### 1. Painel Principal — Apuração de Itens no Simples Nacional, Presets de Anexo e Memória NT 2026.005
![Painel Principal Simples Nacional](docs/images/01_painel_simples_nacional.png)

### 2. Resumo Consolidado por NF-e — Comparativo Multi-Regime (`CRT=1`, `CRT=2`, Exportação e Governo)
![Resumo Consolidado por NF-e](docs/images/02_resumo_consolidado_nfe.png)

### 3. Catálogos Normativos Embarcados `cAtivSN` (Anexos I a V + Fator R) e `tpRBSN` (`V0074`)
![Catálogos Oficiais cAtivSN e tpRBSN](docs/images/03_catalogos_cativsn_tprbsn.png)

### 4. Automação Headless via CLI (`--cli`) e Planilha Executiva `Sim. RT - Simples Nacional` (`.XLSX`)
![CLI e Planilha Sim. RT SN](docs/images/04_cli_e_planilha_sim_rt_sn.png)

---

## 🚀 Principais Recursos & Módulos

- **Tabelas Normativas Embarcadas do Simples Nacional (`calculadora-pro.db.gz` — `V0074`):**
  - Carrega offline as **15 atividades oficiais `cAtivSN`** (`01` a `14` e `90` — Anexos I a V com e sem Fator R), `TIPO_RECEITA_BRUTA_SIMPLES_NACIONAL` (`tpRBSN`), `ENQUADRAMENTO_REGIME_SIMPLES_NACIONAL` e redutores de transição para compras governamentais.
- **Motor Oficial NT 2026.005 v1.00 (`MotorSimplesNacionalRtc.cs`):**
  - Mapeamento automático `cClassTrib` → `tpRBSN`, apuração item a item de `vRBSNitem`, `vBC`, `vCBSSN` e `vIBSSN` (valores devidos vs. pendentes/suspensos) com política numérica oficial **`ROUND_HALF_EVEN`** (ABNT NBR 5891).
  - Cálculo comparativo simultâneo de precificação 2027 sobre a **Base Receita Bruta** e sobre o **Preço Líquido Desonerado**.
- **Suporte Completo aos Enquadramentos do Simples Nacional:**
  - `SN_PLENO` (`CRT=1` — apuração de CBS e IBS dentro do DAS).
  - `SN_SUBLIMITE` (`CRT=2` — sublimite estadual/municipal com apuração de CBS no Simples).
  - `PENDENTE` (`CRT=3` + `tpRegimeIBSCBS=2` — opção pelo Simples pendente de deferimento, destacando valores suspensos).
  - `FORA DO DAS / REGIME REGULAR` (`tpRegimeIBSCBS=1` — optante pelo recolhimento regular de IBS/CBS com manutenção de créditos B2B).
  - **Compra Governamental** (`tpEnteGov` `1-União`, `2-Estado`, `3-DF`, `4-Município`).
- **Recálculo Instantâneo & Persistência SQLite Nativa (`WinsqliteInterop.cs`):**
  - Altere `CRT`, `cAtivSN`, `pCBSSN`, `pIBSSN` ou `cClassTrib` (ou aplique os presets **Exemplo RFB**, **Anexo I Comércio** e **Anexo III Serviços**) para recalcular todo o banco instantaneamente sem reenviar os XMLs.
- **Exportação Excel (`.xlsx`) Multi-Abas com Fórmulas Dinâmicas:**
  - Gera arquivo `.xlsx` OpenXML nativo com **3 abas** (`Sim. RT - Simples Nacional`, `Banco de Dados Consolidado` e `Resumo por NF-e`) + exportação `.csv`.

---

## 🏗️ Arquitetura do Projeto

```text
calculadora-rtc-simples-nacional/
├── compilar_exe_simples_nacional.bat               # Script de compilação nativa Windows x64 via csc.exe (.NET 4.x)
├── Logo.jpeg                                       # Emblema institucional embarcado na aba Sobre
├── .gitignore                                      # Proteção contra versionamento de XMLs, XLSX, CSVs, DBs e binários locais
├── LICENSE                                         # Licença MIT
├── app_csharp/
│   ├── WinsqliteInterop.cs                         # Interoperabilidade P/Invoke nativa com winsqlite3.dll do Windows 10/11
│   ├── app_icon.ico                                # Ícone Win32 do executável portátil
│   └── calculadora-pro.db.gz                       # Base normativa oficial Receita Federal V0074 compactada (GZip)
├── app_csharp_sn/
│   ├── JanelaPrincipalSNProgram.cs                 # Interface WinForms (4 abas, 6 KPIs, presets SN) + Entrypoint CLI (--cli)
│   ├── MotorSimplesNacionalRtc.cs                  # Motor fiscal NT 2026.005 v1.00 (cAtivSN, tpRBSN, ROUND_HALF_EVEN)
│   └── RepositorioExportadorSN.cs                  # Banco SQLite acumulativo + Gerador OpenXML (.xlsx) de 3 abas e .csv
└── docs/
    └── images/                                     # Capturas de tela reais sanitizadas (1366x960)
        ├── 01_painel_simples_nacional.png
        ├── 02_resumo_consolidado_nfe.png
        ├── 03_catalogos_cativsn_tprbsn.png
        └── 04_cli_e_planilha_sim_rt_sn.png
```

---

## 💻 Requisitos de Sistema / System Requirements

### 🇧🇷 Português (BR) — Configuração Mínima & Recomendada

A **Calculadora RTC — Simples Nacional** é compilada em executável único leve sem dependências externas, escalando desde consultas pontuais até auditorias contábeis de grandes lotes de NF-e/NFC-e:

| Recurso | 🟢 Mínimo (Empresas ME/EPP / Simulação Individual) | 🟡 Intermediário (Escritórios Contábeis / Multi-Clientes) | 🔵 Recomendado (Processamento Massivo NFC-e/NF-e via CLI) |
| :--- | :--- | :--- | :--- |
| **CPU** | **1 vCPU / Dual-Core** (`x86_64` 1.6 GHz+) | **2 a 4 vCPUs** (`x86_64`) | **4+ vCPUs** (`x86_64` para lotes extensos de XMLs/ZIPs) |
| **Memória RAM** | **512 MB livres** (consumo do app ~40–80 MB) | **2 GB a 4 GB RAM** | **8 GB+ RAM** |
| **Armazenamento (SSD)** | **50 MB livres** (executável ~1,8 MB + banco SQLite) | **1 GB livre** (bancos `.db` separados por CNPJ e planilhas) | **5 GB+ SSD NVMe** (alto volume de cupons NFC-e modelo 65) |
| **GPU (Opcional)** | Não necessária | Não necessária | Não necessária (100% CPU-bound) |
| **Sistema Operacional** | Windows 10 `x64` (1607+) ou Windows 11 `x64` | Windows 10 / 11 `x64` ou Windows Server 2019+ | Windows 11 `x64` ou Windows Server 2022+ |

#### 📦 Consumo por Componente da Arquitetura
- **Interface Gráfica WinForms & Catálogos `V0074` (`JanelaPrincipalSNProgram.cs`):** ~40 MB a 80 MB de RAM com renderização `DoubleBuffered`.
- **Motor Fiscal Simples Nacional (`MotorSimplesNacionalRtc.cs`):** processamento streaming de XMLs e pacotes `.zip` com consumo incremental < 25 MB.
- **Persistência SQLite (`WinsqliteInterop.cs` via `winsqlite3.dll`) & Exportador OpenXML (`RepositorioExportadorSN.cs`):** transações em lote de alta velocidade (~15 MB de buffer).
- **Modo CLI Headless (`--cli`):** ~30 MB a 55 MB de RAM em execução automatizada.

#### 🛠️ Dependências de Software
- **Execução do Binário Portátil (`CalculadoraRTC_SimplesNacional.exe`):** **Zero instalação externa** — utiliza apenas o `.NET Framework 4.x` e a `winsqlite3.dll` nativos do Windows 10/11 e Server 2019+.
- **Compilação a partir do Código-Fonte (`compilar_exe_simples_nacional.bat`):** `csc.exe` nativo do Windows (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).

### 🇺🇸 English — Minimum & Recommended Configuration

Compiled as a self-contained native Windows executable leveraging built-in `.NET Framework 4.x` and `winsqlite3.dll`, **Calculadora RTC — Simples Nacional** operates across three hardware profiles:

| Resource | 🟢 Minimum (Small Business / Single User) | 🟡 Intermediate (Accounting Firms / Multi-Tenant DBs) | 🔵 Recommended (High-Volume NF-e/NFC-e CLI Batching) |
| :--- | :--- | :--- | :--- |
| **CPU** | **1 vCPU / Dual-Core** (`x86_64` 1.6 GHz+) | **2 to 4 vCPUs** (`x86_64`) | **4+ vCPUs** (`x86_64` for large `.zip` XML archives) |
| **RAM** | **512 MB free** (app footprint ~40–80 MB) | **2 GB to 4 GB RAM** | **8 GB+ RAM** |
| **Storage (SSD)** | **50 MB free** (~1.8 MB `.exe` + local SQLite DB) | **1 GB free** (per-client `.db` files & `.xlsx` reports) | **5 GB+ NVMe SSD** (high-volume retail NFC-e datasets) |
| **GPU (Optional)** | Not required | Not required | Not required (100% CPU-bound) |
| **Operating System** | Windows 10 `x64` (1607+) or Windows 11 `x64` | Windows 10 / 11 `x64` or Windows Server 2019+ | Windows 11 `x64` or Windows Server 2022+ |

#### 📦 Resource Usage by Architecture Component
- **WinForms UI & Embedded `V0074` Catalogs (`JanelaPrincipalSNProgram.cs`):** ~40 MB to 80 MB RAM steady state.
- **Simples Nacional Tax Engine (`MotorSimplesNacionalRtc.cs`):** < 25 MB transient memory while streaming XMLs and `.zip` bundles.
- **OS-Native SQLite & OpenXML Exporter (`WinsqliteInterop.cs`, `RepositorioExportadorSN.cs`):** ~15 MB transactional buffer.
- **Headless CLI Mode (`--cli`):** ~30 MB to 55 MB RAM without loading GUI windows.

#### 🛠️ Software Dependencies
- **Portable Binary Execution (`CalculadoraRTC_SimplesNacional.exe`):** **Zero external dependencies** — uses built-in Windows `.NET Framework 4.x` and `C:\Windows\System32\winsqlite3.dll`.
- **Source Compilation (`compilar_exe_simples_nacional.bat`):** Windows built-in `csc.exe` (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).

---

## ⚡ Instalação, Compilação e Execução

### Opção 1 — Uso Direto (Executável Portátil)
1. Baixe `CalculadoraRTC_SimplesNacional.exe` na seção **[Releases](../../releases)**.
2. Execute o arquivo em qualquer pasta (o banco `banco_simples_nacional.db` é criado automaticamente).
3. Importe arquivos `.XML`, pacotes `.ZIP` ou pastas de NF-e/NFC-e, ajuste `CRT` / `cAtivSN` / alíquotas efetivas do DAS e clique em **`Exportar Excel (.XLSX)`**.

### Opção 2 — Clonar e Compilar Nativamente no Windows (`csc.exe`)

```bat
git clone https://github.com/heavyscan/calculadora-rtc-simples-nacional.git
cd calculadora-rtc-simples-nacional
compilar_exe_simples_nacional.bat
CalculadoraRTC_SimplesNacional.exe
```

---

## 🖥️ Uso via CLI & Automação em Lote

Ideal para processamento contábil em lote de pacotes `.zip` ou diretórios de NF-e (modelo 55) e NFC-e (modelo 65):

```powershell
.\CalculadoraRTC_SimplesNacional.exe --cli "C:\Fiscal\Lote_NFe_SN.zip" `
  --db "banco_simples_nacional.db" `
  --xlsx "Resultado_Sim_SN.xlsx" `
  --crt 1 `
  --cativ 01 `
  --pcbs 0.80 `
  --pibs 1.25
```

| Parâmetro CLI | Descrição |
| :--- | :--- |
| `--cli <caminho>` | Arquivo `.xml`, pacote `.zip` ou diretório contendo XMLs de NF-e / NFC-e |
| `--db <arquivo.db>` | Banco SQLite acumulativo onde os itens serão gravados/atualizados |
| `--xlsx <arquivo.xlsx>` | Gera a planilha OpenXML de 3 abas (`Sim. RT - Simples Nacional`, `Banco de Dados Consolidado` e `Resumo por NF-e`) |
| `--crt <1\|2\|3>` | Código de Regime Tributário (`1` = Simples Pleno, `2` = Sublimite, `3` = Opção Pendente / Regular) |
| `--cativ <01..14\|90>` | Código oficial da atividade no Simples Nacional (`cAtivSN` — Anexos I a V) |
| `--pcbs <percentual>` | Percentual efetivo de partilha da CBS no Simples Nacional (`pCBSSN`) |
| `--pibs <percentual>` | Percentual efetivo de partilha do IBS no Simples Nacional (`pIBSSN`) |

---

## 📄 Licença

Distribuído sob a licença **MIT**. Consulte o arquivo [LICENSE](LICENSE) para mais detalhes.
