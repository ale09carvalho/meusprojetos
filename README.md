# Controle de Banco de Horas

Aplicação web para lançar manualmente os horários do comprovante de ponto e acompanhar o **banco de horas** (saldo a favor ou em dívida).

Repositório: [github.com/ale09carvalho/meusprojetos](https://github.com/ale09carvalho/meusprojetos)

---

## Visão geral do sistema

O sistema permite registrar, por dia, as quatro marcações típicas do ponto eletrônico:

1. Entrada  
2. Saída para almoço  
3. Retorno do almoço  
4. Saída  

Com base nesses horários, o app calcula as horas trabalhadas, o saldo do dia e o saldo acumulado do banco.

| Item | Valor padrão |
|------|----------------|
| Expediente | 08:00 – 18:00 |
| Almoço | 1 hora (referência 12:00 – 13:00) |
| Meta diária | **8 horas** (480 minutos) |

---

## Regras de cálculo

```text
Horas trabalhadas (expediente integral) = (saída − entrada) − 1h de almoço
Saldo do dia                            = horas trabalhadas − 8h
Banco de horas                          = soma dos saldos de todos os dias
```

No expediente integral o almoço conta sempre **1 hora**, mesmo quando o ponto registra um intervalo maior ou menor. Os horários lançados permanecem como foram registrados.

| Resultado | Significado |
|-----------|-------------|
| Saldo positivo | Horas a favor |
| Saldo negativo | Horas em dívida |
| Saldo zero | Jornada completa (meta atingida) |

**Exemplo:** entrada `08:00`, almoço `12:00`–`13:00`, saída `19:00`  
→ trabalhadas = 10h → saldo do dia = **+2h**

### Sextas-feiras (manhã presencial · tarde home office)

Nas sextas, só a **manhã presencial** é lançada (entrada e saída). A tarde é expediente de **home office** fixo (padrão `13:00`–`17:00`, 4h), contabilizado automaticamente:

```text
Horas trabalhadas (sexta) = (saída manhã − entrada) + 4h de home office
Saldo do dia              = horas trabalhadas − 8h
```

A observação padrão das sextas é preenchida automaticamente:
`Sexta: manhã presencial · tarde home office (VPN) 13:00–17:00 — ADT DOC Nº xx / BI DEC Nº xx`

### Dias que não entram no banco de horas

| Situação | Como aparece | Efeito no saldo |
|----------|--------------|-----------------|
| **A lançar** | Dia útil criado automaticamente, sem horários | Não conta até ser lançado |
| **Dispensa médica** | "A justificar" (sem anexo) ou "Justificado" (com atestado) | Não conta |
| **Feriado** | "Feriado — sem expediente" | Não conta |
| **Saída antecipada justificada** | Mostra o saldo devedor riscado com "abonado" | O saldo devedor **não** é descontado (horas extras continuam contando) |

---

## Funcionalidades

- Visualizar saldo total do banco de horas  
- Histórico com todos os dias úteis desde a data inicial (criados automaticamente para lançar)  
- Cor de fundo leve diferente para cada mês no histórico  
- Lançar e editar os horários do dia  
- Regime de sexta-feira: manhã presencial + tarde home office fixa  
- Dispensa médica com justificativa e anexo (PDF, JPG ou PNG, até 5 MB)  
- **Um único atestado para todo o período**: informe "Atestado válido até" e o mesmo anexo justifica todos os dias úteis do período  
- Saída antecipada justificada: exibe quanto ficou devendo, sem descontar do banco  
- Feriados sem expediente configuráveis  
- Ver e excluir anexos (quando o anexo cobre um período, é excluído de todos os dias do período)  
- Validação da ordem dos horários e bloqueio de dois registros na mesma data  
- Não é possível excluir dias do histórico (os dias úteis são sempre mantidos)  

---

## Stack tecnológica

| Camada | Tecnologia |
|--------|------------|
| Linguagem | **C#** |
| Framework | **ASP.NET Core** (.NET 10) — **Razor Pages** |
| Interface | HTML, CSS, Bootstrap, jQuery |
| Persistência | **SQLite** + **Entity Framework Core 10** |
| UI | Português (pt-BR) |

---

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download) instalado  
- Navegador atualizado (Chrome, Edge, Firefox etc.)

Verifique a instalação:

```bash
dotnet --version
```

---

## Como executar

```bash
# 1. Clone o repositório
git clone https://github.com/ale09carvalho/meusprojetos.git
cd meusprojetos

# 2. Entre no projeto e execute
cd ControleBancoHora
dotnet restore
dotnet run --launch-profile http
```

Abra no navegador:

- **HTTP:** http://localhost:5273  
- **HTTPS:** https://localhost:7171 (perfil `https`)

Na primeira execução o sistema cria o banco SQLite automaticamente:

`ControleBancoHora/data/banco-horas.db`

### Atalho no Windows

O arquivo `ControleBancoHora/Iniciar-ControleBancoHora.bat` pode ser usado como atalho na área de trabalho. Ele:

1. Encerra alguma instância antiga do app que tenha ficado aberta (evita erro de arquivo em uso na compilação)  
2. Inicia o app (`dotnet run --launch-profile http`)  
3. Abre o navegador em http://localhost:5273 somente quando o servidor já estiver respondendo  

---

## Como usar

1. Abra a página inicial — os dias úteis até hoje já aparecem no histórico  
2. Na linha do dia, clique em **Lançar** (ou **Editar**) e informe os horários do comprovante  
3. Nas sextas, informe apenas a entrada e a saída da manhã  
4. Em caso de **dispensa médica**, marque a opção, escreva a justificativa e anexe o atestado  
   - Se o atestado cobre vários dias, preencha **"Atestado válido até"** — o mesmo anexo vale para todo o período  
5. Se saiu mais cedo com justificativa, marque **"Saída antecipada justificada"**  
6. Salve — o saldo do dia e o banco são recalculados  

---

## Estrutura do projeto

```text
appControleBancohora/   (ou meusprojetos/)
├── README.md
├── .gitignore
├── ControleBancoHora.slnx
└── ControleBancoHora/
    ├── Program.cs              # Configuração da aplicação
    ├── appsettings.json        # Jornada padrão e logs
    ├── Iniciar-ControleBancoHora.bat  # Atalho para iniciar o app no Windows
    ├── Data/                   # EF Core (AppDbContext), esquema e seeders
    ├── Models/                 # RegistroDia e resumos
    ├── Services/               # Cálculo do banco de horas, anexos e opções
    ├── Pages/                  # Telas (Saldo e Lançar ponto)
    ├── wwwroot/                # CSS, JS e libs estáticas
    └── data/                   # banco-horas.db e anexos/ (gerados ao rodar)
```

| Pasta / Classe | Função |
|----------------|--------|
| `Pages/Index` | Resumo do banco + histórico + anexos |
| `Pages/Registrar` | Lançar / editar horários, dispensa e anexos |
| `Services/BancoHorasCalculator` | Cálculo e validação |
| `Services/AnexoStorage` | Gravação e leitura dos anexos |
| `Models/RegistroDia` | Entidade do dia de ponto |
| `Data/AppDbContext` | Acesso ao SQLite |
| `Data/DbSchema` | Cria colunas novas no banco existente |
| `Data/DiasUteisSeeder` | Cria os dias úteis até hoje (exceto feriados) |
| `Data/DispensaMedicaSeeder` | Pré-lança os períodos de dispensa médica configurados |

---

## Configuração da jornada

Em `ControleBancoHora/appsettings.json`:

```json
"Jornada": {
  "EntradaPadrao": "08:00:00",
  "SaidaPadrao": "18:00:00",
  "InicioAlmocoPadrao": "12:00:00",
  "FimAlmocoPadrao": "13:00:00",
  "MinutosJornada": 480,
  "DiasUteis": {
    "Ativo": true,
    "DataInicio": "2026-07-01"
  },
  "HomeOfficeSexta": {
    "Ativo": true,
    "Inicio": "13:00:00",
    "Fim": "17:00:00",
    "TodasAsSextas": true,
    "ObservacaoPadrao": "Sexta: manhã presencial · tarde home office (VPN) 13:00–17:00 — ADT DOC Nº xx / BI DEC Nº xx"
  },
  "DispensaMedica": {
    "Ativo": true,
    "Intervalos": [ { "Inicio": "2026-08-24", "Fim": "2026-09-09" } ],
    "LiberarParaLancamento": [ "2026-09-10" ]
  },
  "Feriados": [
    { "Data": "2026-09-07", "Descricao": "Dia da Independência" }
  ]
}
```

| Chave | Função |
|-------|--------|
| `DiasUteis.DataInicio` | A partir desta data, todos os dias úteis aparecem no histórico para lançamento |
| `HomeOfficeSexta` | Horário fixo da tarde de home office das sextas e a observação padrão |
| `DispensaMedica.Intervalos` | Períodos pré-lançados como dispensa médica |
| `DispensaMedica.LiberarParaLancamento` | Datas dentro de um período de dispensa que devem ficar livres para lançar ponto |
| `Feriados` | Dias sem expediente — não entram no banco de horas |

Altere esses valores se a sua jornada for diferente e reinicie o app.

---

## Observações importantes

- O arquivo `banco-horas.db` **é versionado**; `*.db-shm` / `*.db-wal` ficam no `.gitignore`  
- Os **anexos** (atestados e declarações em `data/anexos/`) **não são versionados** — ficam só no computador local. Faça cópia de segurança dessa pasta  
- Em ambientes Linux/macOS, as pastas `Data/` (código) e `data/` (banco) são distintas; no Windows o sistema de arquivos costuma tratá-las como a mesma pasta  
- Este app é adequado para uso pessoal/local; para publicar na internet, recomende-se autenticação (login) e HTTPS  
- Não há login, API REST nem integração com relógio de ponto nesta versão  

---

## Passo a passo de versionamento (Git / GitHub)

Repositório remoto: https://github.com/ale09carvalho/meusprojetos

### 1. Pré-requisitos

1. Conta no [GitHub](https://github.com)
2. [Git](https://git-scm.com/downloads) instalado
3. Confira no terminal:

```bash
git --version
```

---

### 2. Clonar o projeto em outro PC

```bash
git clone https://github.com/ale09carvalho/meusprojetos.git
cd meusprojetos
```

Depois rode o app:

```bash
cd ControleBancoHora
dotnet restore
dotnet run --launch-profile http
```

---

### 3. Salvar alterações no GitHub (fluxo do dia a dia)

Sempre na pasta do projeto (`meusprojetos` ou `appControleBancohora`):

```bash
# 1) Ver o que mudou
git status

# 2) Adicionar os arquivos alterados
git add .

# 3) Criar o commit (registre o que foi feito)
git commit -m "Descreva aqui a alteração"

# 4) Enviar para o GitHub
git push
```

Exemplo de mensagem de commit:

```bash
git commit -m "Ajusta tela de lançamento de ponto"
```

---

### 4. Atualizar o código local com o que está no GitHub

Use quando outro PC (ou outra pessoa) já enviou mudanças:

```bash
git pull
```

---

### 5. Primeira publicação (só se o Git ainda não existir na pasta)

```bash
cd appControleBancohora
git init
git add .
git commit -m "Initial commit: Controle de Banco de Horas"
git branch -M main
git remote add origin https://github.com/ale09carvalho/meusprojetos.git
git push -u origin main
```

> Se o remote `origin` já existir, pule o `git remote add` e use só `git push -u origin main`.

---

### 6. Banco de dados e versionamento

O arquivo `ControleBancoHora/data/banco-horas.db` **é versionado** no GitHub (dados lançados do ponto).

Arquivos auxiliares `*.db-shm` / `*.db-wal` continuam no `.gitignore`.

| Situação | O que fazer |
|----------|-------------|
| Clonar o projeto | O banco já vem com o repositório |
| Começar do zero | Apague `banco-horas.db` e rode o app — um banco vazio é criado |
| Atualizar dados no GitHub | **Feche o app antes** (para gravar tudo no `.db`) e depois: `git add ControleBancoHora/data/banco-horas.db` → commit → push |

---

### 7. Comandos úteis

| Comando | Função |
|---------|--------|
| `git status` | Mostra arquivos novos/alterados |
| `git add .` | Prepara tudo para o commit |
| `git commit -m "msg"` | Salva um ponto na história |
| `git push` | Envia commits ao GitHub |
| `git pull` | Baixa commits do GitHub |
| `git log --oneline` | Lista os commits recentes |

---

## Licença

Uso pessoal / educacional.
