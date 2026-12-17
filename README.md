# OdontoCare — Sistema de Gestão Clínica Odontológica

Aplicação web full-stack desenvolvida em **ASP.NET Core 8 (MVC)** com **Entity Framework Core** e **SQLite**, projetada para a gestão operacional, clínica, financeira, fiscal e regulatória de consultórios odontológicos. A arquitetura segmenta o sistema em quatro módulos independentes com controle de acesso baseado em papéis (**RBAC**), criptografia de credenciais (**PBKDF2-SHA256**), motor de segurança clínica, assinatura eletrônica em **HTML5 Canvas (TCLE)**, módulo fiscal em ambiente de homologação (**DANFSE/XML**), rastreabilidade de auditoria (**LGPD**) e integração opcional com modelos de linguagem (LLMs) compatíveis com o padrão OpenAI.

---

## Arquitetura e Módulos do Sistema

A autenticação é centralizada no controlador `LoginController`, utilizando sessões HTTP (`ISession`), verificação de senha em tempo constante via `SenhaService` (PBKDF2-SHA256 com salt aleatório) e o filtro customizado `PapelAttribute` para autorização por rota e perfil. A tela de login não expõe credenciais de demonstração e disponibiliza autocadastro para novos pacientes.

### 1. Módulo do Paciente (`/Paciente`, `/Assistente`, `/Tcle`, `/NotaFiscal`)
* **Gestão de Agendamentos:** consulta de atendimentos futuros e históricos com acompanhamento do status de validação (`Pendente`, `Confirmada`, `Recusada`), status de lembretes e cancelamento online com liberação imediata de horário.
* **Agendamento Online:** integrado ao endpoint `/api/agenda/horarios`, aplicando regra de **antecedência mínima de 2 horas** e prevenção de conflitos no servidor (`AgendaService`). Solicitações criadas pelo paciente ingressam com status `Pendente` para validação da Secretaria.
* **Termos de Consentimento (TCLE Digital):** visualização de termos enviados pelo dentista e assinatura manuscrita diretamente na tela (mouse ou toque em dispositivos móveis via HTML5 Canvas), gerando PDF imutável com selo SHA-256.
* **Repositório Documental e Fiscal (Somente Leitura):** consulta ao histórico de receituários, atestados, pedidos de exame, DANFSE/XML de homologação e links diretos para retirada da NFS-e nos portais oficiais (Sistema Nacional NFS-e e Nota Carioca).
* **Assistente Virtual com IA Híbrida:** interface conversacional integrada via `HttpClient` a endpoints no padrão OpenAI Chat Completions, com injeção dinâmica de contexto do banco SQLite, triagem informativa e marcação direta no chat (também sujeita à antecedência mínima e validação da Secretaria). Opera com fallback determinístico offline em caso de indisponibilidade de API.

### 2. Módulo da Secretaria (`/Secretaria`, `/Caixa`, `/NotaFiscal`)
* **Gestão de Pacientes:** cadastro, edição, busca (nome, CPF, RG ou telefone), vinculação a convênios, registro automático de histórico ponderal (`HistoricoPeso`), ficha de anamnese com alertas clínicos e **exclusão lógica (soft delete)** via sinalizador `Ativo`.
* **Validação e Gestão da Agenda:** fila priorizada de aprovação/recusa para solicitações oriundas do Portal do Paciente ou Assistente Virtual (recusa libera automaticamente o horário), agendamento, reagendamento, exclusão protegida, lembrete interno e link estruturado para WhatsApp (`wa.me`).
* **Gestão do Corpo Clínico e Salas:** cadastro/edição de dentistas (validação de CRO único) e controle operacional de higienização de salas (*Limpa*, *Aguardando Limpeza*, *Em Limpeza*), atualizado automaticamente ao término de cada consulta.
* **Caixa Pós-Consulta (`/Caixa`):** aprovação de procedimentos, baixa individual ou quitação integral e impressão de orçamento em PDF. A validação no servidor bloqueia qualquer aprovação ou recebimento enquanto a consulta não estiver finalizada pelo dentista.
* **Módulo Fiscal de Homologação (`/NotaFiscal`):** liberado exclusivamente após finalização da consulta e quitação integral no Caixa. Gera **DANFSE** (com marca d'água *SEM VALOR FISCAL — HOMOLOGAÇÃO*, código **04.12 — Odontologia**, cálculo de **ISS** entre 2% e 5%, CPF/CRO para IRPF/DMED e hash **SHA-256**), exporta **XML** no padrão DPS/NFS-e, oferece cópia estruturada dos dados fiscais, atalhos para o **Emissor Nacional NFS-e** e **Nota Carioca**, vinculação de número/link da nota oficial (liberada ao paciente) e **cancelamento auditado sem exclusão física**.

### 3. Módulo do Dentista (`/Medico`, `/ClinicaExtras`, `/Tcle`)
* **Painel de Agenda:** exibe exclusivamente consultas validadas (`StatusValidacao == "Confirmada"`), com destaque para os atendimentos do dia corrente e filtro de retornos.
* **Ambiente de Atendimento em Abas:**
  1. **Prontuário e Triagem:** evolução clínica com prontuário base personalizável, histórico de consultas anteriores, sinais vitais (PA, FC, SpO2 e glicemia) e classificação de risco cirúrgico **ASA (I–IV)** com alertas automáticos.
  2. **Odontograma Interativo (Padrão FDI 11–48):** mapeamento clicável das arcadas persistido em JSON (`OdontogramaJson`).
  3. **Documentos Clínicos e TCLE:** emissão de receituários com múltiplos medicamentos e validação sanitária ANVISA (Simples, Antimicrobiano RDC 471/2021 e Controle Especial Lista C1 Portaria 344/98 com limite de 3 substâncias), atestados com CID-10, pedidos de exame (com atalhos para Assinador GOV.BR e Prescrição Eletrônica CFO) e **TCLE Digital** (modelos prontos com coleta presencial no Canvas ou envio para assinatura remota no Portal do Paciente).
  4. **Orçamento / Plano de Tratamento:** restrito à tabela oficial da Administração, sem edição manual de preços, com desconto limitado ao teto administrativo validado no servidor.
  5. **Retorno:** marcação vinculada à consulta de origem respeitando a grade de disponibilidade.
* **Motor de Segurança Clínica:** faixa fixa de alertas (Anamnese e sinais vitais críticos), **Alerta Cruzado em tempo real e no servidor (Anamnese × Receituário)** detectando contraindicações farmacológicas (beta-lactâmicos, AINEs em gestantes/anticoagulados/hipertensos, corticoides em diabéticos, anestésicos e alergias registradas) com bloqueio e registro auditado de ciência técnica, **Briefing Clínico por IA** e modal de **Protocolo de Emergências Médicas (SAMU 192)**.
* **Configurações Clínicas (`/Medico/ClinicaConfig`):** manutenção de códigos CID-10, catálogo de medicamentos e modelos de prontuário e atestado base.

### 4. Módulo da Administração (`/Admin`, `/TabelaPrecos`)
* **Dashboard Operacional e Financeiro:** indicadores consolidados, gráficos interativos (**Chart.js**) de movimentação por data e canal de agendamento, cálculo de receita líquida (Recebido, A Receber e Total Orçado) e desempenho/receita por profissional.
* **Tabela de Preços e Política de Descontos (`/TabelaPrecos`):** controle centralizado de procedimentos, valores-base e definição do percentual máximo de desconto (`TetoDescontoPercentual`).
* **Gestão de Usuários, Convênios e Consultório:** manutenção de contas, planos odontológicos (Registro ANS) e dados institucionais.
* **Auditoria LGPD e Exportação CSV:** visualização filtrável da trilha de auditoria (`LogsAuditoria`) e exportação em **CSV (UTF-8 com BOM, delimitador `;`)** para Consultas (anonimizadas), Financeiro e Auditoria.

---

## Stack Tecnológica e Dependências

### Backend e Persistência
* **Runtime / Framework:** .NET 8.0 SDK / ASP.NET Core MVC (Razor Views, Session Middleware).
* **ORM e Banco de Dados:** `Microsoft.EntityFrameworkCore.Sqlite` (`v8.0.11`) com banco embarcado SQLite (`clinica.db`).
* **Segurança e XML:** bibliotecas nativas `System.Security.Cryptography` (PBKDF2-SHA256 e SHA-256) e `System.Xml.Linq`, sem dependências externas adicionais.
* **Inicialização e Migração:** executada automaticamente no startup via `DbInitializer.Seed()`, realizando criação, atualização idempotente de esquema (`PRAGMA table_info`, `ALTER TABLE`, `CREATE TABLE IF NOT EXISTS`) e migração automática de senhas legadas para hash PBKDF2.

### Frontend (via CDN)
* **Bootstrap:** `5.3.3`
* **Bootstrap Icons:** `1.11.3`
* **Chart.js:** `4.4.3`

### Integração de Inteligência Artificial (Opcional)
* Implementada nativamente com `System.Net.Http.HttpClient` e `System.Text.Json`.
* Compatível com endpoints no padrão OpenAI Chat Completions (Google Gemini API, Groq, OpenAI, LM Studio ou Ollama).

---

## Pré-requisitos

* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) instalado.
* Navegador web atualizado e conectividade de rede para carregamento dos ativos de frontend via CDN (e chamadas de IA em nuvem, quando configuradas).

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
Credenciais de API não devem ser armazenadas no `appsettings.json` versionado. Para habilitar a integração com IA, crie `appsettings.Development.json` na raiz do projeto (ignorado pelo `.gitignore`):

```json
{
  "IA": {
    "Endpoint": "[https://generativelanguage.googleapis.com/v1beta/openai/chat/completions](https://generativelanguage.googleapis.com/v1beta/openai/chat/completions)",
    "ApiKey": "INSIRA_SUA_CHAVE_DE_API",
    "Modelo": "gemini-2.5-flash"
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

Na primeira execução, o arquivo `clinica.db` é criado automaticamente com dados iniciais de demonstração e senhas persistidas em hash PBKDF2-SHA256.

---

## Credenciais de Demonstração (Seed Inicial)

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
│   ├── AgendaApiController.cs       # Endpoint JSON de disponibilidade (com regra de 2h)
│   ├── AssistenteController.cs      # Assistente virtual com IA hibrida, fallback e agendamento
│   ├── CaixaController.cs           # Aprovacao e recebimento pos-consulta pela Secretaria
│   ├── ClinicaExtrasController.cs   # Sinais vitais/ASA, orcamento tabelado, desconto e PDF
│   ├── LoginController.cs           # Autenticacao PBKDF2, sessao e autocadastro de paciente
│   ├── MedicoController.cs          # Agenda, prontuario, odontograma, docs, alerta cruzado e IA
│   ├── NotaFiscalController.cs      # Homologacao fiscal: DANFSE, XML, vinculo oficial e cancelamento
│   ├── PacienteController.cs        # Portal do paciente e marcacao online
│   ├── SecretariaController.cs      # Validacao de agenda, pacientes, lembretes, dentistas e salas
│   ├── TabelaPrecosController.cs    # Tabela oficial de procedimentos e teto de desconto
│   └── TcleController.cs            # TCLE digital com assinatura em Canvas, SHA-256 e PDF
├── Data/
│   └── AppDbContext.cs              # Contexto EF Core, interceptador PBKDF2, seed e auto-migracao
├── Filters/
│   └── PapelAttribute.cs            # Controle de acesso RBAC baseado em sessao
├── Models/
│   └── Entities.cs                  # Entidades de dominio (incluindo NotaFiscalServico e TermoConsentimento)
├── Services/
│   ├── AgendaService.cs             # Regras de agendamento, antecedencia de 2h e validacao
│   ├── AuditoriaService.cs          # Registro imutavel de trilha de auditoria (LGPD)
│   ├── SegurancaClinicaService.cs   # Motor de alerta cruzado Anamnese x Receituario
│   └── SenhaService.cs              # Hash PBKDF2-SHA256 com salt aleatorio e verificacao segura
├── Views/
│   ├── Admin/                       # Dashboard, Auditoria, Usuarios, Convenios e Consultorio
│   ├── Caixa/                       # Cobranca pos-consulta e controles fiscais
│   ├── ClinicaExtras/               # Template de impressao de orcamento
│   ├── Login/                       # Autenticacao e autocadastro
│   ├── Medico/                      # Agenda, Atendimento em abas, documentos e configuracoes
│   ├── NotaFiscal/                  # Espelho imprimivel DANFSE (homologacao)
│   ├── Paciente/                    # Portal do paciente, chat IA, TCLEs e notas fiscais
│   ├── Secretaria/                  # Pacientes, validacao de consultas, dentistas e salas
│   ├── Shared/                      # Layout mestre e navegacao condicional por perfil
│   ├── TabelaPrecos/                # Gestao administrativa de precos e descontos
│   └── Tcle/                        # Criacao, tela de assinatura Canvas (mobile/desktop) e PDF
├── Program.cs
├── appsettings.json
└── Clinica_odonto_compII.csproj
```

---

## Regras de Negócio, Segurança e Conformidade Regulatória

* **Proteção de Credenciais:** todas as senhas são armazenadas exclusivamente com hash **PBKDF2-SHA256** (100.000 iterações e salt aleatório de 128 bits), com interceptação automática no `AppDbContext` e validação em tempo constante (`FixedTimeEquals`).
* **Segregação de Dados Clínicos (RNF020 / LGPD):** a Administração acessa apenas métricas agregadas, indicadores financeiros e exportações anonimizadas, sem visualização de prontuários individuais.
* **Exclusão Lógica Obrigatória (RNF007):** registros de pacientes utilizam inativação lógica (`Ativo = false`), preservando integralmente o histórico legal.
* **Imutabilidade Pós-Atendimento e Documental (RNF022):** após a finalização da consulta, prontuário, receitas, atestados, pedidos de exame e emissão de novos TCLEs são bloqueados no cliente e no servidor. TCLEs assinados e notas fiscais emitidas são imutáveis.
* **Validação Sanitária e Segurança Farmacológica (ANVISA):** suporte a múltiplos medicamentos por receita com teto legal de 3 substâncias para **Controle Especial — Lista C1 (Portaria SVS/MS nº 344/1998)**, sinalização para **Antimicrobianos (RDC nº 471/2021)** e cruzamento automático entre Anamnese e fármacos prescritos.
* **Segregação Financeira e Homologação Fiscal:** preços e teto de desconto pertencem à Administração; orçamento ao Dentista; cobrança e faturamento fiscal à Secretaria somente após finalização da consulta. Notas fiscais de homologação exibem aviso legal de ausência de valor fiscal até emissão nos portais governamentais e jamais são excluídas fisicamente (apenas canceladas com justificativa auditada).
* **Rastreabilidade:** alterações de tabela de preços, política de descontos, bloqueios ou sobreescritas de risco clínico, triagem, baixas de caixa, emissões/cancelamentos/vínculos de NFS-e, assinaturas de TCLE, gestão de usuários e exportações são registrados na tabela `LogsAuditoria`.
## Diagrama de Classes (Orientação a Objetos)

```mermaid
classDiagram
    direction LR
    %% ===== HERANÇA E INFRAESTRUTURA OO =====
    class DbContext {
        <<EF Core>>
        +SaveChanges() int
    }
    class AppDbContext {
        +DbSet~Usuario~ Usuarios
        +DbSet~Paciente~ Pacientes
        +DbSet~Consulta~ Consultas
        +DbSet~NotaFiscalServico~ NotasFiscais
        +DbSet~TermoConsentimento~ TermosConsentimento
        +SaveChanges() int
        -AplicarHashEmSenhas() void
    }
    class ActionFilterAttribute {
        <<ASP.NET Core>>
        +OnActionExecuting() void
    }
    class PapelAttribute {
        -string[] _papeis
        +OnActionExecuting() void
    }

    DbContext <|-- AppDbContext : herança + override
    ActionFilterAttribute <|-- PapelAttribute : herança + override

    %% ===== ENTIDADES DE DOMÍNIO =====
    class Usuario {
        +int Id
        +string Login
        +string Senha
        +string Papel
        +bool Ativo
    }
    class Paciente {
        +int Id
        +string Nome
        +string Cpf
        +string AnamneseAlertas
        +string OdontogramaJson
        +bool Ativo
    }
    class Medico {
        +int Id
        +string Nome
        +string Cro
        +string Especialidade
        +string ProntuarioBase
    }
    class Recepcionista {
        +int Id
        +string Nome
        +string Cpf
    }
    class Consulta {
        +int Id
        +DateTime Data
        +string Horario
        +string StatusValidacao
        +bool Finalizada
        +string ClassificacaoAsa
        +decimal DescontoPercentual
    }
    class Receituario {
        +int Id
        +string TipoReceita
        +string ItensJson
        +string CidCodigo
        +ObterItens() List~ItemReceita~
    }
    class ItemOrcamento {
        +int Id
        +string Procedimento
        +decimal Valor
        +string Status
    }
    class TermoConsentimento {
        +int Id
        +string TituloProcedimento
        +string AssinaturaBase64
        +bool Assinado
        +string HashIntegridade
    }
    class NotaFiscalServico {
        +int Id
        +int NumeroRps
        +decimal ValorLiquido
        +decimal AliquotaIss
        +decimal ValorIss
        +string ChaveHash
        +string Status
    }

    %% ===== SERVIÇOS (ENCAPSULAMENTO DE REGRAS) =====
    class AgendaService {
        +HorarioRespeitaAntecedencia() bool
        +ObterHorariosLivres() List~string~
        +Agendar() Consulta
    }
    class SegurancaClinicaService {
        +VerificarPrescricao(Paciente, Itens) List~string~
    }
    class SenhaService {
        +Hash(string) string
        +Verificar(string, string) bool
    }
    class AuditoriaService {
        +Registrar(Context, string, string) void
    }

    %% ===== RELACIONAMENTOS =====
    Usuario "1" --> "0..1" Paciente
    Usuario "1" --> "0..1" Medico
    Usuario "1" --> "0..1" Recepcionista
    Paciente "1" --> "*" Consulta
    Medico "1" --> "*" Consulta
    Consulta "1" --> "*" Receituario
    Consulta "1" --> "*" ItemOrcamento
    Consulta "1" --> "*" TermoConsentimento
    Consulta "1" --> "*" NotaFiscalServico

    AppDbContext ..> SenhaService : usa
    AgendaService ..> Consulta : valida e cria
    SegurancaClinicaService ..> Paciente : cruza anamnese
    SegurancaClinicaService ..> Receituario : valida fármacos

```

    