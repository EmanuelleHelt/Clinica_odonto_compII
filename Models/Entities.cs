using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Clinica_odonto_compII.Models
{
    public class Usuario
    {
        public int Id { get; set; }
        [Required] public string Login { get; set; } = "";
        public string? Email { get; set; }
        [Required] public string Senha { get; set; } = "";
        /// <summary>admin | medico | secretaria | paciente</summary>
        [Required] public string Papel { get; set; } = "paciente";
        public bool Ativo { get; set; } = true;

        public Medico? Medico { get; set; }
        public Recepcionista? Recepcionista { get; set; }
        public Paciente? Paciente { get; set; }
    }

    public class Consultorio
    {
        public int Id { get; set; }
        [Required] public string NomeClinica { get; set; } = "";
        [Required] public string Cnpj { get; set; } = "";
        [Required] public string Endereco { get; set; } = "";
        [Required] public string Telefone { get; set; } = "";
        public string? Email { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public decimal TetoDescontoPercentual { get; set; } = 15m;
    }

    public class Medico
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }
        [Required] public string Nome { get; set; } = "";
        [Required] public string Cro { get; set; } = "";
        [Required] public string Cpf { get; set; } = "";
        [Required] public string Especialidade { get; set; } = "";
        public string? ProntuarioBase { get; set; }
        public string? AtestadoBase { get; set; }
    }

    public class Recepcionista
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }
        [Required] public string Nome { get; set; } = "";
        [Required] public string Cpf { get; set; } = "";
    }

    public class Convenio
    {
        public int Id { get; set; }
        [Required] public string Nome { get; set; } = "";
        public string? NomeFantasia { get; set; }
        [Required] public string RegistroAns { get; set; } = "";
        public bool Ativo { get; set; } = true;
    }

    public class Paciente
    {
        public int Id { get; set; }
        public int? UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }

        [Required] public string Nome { get; set; } = "";
        [Required] public string Cpf { get; set; } = "";
        [Required] public string Rg { get; set; } = "";
        [Required] public string Telefone { get; set; } = "";
        public string? Email { get; set; }
        [Required] public DateTime DataNascimento { get; set; } = new DateTime(2000, 1, 1);
        [Required] public string SexoBiologico { get; set; } = "Não informado";
        public int Idade { get; set; }
        [Required] public string Nacionalidade { get; set; } = "Brasileira";

        // Opcionais (RNF005)
        public string? TipoSanguineo { get; set; }
        public string? Peso { get; set; }
        public string? Altura { get; set; }
        public int? ConvenioId { get; set; }
        public Convenio? Convenio { get; set; }

        public string StatusAtendimento { get; set; } = "Cadastrado";
        public DateTime DataCriacao { get; set; } = DateTime.Now;
        public DateTime? DataEdicao { get; set; }

        /// <summary>RNF007: Exclusão lógica obrigatória por lei.</summary>
        public bool Ativo { get; set; } = true;

        // Anamnese e Odontograma
        public string? AnamneseAlertas { get; set; }
        public string? AlergiasObs { get; set; }
        public string? OdontogramaJson { get; set; }

        public List<HistoricoPeso> HistoricoPesos { get; set; } = new();
        public List<Consulta> Consultas { get; set; } = new();
        public List<Receituario> Receituarios { get; set; } = new();
        public List<Atestado> Atestados { get; set; } = new();
        public List<PedidoExame> PedidosExame { get; set; } = new();
    }

    public class HistoricoPeso
    {
        public int Id { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }
        [Required] public string Peso { get; set; } = "";
        public DateTime DataEdicao { get; set; } = DateTime.Now;
    }

    public class Cid
    {
        [Key] public string Codigo { get; set; } = "";
        public string? Grupo { get; set; }
        public string? Subgrupo { get; set; }
        public string? Classificacao { get; set; }
        [Required] public string Descricao { get; set; } = "";
    }

    public class Medicamento
    {
        public int Id { get; set; }
        [Required] public string NomeDose { get; set; } = "";
    }

    public class Sala
    {
        public int Id { get; set; }
        [Required] public string Nome { get; set; } = "";
        /// <summary>Limpa | Aguardando Limpeza | Em Limpeza</summary>
        [Required] public string StatusLimpeza { get; set; } = "Limpa";
        public DateTime? UltimaLimpeza { get; set; }
        public string? Observacao { get; set; }
    }

    public class Consulta
    {
        public int Id { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }
        public int MedicoId { get; set; }
        public Medico? Medico { get; set; }
        public int? SalaId { get; set; }
        public Sala? Sala { get; set; }
        [Required] public DateTime Data { get; set; }
        [Required] public string Horario { get; set; } = "09:00";
        [Required] public string Procedimento { get; set; } = "";
        public string? Prontuario { get; set; }
        public bool Finalizada { get; set; } = false;
        public bool EhRetorno { get; set; } = false;
        public int? ConsultaOrigemId { get; set; }
        public bool LembreteEnviado { get; set; } = false;
        public DateTime? DataLembrete { get; set; }
        public string OrigemAgendamento { get; set; } = "Recepcao";
        [Required] public string StatusValidacao { get; set; } = "Confirmada";
        public string? PressaoArterial { get; set; }
        public int? FrequenciaCardiaca { get; set; }
        public int? SaturacaoO2 { get; set; }
        public int? Glicemia { get; set; }
        public string? ClassificacaoAsa { get; set; }
        public decimal DescontoPercentual { get; set; } = 0m;
        public List<Receituario> Receituarios { get; set; } = new();
        public List<Atestado> Atestados { get; set; } = new();
        public List<PedidoExame> PedidosExame { get; set; } = new();
    }

    public class ItemReceita
    {
        public string MedicamentoDose { get; set; } = "";
        public string Quantidade { get; set; } = "";
        public string? PosologiaTempo { get; set; }
    }

    public class Receituario
    {
        public int Id { get; set; }
        public int ConsultaId { get; set; }
        public Consulta? Consulta { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }
        public int MedicoId { get; set; }
        public Medico? Medico { get; set; }

        /// <summary>Simples | Antimicrobiano | ControleEspecial</summary>
        public string TipoReceita { get; set; } = "Simples";
        public string? ItensJson { get; set; }

        [Required] public string MedicamentoDose { get; set; } = "";
        [Required] public string Quantidade { get; set; } = "";
        public string? PosologiaTempo { get; set; }
        public string? CidCodigo { get; set; }
        public DateTime DataCriacao { get; set; } = DateTime.Now;
        public bool EnviadaHistorico { get; set; } = true;

        public List<ItemReceita> ObterItens()
        {
            if (!string.IsNullOrWhiteSpace(ItensJson))
            {
                try
                {
                    var lista = JsonSerializer.Deserialize<List<ItemReceita>>(ItensJson);
                    if (lista != null && lista.Count > 0) return lista;
                }
                catch { }
            }

            return new List<ItemReceita>
            {
                new ItemReceita
                {
                    MedicamentoDose = MedicamentoDose,
                    Quantidade = Quantidade,
                    PosologiaTempo = PosologiaTempo
                }
            };
        }
    }
    public class Atestado
    {
        public int Id { get; set; }
        public int ConsultaId { get; set; }
        public Consulta? Consulta { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }
        public int MedicoId { get; set; }
        public Medico? Medico { get; set; }

        [Required] public string Motivo { get; set; } = "";
        [Required] public string Dias { get; set; } = "1";
        public string? CidCodigo { get; set; }
        public DateTime DataCriacao { get; set; } = DateTime.Now;
    }

    public class PedidoExame
    {
        public int Id { get; set; }
        public int ConsultaId { get; set; }
        public Consulta? Consulta { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }
        public int MedicoId { get; set; }
        public Medico? Medico { get; set; }

        [Required] public string TipoExame { get; set; } = "";
        [Required] public string MotivoSolicitacao { get; set; } = "";
        public string? Localizacao { get; set; }
        public string? CidCodigo { get; set; }
        public DateTime DataCriacao { get; set; } = DateTime.Now;
    }

    public class ProcedimentoTabela
    {
        public int Id { get; set; }
        [Required] public string Nome { get; set; } = "";
        [Required] public string Categoria { get; set; } = "Clínica Geral";
        public decimal ValorBase { get; set; }
        public bool Ativo { get; set; } = true;
    }

    public class ItemOrcamento
    {
        public int Id { get; set; }
        public int ConsultaId { get; set; }
        public Consulta? Consulta { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }

        [Required] public string Procedimento { get; set; } = "";
        public string? DenteRegiao { get; set; }
        public decimal Valor { get; set; }
        /// <summary>Pendente | Aprovado | Pago</summary>
        [Required] public string Status { get; set; } = "Pendente";
        public DateTime DataCriacao { get; set; } = DateTime.Now;
    }

    public class LogAuditoria
    {
        public int Id { get; set; }
        public DateTime DataHora { get; set; } = DateTime.Now;
        [Required] public string UsuarioLogin { get; set; } = "";
        [Required] public string Papel { get; set; } = "";
        [Required] public string Acao { get; set; } = "";
        public string? Detalhes { get; set; }
    }
    public class NotaFiscalServico
    {
        public int Id { get; set; }
        public int NumeroRps { get; set; }
        public int ConsultaId { get; set; }
        public Consulta? Consulta { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }

        [Required] public string CodigoServico { get; set; } = "04.12";
        [Required] public string DescricaoServico { get; set; } = "Odontologia";
        public string Discriminacao { get; set; } = "";

        public decimal ValorBruto { get; set; }
        public decimal DescontoPercentual { get; set; }
        public decimal ValorLiquido { get; set; }
        public decimal AliquotaIss { get; set; } = 2.0m;
        public decimal ValorIss { get; set; }

        [Required] public string ChaveHash { get; set; } = "";
        /// <summary>Emitida | Cancelada</summary>
        [Required] public string Status { get; set; } = "Emitida";
        public string? MotivoCancelamento { get; set; }
        public DateTime DataEmissao { get; set; } = DateTime.Now;
        public DateTime? DataCancelamento { get; set; }

        // Vínculo opcional com a nota oficial emitida no portal da Prefeitura / Gov.br
        public string? NumeroNfseOficial { get; set; }
        public string? LinkNfseOficial { get; set; }
    }
    public class TermoConsentimento
    {
        public int Id { get; set; }
        public int ConsultaId { get; set; }
        public Consulta? Consulta { get; set; }
        public int PacienteId { get; set; }
        public Paciente? Paciente { get; set; }
        public int MedicoId { get; set; }
        public Medico? Medico { get; set; }

        [Required] public string TituloProcedimento { get; set; } = "";
        [Required] public string TextoTermo { get; set; } = "";

        public string? AssinaturaBase64 { get; set; }
        public string? NomeAssinante { get; set; }
        public string? DocumentoAssinante { get; set; }

        public DateTime DataCriacao { get; set; } = DateTime.Now;
        public DateTime? DataAssinatura { get; set; }
        public string? HashIntegridade { get; set; }
        public bool Assinado { get; set; } = false;
    }
}