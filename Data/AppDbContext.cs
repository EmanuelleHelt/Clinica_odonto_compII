using System;
using System.Linq;
using Clinica_odonto_compII.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using Clinica_odonto_compII.Services;

namespace Clinica_odonto_compII.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<ItemOrcamento> ItensOrcamento => Set<ItemOrcamento>();
        public DbSet<LogAuditoria> LogsAuditoria => Set<LogAuditoria>();
        public DbSet<Usuario> Usuarios => Set<Usuario>();
        public DbSet<Consultorio> Consultorios => Set<Consultorio>();
        public DbSet<Medico> Medicos => Set<Medico>();
        public DbSet<Recepcionista> Recepcionistas => Set<Recepcionista>();
        public DbSet<Convenio> Convenios => Set<Convenio>();
        public DbSet<Paciente> Pacientes => Set<Paciente>();
        public DbSet<HistoricoPeso> HistoricoPesos => Set<HistoricoPeso>();
        public DbSet<Cid> Cids => Set<Cid>();
        public DbSet<Medicamento> Medicamentos => Set<Medicamento>();
        public DbSet<Sala> Salas => Set<Sala>();
        public DbSet<Consulta> Consultas => Set<Consulta>();
        public DbSet<Receituario> Receituarios => Set<Receituario>();
        public DbSet<Atestado> Atestados => Set<Atestado>();
        public DbSet<PedidoExame> PedidosExame => Set<PedidoExame>();
        public DbSet<ProcedimentoTabela> ProcedimentosTabela => Set<ProcedimentoTabela>();
        public DbSet<NotaFiscalServico> NotasFiscais => Set<NotaFiscalServico>();
        public DbSet<TermoConsentimento> TermosConsentimento => Set<TermoConsentimento>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
                fk.DeleteBehavior = DeleteBehavior.Restrict;

            modelBuilder.Entity<Usuario>().HasIndex(u => u.Login).IsUnique();
            modelBuilder.Entity<Paciente>().HasIndex(p => p.Cpf).IsUnique();
            modelBuilder.Entity<Medico>().HasIndex(m => m.Cro).IsUnique();
            modelBuilder.Entity<Convenio>().HasIndex(c => c.RegistroAns).IsUnique();
        }
        public override int SaveChanges()
        {
            AplicarHashEmSenhas();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            AplicarHashEmSenhas();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void AplicarHashEmSenhas()
        {
            foreach (var entry in ChangeTracker.Entries<Usuario>())
            {
                if (entry.State is EntityState.Added or EntityState.Modified)
                {
                    if (!string.IsNullOrWhiteSpace(entry.Entity.Senha) && !SenhaService.EhHash(entry.Entity.Senha))
                        entry.Entity.Senha = SenhaService.Hash(entry.Entity.Senha);
                }
            }
        }
    }

    public static class DbInitializer
    {
        public static void Seed(AppDbContext db)
        {
            db.Database.EnsureCreated();
            GarantirColunasPaciente(db);
            GarantirEstruturaExtra(db);
            if (db.Usuarios.Any()) return;

            var uAdmin = new Usuario { Login = "admin", Email = "admin@clinica.com", Senha = "ufrj123", Papel = "admin" };
            var uCarlos = new Usuario { Login = "dr.carlosantonio", Email = "carlos@clinica.com", Senha = "123", Papel = "medico" };
            var uAna = new Usuario { Login = "dra.anacarla", Email = "ana@clinica.com", Senha = "123", Papel = "medico" };
            var uSec = new Usuario { Login = "secretaria", Email = "recepcao@clinica.com", Senha = "balcao123", Papel = "secretaria" };
            var uPac = new Usuario { Login = "emanuelle", Email = "emanuelle@email.com", Senha = "paciente123", Papel = "paciente" };
            db.Usuarios.AddRange(uAdmin, uCarlos, uAna, uSec, uPac);
            db.SaveChanges();

            db.Consultorios.Add(new Consultorio
            {
                NomeClinica = "OdontoCare Clínica Odontológica",
                Cnpj = "12.345.678/0001-90",
                Endereco = "Av. Nossa Senhora de Copacabana, 500 - Rio de Janeiro/RJ",
                Telefone = "(21) 99999-9999",
                Email = "contato@odontocare.com.br",
                HorarioFuncionamento = "Segunda a Sexta, 08:00 às 18:00"
            });

            var mCarlos = new Medico
            {
                UsuarioId = uCarlos.Id,
                Nome = "Dr. Carlos Antônio",
                Cro = "12345",
                Cpf = "111.222.333-44",
                Especialidade = "Clínica Geral e Endodontia",
                ProntuarioBase = "Queixa principal:\nAnamnese / Alergias:\nExame intraoral:\nDiagnóstico:\nProcedimento realizado:",
                AtestadoBase = "Atesto para os devidos fins que o(a) paciente esteve sob cuidados odontológicos nesta data, necessitando de afastamento de suas atividades."
            };
            var mAna = new Medico
            {
                UsuarioId = uAna.Id,
                Nome = "Dra. Ana Carla",
                Cro = "CRO-RJ 67890",
                Cpf = "222.333.444-55",
                Especialidade = "Ortodontia e Periodontia",
                ProntuarioBase = "Avaliação ortodôntica/periodontal:\nConduta clínica:\nOrientações pós-atendimento:",
                AtestadoBase = "Atesto que o(a) paciente compareceu à consulta odontológica nesta data."
            };
            db.Medicos.AddRange(mCarlos, mAna);

            db.Recepcionistas.Add(new Recepcionista
            {
                UsuarioId = uSec.Id,
                Nome = "Recepção Principal",
                Cpf = "555.666.777-88"
            });

            var convPart = new Convenio { Nome = "Particular", NomeFantasia = "Particular", RegistroAns = "000000", Ativo = true };
            var convOdonto = new Convenio { Nome = "OdontoPrev S.A.", NomeFantasia = "OdontoPrev", RegistroAns = "301949", Ativo = true };
            var convAmil = new Convenio { Nome = "Amil Dental", NomeFantasia = "Amil Dental", RegistroAns = "326305", Ativo = true };
            db.Convenios.AddRange(convPart, convOdonto, convAmil);

            var sala1 = new Sala { Nome = "Consultório 01", StatusLimpeza = "Limpa", UltimaLimpeza = DateTime.Now };
            var sala2 = new Sala { Nome = "Consultório 02", StatusLimpeza = "Aguardando Limpeza", UltimaLimpeza = DateTime.Now.AddHours(-2), Observacao = "Esterilizar bancada após extração" };
            var sala3 = new Sala { Nome = "Sala de Raio-X", StatusLimpeza = "Limpa", UltimaLimpeza = DateTime.Now };
            db.Salas.AddRange(sala1, sala2, sala3);

            db.Cids.AddRange(
                new Cid { Codigo = "K02", Grupo = "Cavidade Oral", Subgrupo = "Cárie", Classificacao = "Odontologia", Descricao = "Cárie dentária" },
                new Cid { Codigo = "K04", Grupo = "Cavidade Oral", Subgrupo = "Polpa", Classificacao = "Odontologia", Descricao = "Doenças da polpa e dos tecidos periapicais" },
                new Cid { Codigo = "K05", Grupo = "Cavidade Oral", Subgrupo = "Periodonto", Classificacao = "Odontologia", Descricao = "Gengivite e doenças periodontais" },
                new Cid { Codigo = "K07", Grupo = "Cavidade Oral", Subgrupo = "Oclusão", Classificacao = "Odontologia", Descricao = "Anomalias dentofaciais (inclusive maloclusão)" },
                new Cid { Codigo = "K08.1", Grupo = "Cavidade Oral", Subgrupo = "Perda dentária", Classificacao = "Odontologia", Descricao = "Perda de dentes devida a acidente, extração ou doença periodontal" }
            );

            db.Medicamentos.AddRange(
                new Medicamento { NomeDose = "Amoxicilina 500mg" },
                new Medicamento { NomeDose = "Ibuprofeno 600mg" },
                new Medicamento { NomeDose = "Dipirona Sódica 500mg" },
                new Medicamento { NomeDose = "Nimesulida 100mg" },
                new Medicamento { NomeDose = "Digluconato de Clorexidina 0,12%" }
            );
            db.SaveChanges();

            var pacManu = new Paciente
            {
                UsuarioId = uPac.Id,
                Nome = "Emanuelle Helt",
                Cpf = "123.456.789-01",
                Rg = "123456789",
                Telefone = "(21) 99999-0000",
                Email = "emanuelle@email.com",
                DataNascimento = new DateTime(2004, 12, 1),
                SexoBiologico = "Feminino",
                Idade = 22,
                Nacionalidade = "Brasileira",
                TipoSanguineo = "O+",
                Peso = "60",
                Altura = "1.60",
                ConvenioId = convOdonto.Id,
                StatusAtendimento = "Tremendo de medo na sala de espera"
            };
            var pacJoao = new Paciente
            {
                Nome = "João Pedro Lima",
                Cpf = "987.654.321-09",
                Rg = "987654321",
                Telefone = "(21) 98888-2222",
                Email = "joao@email.com",
                DataNascimento = new DateTime(1996, 6, 18),
                SexoBiologico = "Masculino",
                Idade = 30,
                Nacionalidade = "Brasileira",
                TipoSanguineo = "A+",
                Peso = "76",
                Altura = "1.78",
                ConvenioId = convPart.Id,
                StatusAtendimento = "Aguardando confirmação"
            };
            db.Pacientes.AddRange(pacManu, pacJoao);
            db.SaveChanges();

            db.HistoricoPesos.AddRange(
                new HistoricoPeso { PacienteId = pacManu.Id, Peso = "60", DataEdicao = DateTime.Now },
                new HistoricoPeso { PacienteId = pacJoao.Id, Peso = "76", DataEdicao = DateTime.Now }
            );

            var hoje = DateTime.Today;
            var cAntiga = new Consulta { PacienteId = pacManu.Id, MedicoId = mCarlos.Id, SalaId = sala1.Id, Data = hoje.AddDays(-3), Horario = "10:00", Procedimento = "Avaliação Inicial e Profilaxia", Prontuario = "Paciente com leve sensibilidade no dente 36. Realizada profilaxia completa.", Finalizada = true, OrigemAgendamento = "Recepcao" };
            var cOntem = new Consulta { PacienteId = pacJoao.Id, MedicoId = mAna.Id, SalaId = sala2.Id, Data = hoje.AddDays(-1), Horario = "14:00", Procedimento = "Manutenção Ortodôntica", Prontuario = "Troca de arco superior e inferior.", Finalizada = true, OrigemAgendamento = "Recepcao" };
            var cHoje1 = new Consulta { PacienteId = pacManu.Id, MedicoId = mCarlos.Id, SalaId = sala1.Id, Data = hoje, Horario = "09:00", Procedimento = "Restauração em Resina (Dente 36)", Finalizada = false, OrigemAgendamento = "PortalPaciente" };
            var cHoje2 = new Consulta { PacienteId = pacJoao.Id, MedicoId = mCarlos.Id, SalaId = sala1.Id, Data = hoje, Horario = "11:00", Procedimento = "Retorno Pós-Avaliação", EhRetorno = true, Finalizada = false, OrigemAgendamento = "Dentista" };
            db.Consultas.AddRange(cAntiga, cOntem, cHoje1, cHoje2);
            db.SaveChanges();

            db.Receituarios.Add(new Receituario
            {
                ConsultaId = cAntiga.Id,
                PacienteId = pacManu.Id,
                MedicoId = mCarlos.Id,
                MedicamentoDose = "Digluconato de Clorexidina 0,12%",
                Quantidade = "1 frasco (250ml)",
                PosologiaTempo = "Bochechar 15ml por 1 minuto, 2x ao dia por 7 dias",
                CidCodigo = "K05",
                EnviadaHistorico = true
            });
            db.SaveChanges();
        }
        private static void GarantirColunasPaciente(AppDbContext db)
        {
            var conn = db.Database.GetDbConnection();
            conn.Open();
            try
            {
                var existentes = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(Pacientes);";
                    using var r = cmd.ExecuteReader();
                    while (r.Read()) existentes.Add(r.GetString(1));
                }

                string[] novas = { "AnamneseAlertas", "AlergiasObs", "OdontogramaJson" };
                foreach (var col in novas)
                {
                    if (!existentes.Contains(col))
                    {
                        using var alter = conn.CreateCommand();
                        alter.CommandText = $"ALTER TABLE Pacientes ADD COLUMN {col} TEXT NULL;";
                        alter.ExecuteNonQuery();
                    }
                }
            }
            finally
            {
                conn.Close();
            }
        }
        private static void GarantirEstruturaExtra(AppDbContext db)
        {
            var conn = db.Database.GetDbConnection();
            conn.Open();
            try
            {
                var colsConsulta = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(Consultas);";
                    using var r = cmd.ExecuteReader();
                    while (r.Read()) colsConsulta.Add(r.GetString(1));
                }

                var novasConsultas = new (string Nome, string Def)[]
                {
                    ("PressaoArterial", "TEXT NULL"),
                    ("FrequenciaCardiaca", "INTEGER NULL"),
                    ("SaturacaoO2", "INTEGER NULL"),
                    ("Glicemia", "INTEGER NULL"),
                    ("ClassificacaoAsa", "TEXT NULL"),
                    ("DescontoPercentual", "TEXT NOT NULL DEFAULT '0'"),
                    ("StatusValidacao", "TEXT NOT NULL DEFAULT 'Confirmada'")
                };

                foreach (var (nome, def) in novasConsultas)
                {
                    if (!colsConsulta.Contains(nome))
                    {
                        using var alter = conn.CreateCommand();
                        alter.CommandText = $"ALTER TABLE Consultas ADD COLUMN {nome} {def};";
                        alter.ExecuteNonQuery();
                    }
                }

                var colsConsultorio = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(Consultorios);";
                    using var r = cmd.ExecuteReader();
                    while (r.Read()) colsConsultorio.Add(r.GetString(1));
                }

                if (!colsConsultorio.Contains("TetoDescontoPercentual"))
                {
                    using var alter = conn.CreateCommand();
                    alter.CommandText = "ALTER TABLE Consultorios ADD COLUMN TetoDescontoPercentual TEXT NOT NULL DEFAULT '15';";
                    alter.ExecuteNonQuery();
                }

                using (var cmdProc = conn.CreateCommand())
                {
                    cmdProc.CommandText = """
                        CREATE TABLE IF NOT EXISTS ProcedimentosTabela (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Nome TEXT NOT NULL,
                            Categoria TEXT NOT NULL,
                            ValorBase TEXT NOT NULL,
                            Ativo INTEGER NOT NULL DEFAULT 1
                        );
                        """;
                    cmdProc.ExecuteNonQuery();
                }

                using (var cmdOrc = conn.CreateCommand())
                {
                    cmdOrc.CommandText = """
                        CREATE TABLE IF NOT EXISTS ItensOrcamento (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ConsultaId INTEGER NOT NULL,
                            PacienteId INTEGER NOT NULL,
                            Procedimento TEXT NOT NULL,
                            DenteRegiao TEXT NULL,
                            Valor TEXT NOT NULL,
                            Status TEXT NOT NULL,
                            DataCriacao TEXT NOT NULL,
                            FOREIGN KEY (ConsultaId) REFERENCES Consultas(Id) ON DELETE RESTRICT,
                            FOREIGN KEY (PacienteId) REFERENCES Pacientes(Id) ON DELETE RESTRICT
                        );
                        """;
                    cmdOrc.ExecuteNonQuery();
                }

                using (var cmdLog = conn.CreateCommand())
                {
                    cmdLog.CommandText = """
                        CREATE TABLE IF NOT EXISTS LogsAuditoria (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            DataHora TEXT NOT NULL,
                            UsuarioLogin TEXT NOT NULL,
                            Papel TEXT NOT NULL,
                            Acao TEXT NOT NULL,
                            Detalhes TEXT NULL
                        );
                        """;
                    cmdLog.ExecuteNonQuery();
                }
                var colsReceita = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(Receituarios);";
                    using var r = cmd.ExecuteReader();
                    while (r.Read()) colsReceita.Add(r.GetString(1));
                }

                if (!colsReceita.Contains("TipoReceita"))
                {
                    using var alter = conn.CreateCommand();
                    alter.CommandText = "ALTER TABLE Receituarios ADD COLUMN TipoReceita TEXT NOT NULL DEFAULT 'Simples';";
                    alter.ExecuteNonQuery();
                }

                if (!colsReceita.Contains("ItensJson"))
                {
                    using var alter = conn.CreateCommand();
                    alter.CommandText = "ALTER TABLE Receituarios ADD COLUMN ItensJson TEXT NULL;";
                    alter.ExecuteNonQuery();
                }
                using (var cmdNf = conn.CreateCommand())
                {
                 cmdNf.CommandText = """
                     CREATE TABLE IF NOT EXISTS NotasFiscais (
                         Id INTEGER PRIMARY KEY AUTOINCREMENT,
                         NumeroRps INTEGER NOT NULL,
                         ConsultaId INTEGER NOT NULL,
                         PacienteId INTEGER NOT NULL,
                         CodigoServico TEXT NOT NULL,
                         DescricaoServico TEXT NOT NULL,
                         Discriminacao TEXT NOT NULL,
                         ValorBruto TEXT NOT NULL,
                         DescontoPercentual TEXT NOT NULL,
                         ValorLiquido TEXT NOT NULL,
                         AliquotaIss TEXT NOT NULL,
                         ValorIss TEXT NOT NULL,
                         ChaveHash TEXT NOT NULL,
                         Status TEXT NOT NULL,
                         MotivoCancelamento TEXT NULL,
                         DataEmissao TEXT NOT NULL,
                         DataCancelamento TEXT NULL,
                         NumeroNfseOficial TEXT NULL,
                         LinkNfseOficial TEXT NULL,
                         FOREIGN KEY (ConsultaId) REFERENCES Consultas(Id) ON DELETE RESTRICT,
                         FOREIGN KEY (PacienteId) REFERENCES Pacientes(Id) ON DELETE RESTRICT
                     );
                     """;
                 cmdNf.ExecuteNonQuery();
                }
                using (var cmdTcle = conn.CreateCommand())
                {
                    cmdTcle.CommandText = """
                        CREATE TABLE IF NOT EXISTS TermosConsentimento (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ConsultaId INTEGER NOT NULL,
                            PacienteId INTEGER NOT NULL,
                            MedicoId INTEGER NOT NULL,
                            TituloProcedimento TEXT NOT NULL,
                            TextoTermo TEXT NOT NULL,
                            AssinaturaBase64 TEXT NULL,
                            NomeAssinante TEXT NULL,
                            DocumentoAssinante TEXT NULL,
                            DataCriacao TEXT NOT NULL,
                            DataAssinatura TEXT NULL,
                            HashIntegridade TEXT NULL,
                            Assinado INTEGER NOT NULL DEFAULT 0,
                            FOREIGN KEY (ConsultaId) REFERENCES Consultas(Id) ON DELETE RESTRICT,
                            FOREIGN KEY (PacienteId) REFERENCES Pacientes(Id) ON DELETE RESTRICT,
                            FOREIGN KEY (MedicoId) REFERENCES Medicos(Id) ON DELETE RESTRICT
                        );
                        """;
                    cmdTcle.ExecuteNonQuery();
                }
            }
            finally
            {
                conn.Close();
            }
            
            var usuariosTextoPuro = db.Usuarios.ToList().Where(u => !SenhaService.EhHash(u.Senha)).ToList();
            if (usuariosTextoPuro.Any())
            {
                foreach (var u in usuariosTextoPuro)
                    u.Senha = SenhaService.Hash(u.Senha);
                db.SaveChanges();
            }

            if (!db.ProcedimentosTabela.Any())
            {
                db.ProcedimentosTabela.AddRange(
                    new ProcedimentoTabela { Nome = "Avaliação Odontológica", Categoria = "Diagnóstico", ValorBase = 120m },
                    new ProcedimentoTabela { Nome = "Profilaxia / Limpeza Completa", Categoria = "Preventiva", ValorBase = 220m },
                    new ProcedimentoTabela { Nome = "Restauração em Resina Composta", Categoria = "Dentística", ValorBase = 280m },
                    new ProcedimentoTabela { Nome = "Tratamento Endodôntico (Canal)", Categoria = "Endodontia", ValorBase = 850m },
                    new ProcedimentoTabela { Nome = "Exodontia Simples (Extração)", Categoria = "Cirurgia", ValorBase = 320m },
                    new ProcedimentoTabela { Nome = "Exodontia de Siso Incluso", Categoria = "Cirurgia", ValorBase = 650m },
                    new ProcedimentoTabela { Nome = "Clareamento Dental em Consultório", Categoria = "Estética", ValorBase = 900m },
                    new ProcedimentoTabela { Nome = "Manutenção Ortodôntica Mensal", Categoria = "Ortodontia", ValorBase = 180m },
                    new ProcedimentoTabela { Nome = "Radiografia Periapical", Categoria = "Diagnóstico", ValorBase = 60m }
                );
                db.SaveChanges();
            }
        }
    }
}