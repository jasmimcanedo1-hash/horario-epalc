using System.ComponentModel.DataAnnotations;

namespace HorarioEPALC.Models
{
    /// <summary>Conta de acesso ao sistema. Os alunos não precisam de conta.</summary>
    public class Utilizador
    {
        public const string PerfilDirecao = "Direcao";
        public const string PerfilProfessor = "Professor";

        public int Id { get; set; }

        [Required]
        public string Email { get; set; } = "";

        [Required]
        public string PasswordHash { get; set; } = "";

        /// <summary>"Direcao" ou "Professor".</summary>
        [Required]
        public string Perfil { get; set; } = PerfilProfessor;

        /// <summary>Professor a que a conta pertence (só para o perfil Professor).</summary>
        public int? ProfessorId { get; set; }

        public Professor? Professor { get; set; }
    }
}
