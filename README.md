# OdontoCare — Sistema de Gestão Clínica Odontológica

Aplicação web full-stack desenvolvida em **ASP.NET Core 8 (MVC)** com **Entity Framework Core** e **SQLite**, projetada para a gestão operacional, clínica, financeira e regulatória de consultórios odontológicos. A arquitetura segmenta o sistema em quatro módulos independentes com controle de acesso baseado em papéis (**RBAC**), incorporando persistência relacional com migração automática de esquema, regras de imutabilidade documental, rastreabilidade de auditoria (LGPD) e integração opcional com modelos de linguagem (LLMs) compatíveis com o padrão OpenAI.

---

## Arquitetura e Módulos do Sistema

A autenticação é centralizada no controlador `LoginController`, utilizando sessões HTTP (`ISession`) e o filtro customizado `PapelAttribute` para validação de autorização por rota e perfil. Usuários com perfil de paciente podem realizar autocadastro diretamente pela interface de autenticação.

### 1. Módulo do Paciente (`/Paciente`, `/Assistente`)
* **Gestão de Agendamentos:** consulta de atendimentos futuros e histórico clínico, acompanhamento de lembretes e cancelamento com liberação imediata de horário.
* **Agendamento Online:** interface acoplada ao endpoint REST `/api/agenda/horarios` para verificação em tempo real de disponibilidade por dentista e data, com prevenção de conflitos no servidor (`AgendaService`).
* **Repositório Documental (Somente Leitura):** visualização de receituários enviados ao histórico, atestados e solicitações de exame, sem permissão de edição.
* **Assistente Virtual com IA Híbrida:** interface conversacional integrada via `HttpClient` a endpoints compatíveis com a API Chat Completions. O backend realiza injeção de contexto dinâmico (dados institucionais, convênios ativos, corpo clínico e agenda do paciente) e mantém histórico de contexto em sessão. Intenções de agendamento ou triagem acionam a emissão de horários livres clicáveis diretamente no chat. Em caso de indisponibilidade de rede ou ausência de credenciais de API, o controlador executa fallback determinístico offline automaticamente.

### 2. Módulo da Secretaria (`/Secretaria`, `/Caixa`)
* **Cadastro e Manutenção de Pacientes:** operações de criação, edição e busca por nome, CPF, RG ou telefone, vinculação a convênios, registro automático de histórico ponderal (`HistoricoPeso`), preenchimento de anamnese com alertas clínicos e **exclusão lógica (soft delete)** via sinalizador `Ativo`, garantindo preservação histórica.
* **Gestão da Agenda:** criação, reagendamento, exclusão protegida (bloqueada para atendimentos finalizados ou com documentos emitidos), disparo de lembrete interno e geração de link estruturado para notificação via WhatsApp (`wa.me`).
* **Gestão do Corpo Clínico:** cadastro e edição de profissionais com validação de unicidade de CRO e criação associada de credenciais de acesso.
* **Controle de Higienização de Salas:** gerenciamento de status operacional (*Limpa*, *Aguardando Limpeza*, *Em Limpeza*). A finalização de um atendimento pelo dentista altera automaticamente o estado da sala associada para *Aguardando Limpeza*.
* **Caixa e Faturamento Pós-Consulta (`/Caixa`):** aprovação de procedimentos orçados, baixa parcial ou quitação integral e emissão de orçamento/recibo para impressão. A validação de servidor bloqueia qualquer aprovação ou registro de pagamento enquanto a consulta associada não estiver marcada como finalizada (`Finalizada == true`).

### 3. Módulo do Dentista (`/Medico`, `/ClinicaExtras`)
* **Painel de Agenda:** exibição destacada dos atendimentos do dia corrente, listagem completa e filtragem dedicada para consultas de retorno.
* **Ambiente de Atendimento em Abas:**
  1. **Prontuário e Triagem:** editor de evolução clínica com carregamento de modelo base configurável, histórico de consultas anteriores, registro de sinais vitais (pressão arterial, frequência cardíaca, SpO2 e glicemia) e classificação de risco cirúrgico **ASA (I–IV)** com geração automática de alertas críticos e de atenção.
  2. **Odontograma Interativo (Padrão FDI 11–48):** representação interativa das arcadas com persistência assíncrona em formato JSON (`OdontogramaJson`) vinculada ao cadastro do paciente.
  3. **Documentos Clínicos:** emissão, listagem e renderização para impressão/PDF de receituários com múltiplos itens, atestados (com modelo base e código CID-10) e pedidos de exame. Inclui links externos para assinatura digital via **Assinador GOV.BR** e **Prescrição Eletrônica do CFO (ICP-Brasil)**.
  4. **Orçamento / Plano de Tratamento:** montagem de plano restrita aos procedimentos ativos definidos na tabela oficial da Administração, sem permissão de edição manual de preços. Permite aplicação de desconto percentual global sujeito à validação de servidor contra o teto máximo configurado pelo administrador.
  5. **Agendamento de Retorno:** marcação vinculada à consulta de origem utilizando a grade de horários livres do profissional.
* **Recursos de Segurança e Apoio Clínico:** barra fixa de alertas de anamnese e sinais críticos, geração sob demanda de **Briefing Clínico por IA** (síntese estruturada de riscos, odontograma, histórico e prescrições anteriores, com fallback determinístico) e modal de **Protocolo de Emergências Médicas (SAMU 192)** preenchido dinamicamente com dados da clínica e do paciente.
* **Configurações Clínicas (`/Medico/ClinicaConfig`):** manutenção de códigos CID-10, catálogo de medicamentos e modelos de prontuário e atestado base.

### 4. Módulo da Administração (`/Admin`, `/TabelaPrecos`)
* **Dashboard Operacional e Financeiro:** visualização de indicadores consolidados, gráficos interativos (**Chart.js**) de movimentação por data e distribuição por canal de agendamento, cálculo de receita líquida (Recebido, A Receber e Total Orçado considerando descontos aplicados) e tabela de produtividade/receita por profissional.
* **Tabela de Preços e Política de Descontos (`/TabelaPrecos`):** controle centralizado de procedimentos, categorias, valores-base e definição do percentual máximo de desconto (`TetoDescontoPercentual`) autorizado para os dentistas.
* **Gestão de Usuários e Equipe:** cadastro, edição, ativação/inativação e exclusão protegida de contas administrativas, clínicas e de recepção, preservando integridade referencial para registros com histórico vinculado.
* **Convênios e Dados Institucionais:** manutenção de planos odontológicos (Registro ANS) e informações do consultório refletidas automaticamente nos cabeçalhos documentais e no contexto do Assistente Virtual.
* **Auditoria e Exportação de Dados:** consulta filtrável ao log cronológico de auditoria (`LogsAuditoria`) e exportação de relatórios em **CSV (UTF-8 com BOM, delimitador `;`)** para Consultas, Financeiro e Auditoria, estruturados para importação direta no Microsoft Excel.

---

## Stack Tecnológica e Dependências

### Backend e Persistência
* **Runtime / Framework:** .NET 8.0 SDK / ASP.NET Core MVC (Razor Views, Session Middleware).
* **ORM e Banco de Dados:** `Microsoft.EntityFrameworkCore.Sqlite` (`v8.0.11`) com banco embarcado SQLite (`clinica.db`).
* **Inicialização e Evolução de Esquema:** executada automaticamente no startup via `DbInitializer.Seed()`, combinando `EnsureCreated()` com rotinas idempotentes de verificação (`PRAGMA table_info`, `ALTER TABLE` e `CREATE TABLE IF NOT EXISTS`) para compatibilidade com bancos existentes.

### Frontend (via CDN)
* **Bootstrap:** `5.3.3`
* **Bootstrap Icons:** `1.11.3`
* **Chart.js:** `4.4.3`

### Integração de Inteligência Artificial (Opcional)
* Implementada nativamente com `System.Net.Http.HttpClient` e `System.Text.Json`, sem pacotes de terceiros.
* Compatível com qualquer endpoint no padrão OpenAI Chat Completions (Google Gemini API, Groq, OpenAI, LM Studio ou Ollama).

---

## Pré-requisitos

* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) instalado.
* Navegador web atualizado e conectividade de rede para carregamento dos ativos de frontend via CDN (e chamadas a APIs externas de IA, quando habilitadas).

Verificação do ambiente:
```bash
dotnet --version
```

---

## Instalação e Execução

### 1. Clonar o repositório
```bash
git clone [https://github.com/emanuellehelt/Clinica_odonto_compII.git](https://github.com/emanuellehelt/Clinica_odonto_compII.git)
cd Clinica_odonto_compII
```

### 2. Configuração da API de IA (Opcional)
Credenciais de API não devem ser armazenadas no arquivo `appsettings.json` versionado. Para habilitar a integração com IA, crie um arquivo `appsettings.Development.json` na raiz do projeto (previamente listado no `.gitignore`):

**Configuração para provedor em nuvem (exemplo: Google Gemini API):**
```json
{
  "IA": {
    "Endpoint": "[https://generativelanguage.googleapis.com/v1beta/openai/chat/completions](https://generativelanguage.googleapis.com/v1beta/openai/chat/completions)",
    "ApiKey": "INSIRA_SUA_CHAVE_DE_API",
    "Modelo": "gemini-2.5-flash"
  }
}
```

**Configuração para inferência local (exemplo: LM Studio):**
```json
{
  "IA": {
    "Endpoint": "http://localhost:1234/v1/chat/completions",
    "ApiKey": "local",
    "Modelo": "identificador-do-modelo-local"
  }
}
```

Caso este arquivo não seja criado ou a chave não seja fornecida, a aplicação opera integralmente em modo determinístico local.

### 3. Compilação e execução
```bash
dotnet restore
dotnet build
dotnet run
```

Na primeira execução, o arquivo `clinica.db` será gerado automaticamente na raiz da aplicação com carga inicial de demonstração (usuários, dentistas, convênios, salas, códigos CID-10, medicamentos e tabela oficial de procedimentos). O endereço local de acesso (`http://localhost:5xxx` ou `https://localhost:7xxx`) será exibido na saída padrão do terminal.

---

## Credenciais de Demonstração

| Perfil | Login | Senha |
| :--- | :--- | :--- |
| Administração | `admin` | `ufrj123` |
| Dentista 1 | `dr.carlosantonio` | `123` |
| Dentista 2 | `dra.anacarla` | `123` |
| Secretaria | `secretaria` | `balcao123` |
| Paciente | `emanuelle` | `paciente123` |

---

## Estrutura de Diretórios

```text
Clinica_odonto_compII/
├── Controllers/
│   ├── AdminController.cs           # Dashboard, faturamento, usuarios, convenios, auditoria e CSV
│   ├── AgendaApiController.cs       # Endpoint JSON de consulta de disponibilidade de horarios
│   ├── AssistenteController.cs      # Integracao LLM com contexto do banco, fallback e agendamento
│   ├── CaixaController.cs           # Aprovacao e recebimento pos-consulta pela Secretaria
│   ├── ClinicaExtrasController.cs   # Sinais vitais/ASA, orcamento tabelado, desconto e PDF
│   ├── LoginController.cs           # Autenticacao, gerenciamento de sessao e autocadastro
│   ├── MedicoController.cs          # Agenda clinica, prontuario, odontograma, documentos e briefing IA
│   ├── PacienteController.cs        # Portal do paciente e marcacao online
│   ├── SecretariaController.cs      # Pacientes, consultas, lembretes, dentistas e salas
│   └── TabelaPrecosController.cs    # Tabela oficial de procedimentos e teto de desconto
├── Data/
│   └── AppDbContext.cs              # Contexto EF Core, seed inicial e migracao idempotente SQLite
├── Filters/
│   └── PapelAttribute.cs            # Filtro de autorizacao RBAC baseado em sessao
├── Models/
│   └── Entities.cs                  # Entidades de dominio e modelos de persistencia
├── Services/
│   ├── AgendaService.cs             # Regras de negocio para agendamento e validacao de conflitos
│   └── AuditoriaService.cs          # Servico de registro de trilha de auditoria (LGPD)
├── Views/
│   ├── Admin/                       # Views do painel administrativo e auditoria
│   ├── Caixa/                       # Views de controle financeiro da recepcao
│   ├── ClinicaExtras/               # Template de impressao de orcamento
│   ├── Login/                       # Autenticacao e cadastro de pacientes
│   ├── Medico/                      # Agenda, atendimento em abas, documentos e configuracoes
│   ├── Paciente/                    # Portal do paciente, chat assistente e agendamento
│   ├── Secretaria/                  # Gestao de recepcao, pacientes, consultas e salas
│   ├── Shared/                      # Layout mestre e navegacao condicional por perfil
│   └── TabelaPrecos/                # Gestao administrativa de precos e descontos
├── Program.cs
├── appsettings.json
└── Clinica_odonto_compII.csproj
```

---

## Regras de Negócio, Segurança e Conformidade Regulatória

* **Segregação de Dados Clínicos (RNF020 / LGPD):** o perfil administrativo tem acesso restrito a métricas agregadas, indicadores financeiros e exportações anonimizadas, sem visualização de prontuários ou fichas médicas individuais.
* **Exclusão Lógica Obrigatória (RNF007):** pacientes não são removidos fisicamente da base de dados; a inativação preserva a integridade referencial e o histórico legal de atendimentos.
* **Imutabilidade Pós-Atendimento (RNF022):** após a finalização da consulta, tanto a camada de interface quanto os endpoints POST do servidor bloqueiam alterações ou exclusões de prontuário, receituários, atestados e pedidos de exame.
* **Segregação Financeira:** a definição de preços e do teto de desconto compete exclusivamente à Administração; a seleção técnica de procedimentos ao Dentista; e a aprovação/baixa de pagamento exclusivamente à Secretaria após o encerramento da consulta.
* **Validação Sanitária de Prescrições (ANVISA):** o módulo de receituário suporta múltiplos medicamentos por prescrição e aplica restrição no cliente e no servidor para receituários de **Controle Especial — Lista C1 (Portaria SVS/MS nº 344/1998)**, limitando a emissão ao máximo legal de 3 substâncias, além de sinalizar regras de validade e retenção para **Antimicrobianos (RDC nº 471/2021)** e exigência de assinatura digital qualificada (ICP-Brasil) ou talonário oficial conforme a classe terapêutica.
* **Rastreabilidade:** operações críticas (alterações de tabela de preços, política de descontos, tentativas de desconto acima do teto, registros de triagem, baixas de caixa, gestão de usuários e exportações) são gravadas na tabela `LogsAuditoria` com timestamp, login e perfil executor.