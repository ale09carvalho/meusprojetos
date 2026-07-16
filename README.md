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
Horas trabalhadas = (saída almoço − entrada) + (saída − retorno almoço)
Saldo do dia      = horas trabalhadas − 8h
Banco de horas    = soma dos saldos de todos os dias
```

| Resultado | Significado |
|-----------|-------------|
| Saldo positivo | Horas a favor |
| Saldo negativo | Horas em dívida |
| Saldo zero | Jornada completa (meta atingida) |

**Exemplo:** entrada `08:00`, almoço `12:00`–`13:00`, saída `19:00`  
→ trabalhadas = 10h → saldo do dia = **+2h**

---

## Funcionalidades

- Visualizar saldo total do banco de horas  
- Ver histórico de dias lançados  
- Lançar novo registro de ponto  
- Editar um dia existente  
- Excluir um registro  
- Validação da ordem dos horários  
- Impede dois registros na mesma data  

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

---

## Como usar

1. Acesse a tela **Saldo** (página inicial)  
2. Clique em **Lançar registro do dia**  
3. Informe data e horários do comprovante de ponto  
4. Salve — o saldo do dia e o banco são recalculados  
5. No histórico, use **Editar** ou **Excluir** conforme necessário  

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
    ├── Data/                   # EF Core (AppDbContext)
    ├── Models/                 # RegistroDia e resumos
    ├── Services/               # Cálculo do banco de horas
    ├── Pages/                  # Telas (Saldo e Lançar ponto)
    ├── wwwroot/                # CSS, JS e libs estáticas
    └── data/                   # banco-horas.db (gerado ao rodar)
```

| Pasta / Classe | Função |
|----------------|--------|
| `Pages/Index` | Resumo do banco + histórico |
| `Pages/Registrar` | Incluir / editar horários |
| `Services/BancoHorasCalculator` | Cálculo e validação |
| `Models/RegistroDia` | Entidade do dia de ponto |
| `Data/AppDbContext` | Acesso ao SQLite |

---

## Configuração da jornada

Em `ControleBancoHora/appsettings.json`:

```json
"Jornada": {
  "EntradaPadrao": "08:00:00",
  "SaidaPadrao": "18:00:00",
  "InicioAlmocoPadrao": "12:00:00",
  "FimAlmocoPadrao": "13:00:00",
  "MinutosJornada": 480
}
```

Altere esses valores se a sua jornada for diferente.

---

## Observações importantes

- O arquivo `banco-horas.db` **é versionado**; `*.db-shm` / `*.db-wal` ficam no `.gitignore`  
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
| Atualizar dados no GitHub | Após lançar pontos: `git add ControleBancoHora/data/banco-horas.db` → commit → push |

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
