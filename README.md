# Calculadora RTC — Simples Nacional (NF-e / NFC-e)

Aplicação desktop portátil para Windows x64 (**sem necessidade de instalação**) baseada nas métricas oficiais do repositório [`ReceitaFederal/calculadora-rtc-simples-nacional`](https://github.com/ReceitaFederal/calculadora-rtc-simples-nacional) (**NT 2026.005 v1.00 — LC 123/2006, LC 214/2025 e LC 227/2026**).

Permite importar múltiplos arquivos `.XML` (ou `.ZIP` / pastas) de **NF-e (modelo 55)** e **NFC-e (modelo 65)**, consolidando os cálculos oficiais do Simples Nacional em um **banco SQLite acumulativo** e exportando planilhas **Excel (`.xlsx`)**.

## Download (Executável Portátil)

Baixe o executável pronto (`CalculadoraRTC_SimplesNacional.exe` ou `CalculadoraRTC_SimplesNacional.zip`) na seção **[Releases](../../releases)** — não requer instalação. Ao executar, ele cria automaticamente o banco local `banco_simples_nacional.db`.

## Recursos Principais

- **Tabelas Oficiais do Simples Nacional (`V0074`)**: 15 atividades `cAtivSN` (`01`..`14`, `90` — Anexos I a V), enquadramentos de regime, `TIPO_RECEITA_BRUTA_SIMPLES_NACIONAL` (`tpRBSN`) e tabela de transição de compras governamentais.
- **Regras Oficiais NT 2026.005 v1.00**: mapeamento `cClassTrib` → `tpRBSN`, cálculo de `vRBSNitem`, `vBC`, `vCBSSN` e `vIBSSN` (devidos vs. pendentes/suspensos) com arredondamento `ROUND_HALF_EVEN`.
- **Enquadramentos Suportados**: `SN_PLENO` (`CRT=1`), `SN_SUBLIMITE` (`CRT=2`), `PENDENTE` (`CRT=3` + `tpRegimeIBSCBS=2`), `SOMENTE_RECEITA` (`tpRegimeIBSCBS=1`) e **Compra Governamental** (`tpEnteGov` União/Estados/DF/Municípios).
- **Exportação Excel (`.xlsx`) Nativa**: 3 abas (`Sim. RT - Simples Nacional` com fórmulas dinâmicas, `Banco de Dados Consolidado` e `Resumo por NF-e`) + `.CSV`.
- **Uso via CLI**:
  ```powershell
  .\CalculadoraRTC_SimplesNacional.exe --cli "caminho\nota.xml" --db "banco_simples_nacional.db" --xlsx "Resultado_Sim_SN.xlsx" --crt 1 --cativ 01 --pcbs 2.75 --pibs 1.25
  ```

## Compilação Nativa (Windows x64)

Requer apenas o .NET Framework 4.x nativo do Windows (`csc.exe`):
```bat
compilar_exe_simples_nacional.bat
```

## Autor

- **Desenvolvedor:** Luiz Eduardo E. de Souza
- **Contato:** luizeduardoesouza@gmail.com
- **Licença:** MIT
